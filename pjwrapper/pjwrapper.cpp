#include <pj/os.h>
#include <stdlib.h>
#include "pjwrapper.h"
#include <pjsua-lib/pjsua.h>
#include <stdio.h>
#include <string.h>
#include <pjmedia-audiodev/audiodev.h>
#include <pjmedia/sound.h>
#include <pj/timer.h>


#include <list>
#include <string>

#define MYLOG(msg)     my_log_writer(1, msg, (int)strlen(msg))
#define printf my_log_printf

static pjsua_acc_id g_acc = PJSUA_INVALID_ID;
static CALLBACK_INCOMING_CALL g_onIncoming = nullptr;
static CALLBACK_CALL_STATE g_onCallState = nullptr;
static CALLBACK_CALL_MEDIA g_onCallMedia = nullptr;
static CALLBACK_PCM_FRAME g_onPcmFrame = nullptr;

static int g_capture_dev = PJMEDIA_AUD_DEFAULT_CAPTURE_DEV;
static int g_playback_dev = PJMEDIA_AUD_DEFAULT_PLAYBACK_DEV;
static bool g_audio_activated = false;
static bool g_pjsua_initialized = false;

static void (*managed_log_callback)(const char* text) = nullptr;

static const char* ALL_KNOWN_CODECS[] = {
"PCMU/8000",
"PCMA/8000",
"G722/8000",
"G729/8000",
"iLBC/8000",
"speex/8000",
"speex/16000",
"speex/32000",
"opus/48000",
"gsm/8000",
"L16/8000"
};

static const char* call_state_name(pjsip_inv_state s)
{
	switch (s)
	{
	case PJSIP_INV_STATE_NULL:       return "NULL";
	case PJSIP_INV_STATE_CALLING:    return "CALLING";
	case PJSIP_INV_STATE_INCOMING:   return "INCOMING";
	case PJSIP_INV_STATE_EARLY:      return "EARLY";
	case PJSIP_INV_STATE_CONNECTING:return "CONNECTING";
	case PJSIP_INV_STATE_CONFIRMED:  return "CONFIRMED";
	case PJSIP_INV_STATE_DISCONNECTED:return "DISCONNECTED";
	default: return "UNKNOWN";
	}
}

struct PjAudioDevice
{
	int index;
	char name[128];
	int has_input;
	int has_output;
};

//
//static int pending_answer_call_id = -1;
//static int pending_answer_code = 0;

struct AnswerTimer
{
	pj_timer_entry entry;
	int call_id;
	int code;
};
static void answer_timer_cb(pj_timer_heap_t* th, pj_timer_entry* e)
{
	AnswerTimer* t = (AnswerTimer*)e;

	PJ_LOG(5, ("ANSWER", "Timer answering call_id=%d code=%d", t->call_id, t->code));

	pjsua_call_answer(t->call_id, t->code, NULL, NULL);

	delete t; // ✅ SAFE τώρα γιατί είναι δικό σου object
}

extern "C" __declspec(dllexport)
void pj_request_answer(int call_id, int code)
{
	if (call_id < 0)
		return;

	pjsua_call_answer(call_id, code == 0 ? 200 : code, NULL, NULL);


	//AnswerTimer* t = new AnswerTimer();

	//pj_bzero(&t->entry, sizeof(pj_timer_entry));  // ✅ CRITICAL

	//t->call_id = call_id;
	//t->code = (code == 0 ? 200 : code);

	//t->entry.cb = &answer_timer_cb;

	//pj_time_val delay = { 0, 1 };

	//pjsua_schedule_timer(&t->entry, &delay);
}
//static void answer_timer_cb(pj_timer_heap_t* th, pj_timer_entry* e)
//{
//	if (pending_answer_call_id != -1)
//	{
//		int call_id = pending_answer_call_id;
//		int code = pending_answer_code == 0 ? 200 : pending_answer_code;
//
//		pending_answer_call_id = -1;
//		pending_answer_code = 0;
//
//		PJ_LOG(5, ("ANSWER", "Timer answering call_id=%d code=%d", call_id, code));
//
//		pjsua_call_answer(call_id, code, NULL, NULL);
//	}
//
//	delete e; // ✅ μην ξεχάσεις cleanup
//}



//
//extern "C" __declspec(dllexport)
//void pj_request_answer(int call_id, int code)
//{
//	pending_answer_call_id = call_id;
//	pending_answer_code = code;
//
//
//	pj_timer_entry* t = new pj_timer_entry();
//	t->cb = &answer_timer_cb;
//
//	pj_time_val delay = { 0, 1 }; // immediate (1 μs)
//
//	pjsua_schedule_timer(t, &delay);
//
//}

//extern "C" __declspec(dllexport)
//int pj_get_audio_devices_PJMEDIA(PjAudioDevice* outDevices, int maxCount)
//{
//	unsigned count = pjmedia_snd_get_dev_count();
//	int written = 0;
//
//	for (unsigned i = 0; i < count && written < maxCount; ++i)
//	{
//		const pjmedia_snd_dev_info* info = pjmedia_snd_get_dev_info(i);
//		if (!info)
//			continue;
//
//		outDevices[written].index = (int)i;
//
//		strncpy(
//			outDevices[written].name,
//			info->name,
//			sizeof(outDevices[written].name) - 1
//		);
//		outDevices[written].name[sizeof(outDevices[written].name) - 1] = '\0';
//
//		outDevices[written].has_input = info->input_count > 0;
//		outDevices[written].has_output = info->output_count > 0;
//
//		++written;
//	}
//
//	return written;
//}

//static bool g_audio_enum_initialized = false;
//
//extern "C" __declspec(dllexport)
//int pj_initialize_audio_enumeration()
//{
//	if (g_audio_enum_initialized)
//		return PJ_SUCCESS;
//
//	pj_status_t status = pjmedia_aud_subsys_init(NULL);
//
//	if (status != PJ_SUCCESS)
//		return status;
//
//	g_audio_enum_initialized = true;
//
//	return PJ_SUCCESS;
//}

extern "C" __declspec(dllexport)
int pj_get_audio_devices_PJMEDIA(
	PjAudioDevice* outDevices,
	int maxCount)
{
	if (!g_pjsua_initialized)
		return 0;

	if (!outDevices || maxCount <= 0)
		return 0;

	unsigned count = pjmedia_aud_dev_count();

	int written = 0;

	for (unsigned i = 0;
		i < count && written < maxCount;
		++i)
	{
		pjmedia_aud_dev_info info;

		if (pjmedia_aud_dev_get_info(i, &info)
			!= PJ_SUCCESS)
			continue;

		outDevices[written].index = (int)i;

		strncpy_s(
			outDevices[written].name,
			sizeof(outDevices[written].name),
			info.name,
			_TRUNCATE);

		outDevices[written].has_input =
			info.input_count > 0;

		outDevices[written].has_output =
			info.output_count > 0;

		++written;
	}

	return written;
}

//extern "C" __declspec(dllexport)
//int pj_get_audio_devices_PJMEDIA(PjAudioDevice* outDevices, int maxCount)
//{
//	if (!outDevices || maxCount <= 0)
//		return 0;
//
//	pj_status_t status = pj_initialize_audio_enumeration();
//
//	if (status != PJ_SUCCESS)
//		return 0;
//
//	unsigned count = pjmedia_aud_dev_count();
//
//	int written = 0;
//
//	for (unsigned i = 0;
//		i < count && written < maxCount;
//		++i)
//	{
//		pjmedia_aud_dev_info info;
//
//		if (pjmedia_aud_dev_get_info(i, &info)
//			!= PJ_SUCCESS)
//			continue;
//
//		outDevices[written].index = (int)i;
//
//		strncpy_s(
//			outDevices[written].name,
//			sizeof(outDevices[written].name),
//			info.name,
//			_TRUNCATE);
//
//		outDevices[written].has_input =
//			info.input_count > 0;
//
//		outDevices[written].has_output =
//			info.output_count > 0;
//
//		++written;
//	}
//
//	return written;
//}

//extern "C" __declspec(dllexport)
//int pj_get_audio_devices_PJMEDIA(PjAudioDevice* outDevices, int maxCount)
//{
//	unsigned count = pjmedia_aud_dev_count();
//
//	int written = 0;
//
//	for (unsigned i = 0; i < count && written < maxCount; ++i)
//	{
//		pjmedia_aud_dev_info info;
//
//		if (pjmedia_aud_dev_get_info(i, &info) != PJ_SUCCESS)
//		{
//			continue;
//		}
//
//		outDevices[written].index = (int)i;
//
//		strncpy(
//			outDevices[written].name,
//			info.name,
//			sizeof(outDevices[written].name) - 1);
//
//		outDevices[written]
//			.name[
//				sizeof(outDevices[written].name) - 1
//			] = '\0';
//
//		outDevices[written].has_input =
//			info.input_count > 0;
//
//		outDevices[written].has_output =
//			info.output_count > 0;
//
//		++written;
//	}
//
//	return written;
//}

static bool g_is_registered = false;

//extern "C" __declspec(dllexport)
//int pj_is_registered()
//{
//	return g_is_registered ? 1 : 0;
//}

void ensure_thread_registered()
{
	if (!pj_thread_is_registered())
	{
		static thread_local pj_thread_desc desc;
		static thread_local pj_thread_t* thread;

		pj_bzero(&desc, sizeof(desc));
		pj_thread_register("csharp_thread", desc, &thread);
	}
}


extern "C" __declspec(dllexport)
int pj_is_registered()
{
	if (!g_pjsua_initialized)
		return 0;

	ensure_thread_registered();

	if (g_acc == PJSUA_INVALID_ID)
		return 0;

	pjsua_acc_info ai;
	pj_status_t status = pjsua_acc_get_info(g_acc, &ai);

	if (status != PJ_SUCCESS)
		return 0;

	return ai.has_registration &&
		ai.status == PJSIP_SC_OK &&
		ai.expires > 0 ? 1 : 0;
}

static void on_reg_state2(pjsua_acc_id acc_id, pjsua_reg_info* info)
{

	if (!info || !info->cbparam)
		return;

	int code = info->cbparam->code;

	PJ_LOG(5, ("REG", "on_reg_state2: status=%d reason='%.*s'", code, (int)info->cbparam->reason.slen, info->cbparam->reason.ptr));


	if (code >= 200 && code < 300)
	{
		g_is_registered = true;
	}
	else if (code >= 300)
	{
		g_is_registered = false;
	}
	// ignore 1xx and 0


}








extern "C" __declspec(dllexport)
void set_managed_log_callback(void(*cb)(const char*))
{
	managed_log_callback = cb;
}

static FILE* g_logFile = nullptr;

static  char logFilename[1024] = { 0 };

extern "C" __declspec(dllexport)
void pj_enable_file_logging(const char* path)
{
	if (g_logFile)
	{
		fclose(g_logFile);
		g_logFile = nullptr;
	}

	strncpy(logFilename, path, sizeof(logFilename) - 1);
	logFilename[sizeof(logFilename) - 1] = '\0';


	g_logFile = fopen(path, "a");  // append mode

	if (!g_logFile)
	{
		OutputDebugStringA("PJSIP: fopen failed\n");
	}
	else
	{
		OutputDebugStringA("PJSIP: log file opened\n");
	}

}


static void my_log_writer(int level, const char* data, int len)
{
	OutputDebugStringA(">>> MY_LOG_WRITER ENTERED <<<\n");


	// 1. append to file (if logging enabled)
	if (g_logFile)
	{
		fwrite(data, 1, len, g_logFile);
		fwrite("\n", 1, 1, g_logFile);
		fflush(g_logFile);
	}

	// 2. send to C# callback (if registered)
	if (managed_log_callback)
	{
		char buffer[2048];
		int n = len < 2047 ? len : 2047;
		memcpy(buffer, data, n);
		buffer[n] = 0;
		managed_log_callback(buffer);
	}

	// 3. let PJSIP handle default output (stdout)
	//pj_log_write(level, data, len);
#ifdef _WIN32
	OutputDebugStringA(data);
	OutputDebugStringA("\n");
#else
	fputs(data, stderr);
	fputc('\n', stderr);
#endif
}




void my_log_printf(const char* fmt, ...)
{
	char buf[2048];

	va_list args;
	va_start(args, fmt);

	vsnprintf(buf, sizeof(buf), fmt, args);

	va_end(args);

	my_log_writer(1, buf, (int)strlen(buf));
}


// ===========================
//  CALLBACK BRIDGE EXPORTS
// ===========================

extern "C" {

	void pj_set_on_incoming_call(CALLBACK_INCOMING_CALL cb)
	{
		g_onIncoming = cb;
	}

	void pj_set_on_call_state(CALLBACK_CALL_STATE cb)
	{
		g_onCallState = cb;
	}

	void pj_set_on_call_media(CALLBACK_CALL_MEDIA cb)
	{
		g_onCallMedia = cb;
	}

	void pj_set_on_pcm_frame(CALLBACK_PCM_FRAME cb)
	{
		g_onPcmFrame = cb;
	}

} // extern "C"


// ===========================
// PJSIP INTERNAL CALLBACKS
// ===========================


extern "C" __declspec(dllexport)
void pj_pump_events()
{
	pjsua_handle_events(0);
}





static void on_incoming_call(pjsua_acc_id acc_id,
	pjsua_call_id call_id,
	pjsip_rx_data* rdata)
{

	if (g_onIncoming)
	{
		char from_buf[256];
		pjsip_uri_print(PJSIP_URI_IN_FROMTO_HDR,
			rdata->msg_info.from->uri,
			from_buf,
			sizeof(from_buf));
		g_onIncoming(call_id, from_buf);
	}


	//if (pending_answer_call_id != -1)
	//{
	//	if (pending_answer_call_id == call_id)
	//	{
	//		int code = pending_answer_code == 0 ? 200 : pending_answer_code;

	//		pending_answer_call_id = -1;
	//		pending_answer_code = 0;

	//		PJ_LOG(5, ("ANSWER", "Answer (incoming) call_id=%d code=%d", call_id, code));

	//		pjsua_call_answer(call_id, code, NULL, NULL);
	//	}
	//}


}

static void on_call_state(pjsua_call_id call_id, pjsip_event* e)
{


	//if (pending_answer_call_id != -1)
	//{
	//	if (pending_answer_call_id == call_id)
	//	{
	//		int code = pending_answer_code == 0 ? 200 : pending_answer_code;

	//		pending_answer_call_id = -1;
	//		pending_answer_code = 0;

	//		PJ_LOG(5, ("ANSWER", "Answering (state) call_id=%d code=%d", call_id, code));

	//		pjsua_call_answer(call_id, code, NULL, NULL);
	//	}
	//}



	pjsua_call_info ci;
	pjsua_call_get_info(call_id, &ci);

	PJ_LOG(5, ("CALL STATE", "call_id=%d state=%d (%s) last_status=%d (%.*s)", call_id, ci.state, call_state_name(ci.state), ci.last_status, (int)ci.last_status_text.slen, ci.last_status_text.ptr));
	char dump[4096];

	pjsua_call_dump(call_id, PJ_TRUE, dump, sizeof(dump) - 1, " ");

	printf("\nSTATE CHANGE DUMP\n%s\n", dump);

	if (ci.state == PJSIP_INV_STATE_DISCONNECTED)
	{
		// remove the initialization of the devices 10-8-2026
		//pjsua_set_null_snd_dev();
		g_audio_activated = false;
		PJ_LOG(5, ("AUDIO", "Audio deactivated (call ended)"));
	}

	if (g_onCallState)
		g_onCallState(call_id, ci.state);

}
static pjsua_recorder_id g_rec_id = PJSUA_INVALID_ID;
struct PcmTapPort {
	pjmedia_port base;
};

static PcmTapPort g_tap_port;
static int g_tap_slot = -1;
static pj_pool_t* g_tap_pool = NULL;

static pj_status_t tap_put_frame(pjmedia_port* port, pjmedia_frame* frame)
{



	if (!frame)
		return PJ_SUCCESS;

	if (frame->type != PJMEDIA_FRAME_TYPE_AUDIO)
		return PJ_SUCCESS;

	if (frame->size <= 0)
		return PJ_SUCCESS;

	if (!g_onPcmFrame)
		return PJ_SUCCESS;

	int samples = frame->size / sizeof(short);

	if (samples <= 0)
		return PJ_SUCCESS;

	short* pcm = (short*)frame->buf;








	static int frameCount = 0;

	frameCount++;

	if ((frameCount % 100) == 0)
	{
		PJ_LOG(5, ("PCM", "REMOTE PCM arriving samples=%d", samples));
	}







	g_onPcmFrame(1, pcm, samples);

	return PJ_SUCCESS;

}
static void create_tap_port()
{
	if (g_tap_pool)
		return;

	g_tap_pool = pjsua_pool_create("tap", 512, 512);

	pj_str_t name = pj_str((char*)"tap");

	pjmedia_port_info_init(
		&g_tap_port.base.info,
		&name,
		PJMEDIA_SIG_CLASS_PORT_AUD('T', 'A'),
		8000,
		1,
		16,
		160
	);

	g_tap_port.base.put_frame = &tap_put_frame;
}

static void on_call_media_state(pjsua_call_id call_id)
{

	PJ_LOG(5, ("TEST", "ENTERED on_call_media_state"));
	pjsua_call_info ci;
	pjsua_call_get_info(call_id, &ci);


	my_log_printf("MEDIA_STATUS=%d DIR=%d", ci.media[0].status, ci.media[0].dir);

	my_log_printf("MEDIA_STATUS=%d DIR=%d", ci.media[0].status, ci.media[0].dir);

	PJ_LOG(5, ("TEST", "MEDIA COUNT=%u", ci.media_cnt));

	pjsua_stream_stat stat;

	if (pjsua_call_get_stream_stat(call_id, 0, &stat) == PJ_SUCCESS)
	{
		my_log_printf("RX packets=%u TX packets=%u", stat.rtcp.rx.pkt, stat.rtcp.tx.pkt);
	}

	//pjsua_stream_info si;

	//if (pjsua_call_get_stream_info(call_id, 0, &si) == PJ_SUCCESS)
	//{
	//	printf("STREAM TYPE=%d\n", si.type);

	//	printf("DIR=%d\n", si.info.aud.dir);

	//	printf("ENC=%.*s\n",
	//		(int)si.info.aud.fmt.encoding_name.slen,
	//		si.info.aud.fmt.encoding_name.ptr);
	//}

	pjsua_stream_info si;

	if (pjsua_call_get_stream_info(call_id, 0, &si) == PJ_SUCCESS)
	{
		char tmp[128];

		printf("DIR=%d\n", si.info.aud.dir);

		printf("REMOTE=%s\n", pj_sockaddr_print(&si.info.aud.rem_addr, tmp, sizeof(tmp), 3));
		printf("REMOTE PORT=%d\n", pj_sockaddr_get_port(&si.info.aud.rem_addr));
	}











	pjmedia_transport_info tpinfo;
	pj_bzero(&tpinfo, sizeof(tpinfo));

	if (pjsua_call_get_stream_info(call_id, 0, NULL) == PJ_SUCCESS)
	{
		printf("STREAM INFO AVAILABLE\n");
	}


	printf("\n=== REMOTE INFO ===\n");
	printf("%.*s\n",
		(int)ci.remote_info.slen,
		ci.remote_info.ptr);

	printf("\n=== REMOTE CONTACT ===\n");
	printf("%.*s\n",
		(int)ci.remote_contact.slen,
		ci.remote_contact.ptr);

	for (unsigned i = 0; i < ci.media_cnt; ++i)
	{
		printf(
			"media[%u] type=%d status=%d dir=%d slot=%d\n",
			i,
			ci.media[i].type,
			ci.media[i].status,
			ci.media[i].dir,
			ci.media[i].stream.aud.conf_slot
		);
	}


	char buffer[8192];
	pj_bzero(buffer, sizeof(buffer));
	printf("\n======== CALL DUMP ========\n");
	printf("%s\n", buffer);
	printf("===========================\n");

	pjsua_call_dump(call_id, PJ_TRUE, buffer, sizeof(buffer) - 1, " ");
	buffer[sizeof(buffer) - 1] = '\0';

	printf("\n======== CALL DUMP ========\n");
	printf("%s\n", buffer);
	printf("===========================\n");


	PJ_LOG(5, ("CALLDUMP", "%s", buffer));


	PJ_LOG(5, ("MEDIA", "on_call_media_state: call=%d media_cnt=%u audio_activated=%d", call_id, ci.media_cnt, g_audio_activated));

	PJ_LOG(5, ("MEDIA", "REMOTE RTP=%.*s", (int)ci.remote_info.slen, ci.remote_info.ptr));

	for (unsigned i = 0; i < ci.media_cnt; ++i)
	{
		PJ_LOG(5, ("MEDIA",
			"media[%u] type=%d status=%d dir=%d",
			i,
			ci.media[i].type,
			ci.media[i].status,
			ci.media[i].dir));
	}

	for (unsigned i = 0; i < ci.media_cnt; ++i)
	{
		if (ci.media[i].type == PJMEDIA_TYPE_AUDIO &&
			ci.media[i].status == PJSUA_CALL_MEDIA_ACTIVE)
		{

			PJ_LOG(5, ("MEDIA", "Media[%u]: type=%d status=%d", i, ci.media[i].type, ci.media[i].status));

			// Remove on the 10-8-2026 
			//pj_status_t st = pjsua_set_snd_dev(g_capture_dev, g_playback_dev);
			//printf("SET_SND_DEV=%d\n", st);

			int real_cap = -1;
			int real_play = -1;

			pjsua_get_snd_dev(&real_cap, &real_play);






			PJ_LOG(5, ("AUDIO", "Requested cap=%d play=%d active cap=%d play=%d", g_capture_dev, g_playback_dev, real_cap, real_play));


			PJ_LOG(5, ("AUDIO", "ACTIVE cap=%d play=%d", real_cap, real_play));


			// ✅ Connect conference bridge
			int slot = ci.media[i].stream.aud.conf_slot;

			PJ_LOG(5, ("MEDIA", "CALL=%d SLOT=%d TYPE=%d STATUS=%d", call_id, slot, ci.media[i].type, ci.media[i].status));
			unsigned tx = 0;
			unsigned rx = 0;

			pjsua_conf_port_info pi;

			if (pjsua_conf_get_port_info(slot, &pi) == PJ_SUCCESS)
			{
				printf(
					"\nCONF SLOT=%d TX_LEVEL=%u RX_LEVEL=%u\n",
					slot,
					pi.tx_level_adj,
					pi.rx_level_adj);
			}


			pjsua_get_snd_dev(
				&real_cap,
				&real_play);

			printf(
				"\nACTIVE DEVICES cap=%d play=%d\n",
				real_cap,
				real_play);
			pjmedia_aud_dev_info info;

			if (pjmedia_aud_dev_get_info(real_cap, &info) == PJ_SUCCESS)
			{
				printf(
					"CAPTURE='%s' inputs=%d outputs=%d",
					info.name,
					info.input_count,
					info.output_count);
			}

			if (pjmedia_aud_dev_get_info(real_play, &info) == PJ_SUCCESS)
			{
				printf(
					"PLAYBACK='%s' inputs=%d outputs=%d",
					info.name,
					info.input_count,
					info.output_count);
			}

			create_tap_port();

			if (g_tap_slot == -1)
			{
				pjsua_conf_add_port(
					g_tap_pool,
					(pjmedia_port*)&g_tap_port,
					&g_tap_slot
				);
			}

			// ✅ THIS is the critical line
						//pjsua_conf_connect(slot, 0);

			//pjsua_conf_connect(slot, g_tap_slot);
			pj_status_t c1 = pjsua_conf_connect(slot, 0);
			pj_status_t c2 = pjsua_conf_connect(0, slot);

			printf("CONF_CONNECT call->spk=%d mic->call=%d\n", c1, c2);

			/*		if (ci.media[i].type == PJMEDIA_TYPE_AUDIO)
					{
						if (ci.media[i].status == PJSUA_CALL_MEDIA_ACTIVE)
						{
							PJ_LOG(5, ("MEDIA", "Audio media ACTIVE: conf_slot=%d", ci.media[i].stream.aud.conf_slot));
						}
						else
						{
							PJ_LOG(5, ("MEDIA", "Audio media NOT active, status=%d", ci.media[i].status));
						}
					}*/

		}
		// today
	/*	if (ci.state == PJSIP_INV_STATE_DISCONNECTED)
		{
			g_audio_activated = false;
		}*/
	}



	if (g_onCallMedia)
		g_onCallMedia(call_id);
}



extern "C" __declspec(dllexport)
void pj_connect_call_audio(int call_id)
{
	pjsua_call_info ci;
	pjsua_call_get_info(call_id, &ci);

	for (unsigned i = 0; i < ci.media_cnt; ++i)
	{
		if (ci.media[i].type == PJMEDIA_TYPE_AUDIO &&
			ci.media[i].status == PJSUA_CALL_MEDIA_ACTIVE)
		{
			int slot = ci.media[i].stream.aud.conf_slot;

			// ✅ call audio → speakers
			pjsua_conf_connect(slot, 0);

			// ✅ microphone → call
			pjsua_conf_connect(0, slot);
		}
	}
}

extern "C" __declspec(dllexport)
void pj_dump_call_media(int call_id)
{
	if (!g_pjsua_initialized || call_id < 0)
		return;

	// Register the actual calling thread.
	ensure_thread_registered();

	if (!pjsua_call_is_active(call_id))
		return;

	pjsua_call_info ci;
	pj_bzero(&ci, sizeof(ci));

	pj_status_t status =
		pjsua_call_get_info(call_id, &ci);

	if (status != PJ_SUCCESS)
	{
		PJ_LOG(3, ("MEDIA",
			"Cannot get call info: call=%d status=%d",
			call_id, status));
		return;
	}

	PJ_LOG(5, ("MEDIA",
		"CALL=%d MEDIA_CNT=%u STATE=%d",
		call_id, ci.media_cnt, ci.state));

	for (unsigned i = 0; i < ci.media_cnt; ++i)
	{
		if (ci.media[i].type != PJMEDIA_TYPE_AUDIO)
			continue;

		PJ_LOG(5, ("MEDIA",
			"media[%u] type=%d status=%d slot=%d",
			i,
			ci.media[i].type,
			ci.media[i].status,
			ci.media[i].stream.aud.conf_slot));
	}
}


//extern "C" __declspec(dllexport)
//void pj_dump_call_media(int call_id)
//{
//	pjsua_call_info ci;
//
//	if (pjsua_call_get_info(call_id, &ci) != PJ_SUCCESS)
//		return;
//
//	PJ_LOG(5, ("MEDIA",
//		"MEDIA_CNT=%u STATE=%d",
//		ci.media_cnt,
//		ci.state));
//
//	for (unsigned i = 0; i < ci.media_cnt; i++)
//	{
//		PJ_LOG(5, ("MEDIA",
//			"media[%u] type=%d status=%d slot=%d",
//			i,
//			ci.media[i].type,
//			ci.media[i].status,
//			ci.media[i].stream.aud.conf_slot));
//	}
//}

// ===================================
// AUDIO – PCM STREAMING (optional)
// ===================================
static pj_status_t on_stream_rx(pjmedia_port* port, void* usr, pjmedia_frame* frame)
{
	if (g_onPcmFrame && frame->type == PJMEDIA_FRAME_TYPE_AUDIO)
	{
		g_onPcmFrame(0,
			(const short*)frame->buf,
			frame->size / sizeof(short));
	}
	return PJ_SUCCESS;
}


int pj_probe_audio_devices()
{
	//pj_status_t status;

	//status = pjsua_create();
	//if (status != PJ_SUCCESS) return status;

	//pjsua_config cfg;
	//pjsua_config_default(&cfg);

	//pjsua_media_config media_cfg;
	//pjsua_media_config_default(&media_cfg);

	////pjsua_logging_config g_log_cfg;
	////pjsua_logging_config_default(&g_log_cfg);

	////log_cfg.console_level = 5;        // visible on stdout/debug
	////log_cfg.level = 5;                // internal log level
	////log_cfg.msg_logging = PJ_TRUE;    // full SIP messages

	////log_cfg.log_filename = pj_str(logFilename);


	//status = pjsua_init(&cfg, &log_cfg, &media_cfg);
	//if (status != PJ_SUCCESS) return status;

	//status = pjsua_start();   // ✅ THIS is what creates audio devices
	//if (status != PJ_SUCCESS) return status;

	//// DO NOT register
	//// DO NOT create transports
	//// DO NOT start SIP accounts

	return PJ_SUCCESS;
}

static bool name_matches(const char* a, const char* b)
{
	if (!a || !b) return false;

	char la[256], lb[256];
	strncpy(la, a, sizeof(la)); la[sizeof(la) - 1] = 0;
	strncpy(lb, b, sizeof(lb)); lb[sizeof(lb) - 1] = 0;

	for (char* p = la; *p; ++p) *p = (char)tolower(*p);
	for (char* p = lb; *p; ++p) *p = (char)tolower(*p);

	return strstr(la, lb) || strstr(lb, la);
}

static pj_status_t resolve_audio_by_name(
	const char* cap_name,
	const char* play_name,
	int* cap_idx,
	int* play_idx)
{
	if (!cap_idx || !play_idx)
		return PJ_EINVAL;

	unsigned count = pjmedia_aud_dev_count();

	if (count == 0)
		return PJ_ENOTFOUND;

	*cap_idx = PJMEDIA_AUD_DEFAULT_CAPTURE_DEV;
	*play_idx = PJMEDIA_AUD_DEFAULT_PLAYBACK_DEV;

	bool findCapture =
		cap_name && *cap_name;

	bool findPlayback =
		play_name && *play_name;

	pjmedia_aud_dev_info info;

	for (unsigned i = 0; i < count; ++i)
	{
		if (pjmedia_aud_dev_get_info(i, &info)
			!= PJ_SUCCESS)
			continue;

		if (findCapture &&
			info.input_count > 0 &&
			name_matches(info.name, cap_name))
		{
			*cap_idx = static_cast<int>(i);
			findCapture = false;
		}

		if (findPlayback &&
			info.output_count > 0 &&
			name_matches(info.name, play_name))
		{
			*play_idx = static_cast<int>(i);
			findPlayback = false;
		}
	}

	return PJ_SUCCESS;
}

//static pj_status_t resolve_audio_by_name(
//	const char* cap_name,
//	const char* play_name,
//	int* cap_idx,
//	int* play_idx
//)
//{
//	PJ_LOG(5, ("AUDIO", "***** ENTER resolve_audio_by_name *****"));
//	unsigned count = pjmedia_aud_dev_count();
//
//	if (count == 0)
//	{
//		PJ_LOG(5, ("AUDIO", "***** Count = 0 *****"));
//		return PJ_ENOTFOUND;
//	}
//	PJ_LOG(5, ("AUDIO", "Trying capture='%s'", cap_name));
//	PJ_LOG(5, ("AUDIO", "Trying playback='%s'", play_name));
//
//
//	pjmedia_aud_dev_info info;
//	*cap_idx = -1;
//	*play_idx = -1;
//
//	for (unsigned i = 0; i < count; ++i)
//	{
//		pjmedia_aud_dev_get_info(i, &info);
//
//		PJ_LOG(5, ("AUDIO", "Enumerated device idx=%u name='%s' inputs=%d outputs=%d", i, info.name, info.input_count, info.output_count));
//
//		if (info.input_count > 0 && *cap_idx < 0 && name_matches(info.name, cap_name))
//		{
//			*cap_idx = i;
//
//			PJ_LOG(5, ("AUDIO", "Matched CAPTURE device '%s' → idx=%d", info.name, i));
//
//		}
//		if (info.output_count > 0 && *play_idx < 0 && name_matches(info.name, play_name))
//		{
//			*play_idx = i;
//
//			PJ_LOG(5, ("AUDIO", "Matched PLAYBACK device '%s' → idx=%d", info.name, i));
//
//		}
//		/*if (info.input_count > 0 &&
//			*cap_idx < 0 &&
//			strcmp(info.name, cap_name) == 0)
//		{
//			*cap_idx = i;
//		}
//
//		if (info.output_count > 0 &&
//			*play_idx < 0 &&
//			strcmp(info.name, play_name) == 0)
//		{
//			*play_idx = i;
//		}*/
//	}
//
//	if (*cap_idx < 0 || *play_idx < 0)
//		return PJ_ENOTFOUND;
//	PJ_LOG(5, ("AUDIO", "Resolved cap=%d play=%d", *cap_idx, *play_idx));
//	return PJ_SUCCESS;
//}

static pjsua_logging_config log_cfg;

static void on_call_sdp_created(
	pjsua_call_id call_id,
	pjmedia_sdp_session* sdp,
	pj_pool_t* pool,
	const pjmedia_sdp_session* rem_sdp)
{
	printf(
		"\nSDP CALLBACK call=%d rem_sdp=%p\n",
		call_id,
		rem_sdp);


	char buf[4096];
	int len = pjmedia_sdp_print(sdp, buf, sizeof(buf));
	if (len > 0)
	{
		buf[len] = '\0';
		//PJ_LOG(5, ("SDP", "=== OUTGOING SDP ===\n%s \n", buf));
		printf("\n=== OUTGOING SDP ===\n%s\n", buf);

	}
	if (rem_sdp)
	{
		char buf2[4096];

		int len2 =
			pjmedia_sdp_print(
				rem_sdp,
				buf2,
				sizeof(buf2));

		if (len2 > 0)
		{
			buf2[len2] = 0;

			printf(
				"\n=== REMOTE SDP ===\n%s\n",
				buf2);
		}
	}

}

//static bool g_pjsua_initialized = false;

extern "C" __declspec(dllexport)
int pj_initialize(const char* STUNServer, bool useICE, bool enableLogging)
{
	if (g_pjsua_initialized)
		return PJ_SUCCESS;

	pj_status_t status = pjsua_create();

	if (status != PJ_SUCCESS)
		return status;

	// ==================================
	// PJSUA CONFIGURATION
	// ==================================

	pjsua_config cfg;
	pjsua_config_default(&cfg);

	cfg.cb.on_call_sdp_created = &on_call_sdp_created;
	cfg.cb.on_incoming_call = &on_incoming_call;
	cfg.cb.on_call_state = &on_call_state;
	cfg.cb.on_call_media_state = &on_call_media_state;
	cfg.cb.on_reg_state2 = &on_reg_state2;

	// STUN
	if (STUNServer && *STUNServer)
	{
		cfg.stun_srv_cnt = 1;
		cfg.stun_srv[0] =
			pj_str(const_cast<char*>(STUNServer));
	}
	else
	{
		cfg.stun_srv_cnt = 0;
	}

	// ==================================
	// LOGGING
	// ==================================

	pjsua_logging_config log_cfg;
	pjsua_logging_config_default(&log_cfg);

	if (enableLogging)
	{
		pj_log_set_log_func(&my_log_writer);
		pj_log_set_level(6);

		log_cfg.console_level = 6;
		log_cfg.level = 6;
		log_cfg.msg_logging = PJ_TRUE;
	}

	// ==================================
	// MEDIA CONFIGURATION
	// ==================================

	pjsua_media_config media_cfg;
	pjsua_media_config_default(&media_cfg);

	media_cfg.enable_ice =
		useICE ? PJ_TRUE : PJ_FALSE;

	media_cfg.ice_no_rtcp = PJ_FALSE;
	media_cfg.enable_turn = PJ_FALSE;

	media_cfg.clock_rate = 8000;
	media_cfg.snd_clock_rate = 8000;
	media_cfg.channel_count = 1;

	media_cfg.ec_tail_len = 0;
	media_cfg.snd_auto_close_time = 0;
	media_cfg.no_vad = PJ_FALSE;

	// ==================================
	// INITIALIZE PJSUA
	// ==================================

	status = pjsua_init(
		&cfg,
		&log_cfg,
		&media_cfg);

	if (status != PJ_SUCCESS)
	{
		pjsua_destroy();
		return status;
	}

	g_pjsua_initialized = true;

	PJ_LOG(4, ("INIT", "PJSUA initialized successfully"));

	return PJ_SUCCESS;
}

//extern "C" __declspec(dllexport)
//int pj_initialize(const char* STUNServer, bool useICE, bool enableLogging)
//{
//	if (g_pjsua_initialized)
//		return PJ_SUCCESS;
//
//	pj_status_t status;
//
//	// STEP 1: Create PJSUA
//	status = pjsua_create();
//
//	if (status != PJ_SUCCESS)
//		return status;
//
//	// STEP 2: Configure PJSUA
//	pjsua_config cfg;
//	pjsua_config_default(&cfg);
//
//	if (STUNServer && *STUNServer)
//	{
//		cfg.stun_srv_cnt = 1;
//		cfg.stun_srv[0] = pj_str(
//			const_cast<char*>(STUNServer));
//	}
//	else
//	{
//		cfg.stun_srv_cnt = 0;
//	}
//
//	// Register existing callbacks
//	cfg.cb.on_call_sdp_created = &on_call_sdp_created;
//	cfg.cb.on_incoming_call = &on_incoming_call;
//	cfg.cb.on_call_state = &on_call_state;
//	cfg.cb.on_call_media_state = &on_call_media_state;
//	cfg.cb.on_reg_state2 = &on_reg_state2;
//
//	// STEP 3: Logging configuration
//	pjsua_logging_config log_cfg;
//	pjsua_logging_config_default(&log_cfg);
//
//	// STEP 4: Media configuration
//	pjsua_media_config media_cfg;
//	pjsua_media_config_default(&media_cfg);
//
//
//	media_cfg.enable_ice = useICE ? PJ_TRUE : PJ_FALSE;
//	media_cfg.ice_no_rtcp = PJ_FALSE;
//	media_cfg.enable_turn = PJ_FALSE;
//	media_cfg.no_vad = PJ_FALSE;
//
//	media_cfg.clock_rate = 8000;
//	media_cfg.snd_clock_rate = 8000;
//	media_cfg.channel_count = 1;
//	media_cfg.ec_tail_len = 0;
//	media_cfg.snd_auto_close_time = 0;
//
//	// STEP 5: Initialize PJSUA
//	status = pjsua_init(
//		&cfg,
//		&log_cfg,
//		&media_cfg);
//
//	if (status != PJ_SUCCESS)
//	{
//		pjsua_destroy();
//		return status;
//	}
//
//	g_pjsua_initialized = true;
//
//	return PJ_SUCCESS;
//}

// ===================================
// STARTUP
// ===================================
int pj_start(
	int transport_protocol,
	const char* capture_device_name,   // MMDevice.FriendlyName
	const char* playback_device_name,
	const char* sipUser,      // extension (e.g. "100")
	const char* sipAuthId,    // authentication ID
	const char* sipPass,      // password
	const char* sipDomain,
	int sipPort,
	int localListenPort,
	bool enableLogging,
	const char** codecs,
	int codecCount,
	const char* STUNServer,
	bool useICE
)    // PBX host/IP
{

	bool useStun = (STUNServer && *STUNServer && strlen(STUNServer) > 0);

	//if (enableLogging == TRUE)
	//{
	//	//pj_log_set_log_func(&my_log_writer);
	//	//pj_log_set_level(5);
	//	pjsua_logging_config_default(&log_cfg);
	//	log_cfg.console_level = 6;        // visible on stdout/debug
	//	log_cfg.level = 6;                // internal log level
	//	log_cfg.msg_logging = PJ_TRUE;    // full SIP messages

	//	log_cfg.log_filename = pj_str(logFilename);
	//}

	if (enableLogging == TRUE)
	{
		pj_log_set_log_func(&my_log_writer);

		pj_log_set_level(6);

		pjsua_logging_config_default(&log_cfg);
		log_cfg.console_level = 6;
		log_cfg.level = 6;
		log_cfg.msg_logging = PJ_TRUE;


		my_log_writer(1, "MANUAL TEST", (int)strlen("MANUAL TEST"));
		PJ_LOG(5, ("TEST", "LOGGER INSTALLED"));

	}
	//MessageBoxA(NULL, "STEP 1\n", "Info", MB_OK);


	if (!g_pjsua_initialized)
	{
		return PJ_EINVALIDOP;
	}


	pj_status_t status;

	/*if ((status = pjsua_create()) != PJ_SUCCESS)
		return status;*/

	PJ_LOG(5, ("START", "pjsua_created successfully"));

	//MessageBoxA(NULL, "STEP 2\n", "Info", MB_OK);
	//pjsua_config cfg;
	//pjsua_config_default(&cfg);


	//cfg.cb.on_call_sdp_created = &on_call_sdp_created;
	//cfg.cb.on_incoming_call = &on_incoming_call;
	//cfg.cb.on_call_state = &on_call_state;
	//cfg.cb.on_call_media_state = &on_call_media_state;
	//cfg.cb.on_reg_state2 = &on_reg_state2;

	//MessageBoxA(NULL, "STEP 3\n", "Info", MB_OK);

	// ✅ STUN for NAT traversal
	//if (useStun)
	//{
	//	cfg.stun_srv_cnt = 1;
	//	cfg.stun_srv[0] = pj_str((char*)STUNServer);
	//}
	//else
	//{
	//	cfg.stun_srv_cnt = 0;

	//}
	//cfg.stun_srv_cnt = 1;
	//cfg.stun_srv[0] = pj_str((char*)"stun.l.google.com:19302");



	//pjsua_logging_config log_cfg;
	//pjsua_logging_config_default(&log_cfg);
	//log_cfg.console_level = enableLogging ? 5 : 0;
	//log_cfg.msg_logging = enableLogging ? PJ_TRUE : PJ_FALSE;


	printf("STEP 4\n");



	// enable full SIP messages
	//pjsua_media_config media_cfg;
	//pjsua_media_config_default(&media_cfg);

	//// ✅ safer defaults behind NAT
	//media_cfg.enable_ice = useICE;   // keep simple for now
	//media_cfg.ice_no_rtcp = PJ_FALSE;

	//media_cfg.enable_turn = PJ_FALSE;


	//media_cfg.clock_rate = 8000;


	//media_cfg.snd_clock_rate = 8000;
	//media_cfg.channel_count = 1;
	//media_cfg.ec_tail_len = 0;
	//media_cfg.snd_auto_close_time = -1;

	//// ✅ CRITICAL for UDP behind NAT
	//media_cfg.snd_auto_close_time = 0;
	//media_cfg.no_vad = PJ_FALSE;

	printf("STEP 5 useICE=%d useStun=%d codecCount=%d\n", useICE, useStun, codecCount);



	//if ((status = pjsua_init(&cfg, &log_cfg, &media_cfg)) != PJ_SUCCESS)
	//	return status;



	//pjsua_set_null_snd_dev();

	PJ_LOG(5, ("START", "pjsua_init"));


	// ✅ SAFE WINDOW — resolve by name
	status = resolve_audio_by_name(
		capture_device_name,
		playback_device_name,
		&g_capture_dev,
		&g_playback_dev
	);
	if (status != PJ_SUCCESS)
		return status;

	PJ_LOG(5, ("START", "resolve_audio_by_name"));

	printf("STEP 6\n");
	// today
	//status = pjsua_set_snd_dev(g_capture_dev, g_playback_dev);






	pjsua_transport_config tcfg;
	pjsua_transport_config_default(&tcfg);
	tcfg.port = localListenPort;
	//tcfg.port = 5078;


	tcfg.bound_addr = pj_str((char*)"0.0.0.0");
	//tcfg.public_addr = pj_str((char*)"62.38.66.249"); // your real IPv4

	printf("STEP 7\n");

	// today
//
//	// ------------------------------------------------------
//	// Disable all known codecs first (clean slate)
//	// ------------------------------------------------------
//	for (int i = 0; i < PJ_ARRAY_SIZE(ALL_KNOWN_CODECS); ++i)
//	{
//		char id[32];
//		strncpy(id, ALL_KNOWN_CODECS[i], sizeof(id));
//		id[sizeof(id) - 1] = '\0';
//
//		pj_str_t cid = pj_str(id);
//		
//		
//		
//		pjsua_codec_set_priority(&cid, 0);
//	}
//
//
//	// ======================================================
//// ✅ ENABLE CODECS FROM SETTINGS
//// ======================================================
//	bool anyCodecEnabled = false;
//	int prio = 255;
//
//	for (int i = 0; i < codecCount; ++i)
//	{
//		if (!codecs[i] || !*codecs[i])
//			continue;
//
//
//		char id[32];
//		strncpy(id, codecs[i], sizeof(id));
//		id[sizeof(id) - 1] = '\0';
//
//		pj_str_t cid = pj_str(id);
//		//pj_status_t st = pjsua_codec_set_priority(&cid, prio);
//		//if (st == PJ_SUCCESS)
//		//{
//		//	anyCodecEnabled = true;
//		//	prio -= 10; // preserve priority order
//
//		//}
//	}
//
//
//	// ------------------------------------------------------
//	// FAILSAFE — never allow zero codecs
//	// ------------------------------------------------------
//	if (!anyCodecEnabled)
//	{
//		char pcmu_id[] = "PCMU/8000";
//		pj_str_t pcmu = pj_str(pcmu_id);
//		//pjsua_codec_set_priority(&pcmu, 255);
//
//
//	}
//
//	pj_str_t pcmu = pj_str((char*)"PCMU/8000");
//	pj_str_t pcma = pj_str((char*)"PCMA/8000");
//	pj_str_t dtmf = pj_str((char*)"telephone-event/8000");
//
//	pjsua_codec_set_priority(&pcmu, 255);
//	pjsua_codec_set_priority(&pcma, 254);
//	pjsua_codec_set_priority(&dtmf, 253);







	pjsip_transport_type_e transport_type;
	pjsip_transport_type_e transport_type1 = PJSIP_TRANSPORT_UNSPECIFIED;

	switch (transport_protocol)
	{
	case 1:
		transport_type = PJSIP_TRANSPORT_UDP;

		break;
	case 2:
		transport_type = PJSIP_TRANSPORT_TCP;
		break;
	case 3:
		transport_type = PJSIP_TRANSPORT_TLS;
		break;
	case 6:
		transport_type = PJSIP_TRANSPORT_LOOP;
		break;
	case 128:
		transport_type = PJSIP_TRANSPORT_IPV6;
		break;
	case 129:
		transport_type = PJSIP_TRANSPORT_UDP6;
		break;
	case 130:
		transport_type = PJSIP_TRANSPORT_TCP6;
		break;
	case 131:
		transport_type = PJSIP_TRANSPORT_TLS6;
		break;
	case 4:
		transport_type = PJSIP_TRANSPORT_UDP;
		transport_type1 = PJSIP_TRANSPORT_TCP;
		break;
	default:
		transport_type = PJSIP_TRANSPORT_UDP;
	}

	pjsua_transport_id tcp_id;

	if ((status = pjsua_transport_create(transport_type, &tcfg, &tcp_id)) != PJ_SUCCESS)
		return status;

	printf("STEP 8\n");

	PJ_LOG(5, ("START", "pjsua_transport_create = %d", transport_type));
	if (status == PJ_SUCCESS && transport_type1 != PJSIP_TRANSPORT_UNSPECIFIED)
	{

		status = pjsua_transport_create(transport_type1, &tcfg, NULL);
		PJ_LOG(5, ("START", "pjsua_transport_create1 = %d", transport_type1));
		if (status != PJ_SUCCESS)
			return status;
	}





	// Disable real sound devices – avoids media failure
	//pjsua_set_null_snd_dev();

	//if (g_capture_dev >= 0 && g_playback_dev >= 0)
	//{
	//	PJ_LOG(4, ("AUDIO", "Setting initial audio devices cap=%d play=%d", g_capture_dev, g_playback_dev));

	//	pj_status_t st = pjsua_set_snd_dev(g_capture_dev, g_playback_dev);
	//	if (st != PJ_SUCCESS)
	//	{
	//		PJ_LOG(5, ("AUDIO", "Failed to set initial audio devices, status=%d", st));
	//	}
	//	else
	//	{
	//		g_audio_activated = true;
	//		PJ_LOG(5, ("AUDIO", "Set initial audio devices cap=%d play=%d", g_capture_dev, g_playback_dev));
	//	}

	//}
	//else
	//{
	//	PJ_LOG(3, ("AUDIO", "Audio devices NOT set (invalid indices cap=%d play=%d)", g_capture_dev, g_playback_dev));
	//}





	////// 1. Disable ALL codecs
	//pj_str_t all = pj_str((char*)"*");
	//pjsua_codec_set_priority(&all, 0);


	//pj_str_t pcma = pj_str((char*)"PCMA/8000/1");
	//pj_str_t pcmu = pj_str((char*)"PCMU/8000/1");
	//pj_str_t dtmf = pj_str((char*)"telephone-event/8000");


	//pjsua_codec_set_priority(&pcma, 200); // MOST IMPORTANT
	//pjsua_codec_set_priority(&pcmu, 199);
	//pjsua_codec_set_priority(&dtmf, 180);

	//PJ_LOG(5, ("AUDIO", "Codec priorities set"));




	if ((status = pjsua_start()) != PJ_SUCCESS)
		return status;



	PJ_LOG(5, ("START", "pjsua_start"));

	for (unsigned k = 0; k < codecCount; ++k)
	{
		pj_str_t cid = pj_str((char*)codecs[k]);
		pjsua_codec_set_priority(&cid, 200 - k);
	}

	printf("STEP 9\n");
	pjmedia_aud_dev_info info;

	// Validate explicit capture device
	if (g_capture_dev >= 0)
	{
		status = pjmedia_aud_dev_get_info(
			g_capture_dev, &info);

		if (status != PJ_SUCCESS ||
			info.input_count <= 0)
		{
			return PJ_EINVAL;
		}
	}

	// Validate explicit playback device
	if (g_playback_dev >= 0)
	{
		status = pjmedia_aud_dev_get_info(
			g_playback_dev, &info);

		if (status != PJ_SUCCESS ||
			info.output_count <= 0)
		{
			return PJ_EINVAL;
		}
	}
	//pjmedia_aud_dev_info info;

	//// capture
	//pjmedia_aud_dev_get_info(g_capture_dev, &info);
	//if (info.input_count <= 0)
	//{
	//	PJ_LOG(5, ("AUDIO", "INVALID CAPTURE DEVICE"));
	//	return PJ_EINVAL;
	//}

	//// playback
	//pjmedia_aud_dev_get_info(g_playback_dev, &info);
	//if (info.output_count <= 0)
	//{
	//	PJ_LOG(5, ("AUDIO", "INVALID PLAYBACK DEVICE"));
	//	return PJ_EINVAL;
	//}


	//pjsua_set_null_snd_dev();  // ✅ initializes conference bridge

	pj_status_t st = pjsua_set_snd_dev(g_capture_dev, g_playback_dev);
	if (st != PJ_SUCCESS)
	{
		g_audio_activated = false;
		PJ_LOG(5, ("AUDIO", "Failed to set initial sound device: %d", st));
		return st;

	}
	g_audio_activated = true;


	int real_cap = -1;
	int  real_play = -1;
	pjsua_get_snd_dev(&real_cap, &real_play);

	PJ_LOG(5, ("AUDIO", "Requested cap=%d play=%d | Active cap=%d play=%d", g_capture_dev, g_playback_dev, real_cap, real_play));
	if (status != PJ_SUCCESS)
	{
		g_audio_activated = false;

		PJ_LOG(5, ("AUDIO", "Failed to set sound devices: %d", status));

		return status;
	}

	//pjsua_conf_connect(0, 0);

	//pj_status_t st = pjsua_set_ec(8000, 0);

	//g_audio_activated = true;
	PJ_LOG(5, ("AUDIO", "Sound devices set after pjsua_start"));







	// after pjsua_start()



	// today


		// ==== ACCOUNT ====
	pjsua_acc_config acc_cfg;
	pjsua_acc_config_default(&acc_cfg);

	acc_cfg.transport_id = tcp_id;


	printf("STEP 11\n");

	// Changed when incoming call was not invited
	//acc_cfg.allow_contact_rewrite = PJ_FALSE;
	//acc_cfg.allow_via_rewrite = PJ_FALSE;
	//acc_cfg.contact_rewrite_method = 0;// PJSUA_CONTACT_REWRITE_UNREGISTER;


	// The code above changed to this 
	acc_cfg.allow_contact_rewrite = PJ_TRUE;
	acc_cfg.allow_via_rewrite = PJ_TRUE;
	acc_cfg.contact_rewrite_method = 1;
	acc_cfg.allow_sdp_nat_rewrite = useStun;




	// ✅ ΜΗΝ ρίχνεις κλήσεις σε IP/NAT change
	acc_cfg.drop_calls_on_reg_fail = PJ_FALSE;

	// ✅ Κράτα registration σταθερό
	acc_cfg.reg_timeout = 300;
	acc_cfg.ka_interval = 15;      // ✅ KEEPALIVE (CRITICAL)

	// ✅ NAT-safe behavior



	printf("STEP 12\n");



	char idUri[256];
	sprintf(idUri, "sip:%s@%s:%d", sipUser, sipDomain, sipPort);
	sprintf(idUri, "sip:%s@%s", sipUser, sipDomain);
	acc_cfg.id = pj_str(idUri);

	char regUri[256];
	sprintf(regUri, "sip:%s:%d", sipDomain, sipPort);
	//sprintf(regUri, "sip:%s", sipDomain);
	acc_cfg.reg_uri = pj_str(regUri);

	acc_cfg.cred_count = 1;
	acc_cfg.cred_info[0].realm = pj_str((char*)"*");
	acc_cfg.cred_info[0].scheme = pj_str((char*)"digest");

	// ✅ This is the 3CX Auth ID
	acc_cfg.cred_info[0].username = pj_str((char*)sipAuthId);

	// ✅ Password
	acc_cfg.cred_info[0].data_type = PJSIP_CRED_DATA_PLAIN_PASSWD;
	acc_cfg.cred_info[0].data = pj_str((char*)sipPass);

	printf("STEP 13\n");

	PJ_LOG(5, ("START", "pjsua_acc_add"));

	status = pjsua_acc_add(&acc_cfg, PJ_TRUE, &g_acc);
	if (status != PJ_SUCCESS)
	{
		PJ_LOG(5, ("START", "Failed to add account, status=%d", status));
		return status;
	}
	else
		PJ_LOG(5, ("START", "pjsua_acc_add"));


	// ✅ WAIT until registration completes (simple blocking version)
	for (int i = 0; i < 20; ++i)   // ~2 seconds
	{
		pjsua_acc_info ai;
		pjsua_acc_get_info(g_acc, &ai);

		PJ_LOG(5, ("REG", "waiting... status=%d expires=%d", ai.status, ai.expires));

		if (ai.status == PJSIP_SC_OK && ai.expires > 0)
		{
			g_is_registered = true;
			PJ_LOG(5, ("REG", "REGISTERED ✅"));
			break;
		}

		pj_thread_sleep(100);
	}
	printf("STEP 14\n");

	return status;

	//return pjsua_acc_add(&acc_cfg, PJ_TRUE, &g_acc);
}





extern "C" __declspec(dllexport)
int pj_change_audio_devices(const char* inName, const char* outName)
{
	int cap = -1;
	int play = -1;

	pj_status_t status = resolve_audio_by_name(inName, outName, &cap, &play);
	if (status != PJ_SUCCESS)
	{
		PJ_LOG(5, ("AUDIO", "Failed to resolve devices"));
		return status;
	}

	g_capture_dev = cap;
	g_playback_dev = play;

	PJ_LOG(5, ("AUDIO", "Switching to cap=%d play=%d", cap, play));

	return pjsua_set_snd_dev(cap, play);
}




// ===================================
// SHUTDOWN
// ===================================

extern "C" void pj_wrapper_shutdown()
{


	if (g_logFile)
	{
		fflush(g_logFile);
		fclose(g_logFile);
		g_logFile = nullptr;
	}


	g_audio_activated = false;

	g_capture_dev = -1;
	g_playback_dev = -1;
	g_is_registered = false;

	pjsua_destroy();
	g_pjsua_initialized = false;
}

extern "C" __declspec(dllexport)
int pj_register_current_thread()
{
	if (pj_thread_is_registered())
		return PJ_SUCCESS;

	static thread_local pj_thread_desc desc;
	static thread_local pj_thread_t* thread = nullptr;

	pj_bzero(&desc, sizeof(desc));

	return pj_thread_register("dotnet-thread", desc, &thread);
}


//extern "C" __declspec(dllexport) int pj_register_current_thread()
//{
//	pj_thread_desc desc;
//	pj_thread_t* thread = NULL;
//
//	pj_bzero(&desc, sizeof(desc)); // ensure initialized if required by lib
//	pj_status_t rc = pj_thread_register("dotnet-thread", desc, &thread);
//	if (rc != PJ_SUCCESS) {
//		return (int)rc;
//	}
//
//	// success
//	return 0;
//}




// ===================================
// CALL CONTROL
// ===================================

extern "C" int pj_make_call(const char* targetUri)
{


	//MessageBoxA(NULL, "PJ_MAKE_CALL ENTERED", "PJWRAPPER", MB_OK);




	if (!targetUri)
	{
		//MessageBoxA(NULL, "-1", "PJWRAPPER", MB_OK);
		return -1;
	}

	size_t len = strlen(targetUri);
	//MessageBoxA(NULL, "STEP 1", "PJWRAPPER", MB_OK);
	char tmp[128];
	sprintf_s(tmp, "uri len=%zu\n", len);

	//MessageBoxA(NULL, "STEP 2", "PJWRAPPER", MB_OK);



	//PJ_LOG(5, ("MAKECALL", "Getting in, targetUri='%s'", targetUri));
	//if (!g_is_registered)
	//{
	//	PJ_LOG(5, ("CALL", "Call blocked – account not registered yet"));
	//	return PJ_EINVALIDOP;
	//}
	//PJ_LOG(5, ("MAKECALL", "It is registered, targetUri='%s'", targetUri));

	//printf(">>> ENTER pj_make_call\n");
	//fflush(stdout);
	//printf(">>> ENTER pj_make_call after flush\n");




	char uriCopy[512];

	//MessageBoxA(NULL, "STEP 3", "PJWRAPPER", MB_OK);


	strncpy_s(uriCopy, sizeof(uriCopy), targetUri, _TRUNCATE);
	printf(">>> ENTER pj_make_call after strncpy_s\n");
	// ✅ SAFETY CHECK — authoritative account state

	//MessageBoxA(NULL, "STEP 4", "PJWRAPPER", MB_OK);
	//PJ_LOG(5, ("MAKECALL", "ENTER"));
	//PJ_LOG(5, ("MAKECALL", "g_acc=%d", g_acc));

	printf("URI before register=%s\n", targetUri);
	ensure_thread_registered();
	printf("URI after register=%s\n", targetUri);

	//MessageBoxA(NULL, "STEP 5", "PJWRAPPER", MB_OK);


	if (!g_pjsua_initialized)
	{
		OutputDebugStringA("PJSIP NOT INITIALIZED\n");
		return -1;
	}

	if (g_acc == PJSUA_INVALID_ID)
	{
		OutputDebugStringA("INVALID SIP ACCOUNT\n");
		return -1;
	}

	if (!pjsua_acc_is_valid(g_acc))
	{
		OutputDebugStringA("SIP ACCOUNT DOES NOT EXIST\n");
		return -1;
	}


	pjsua_acc_info ai;
	memset(&ai, 0, sizeof(ai));

	printf("sizeof(pjsua_acc_info)=%zu\n", sizeof(pjsua_acc_info));




	pj_status_t st = pjsua_acc_get_info(g_acc, &ai);

	//MessageBoxA(NULL, "STEP 6", "PJWRAPPER", MB_OK);

	//PJ_LOG(5, ("MAKECALL", "Acc state: has_registration=%d status=%d expires=%d", ai.has_registration, ai.status, ai.expires));

	//PJ_LOG(5, ("MAKECALL", "acc_info rc=%d status=%d expires=%d", st, ai.status, ai.expires));
	printf("st=%d\n", st);
	printf("status=%d\n", ai.status);
	printf("expires=%d\n", ai.expires);

	if (st != PJ_SUCCESS || !ai.has_registration || ai.status != PJSIP_SC_OK || ai.expires <= 0)
	{
		//MessageBoxA(NULL, "STEP 61", "PJWRAPPER", MB_OK);
		PJ_LOG(5, ("MAKECALL", "Blocked: account not registered"));
		return PJ_EINVALIDOP;
	}
	//MessageBoxA(NULL, "STEP 7", "PJWRAPPER", MB_OK);

	if (ai.expires < 30)
	{
		PJ_LOG(5, ("MAKECALL", "Registration expired → refreshing"));
		//MessageBoxA(NULL, "STEP 71", "PJWRAPPER", MB_OK);
		pjsua_acc_set_registration(g_acc, PJ_TRUE);
		return PJ_EBUSY;   // tell caller to retry shortly
	}


	PJ_LOG(5, ("MAKECALL", "Moving on"));

	/*if (g_acc == -1)
	{
		PJ_LOG(5, ("MAKECALL", "Account not initialized, targetUri='%s'", targetUri));
		return -1;

	}*/

	PJ_LOG(5, ("MAKE CALL", "Making call to URI='%s'", uriCopy));

	pjsua_call_id call_id = -1;
	//MessageBoxA(NULL, "STEP 8", "PJWRAPPER", MB_OK);
	char dst_buf[256];
	strncpy_s(dst_buf, uriCopy, sizeof(dst_buf));
	dst_buf[sizeof(dst_buf) - 1] = '\0';

	pj_str_t dst = pj_str(dst_buf);

	//MessageBoxA(NULL, "STEP 9", "PJWRAPPER", MB_OK);

	//pjsua_call_setting call_opt;
	//pjsua_call_setting_default(&call_opt);


	////call_opt.flag = 0;
	//call_opt.aud_cnt = 1;
	//call_opt.vid_cnt = 0;

	//pj_thread_sleep(200);  // 200ms

	PJ_LOG(5, ("MAKECALL", "About to call: acc=%d, aud_dev=%d/%d", g_acc, g_capture_dev, g_playback_dev));


	pj_status_t status = pjsua_call_make_call(g_acc, &dst, NULL, NULL, NULL, &call_id);


	PJ_LOG(5, ("MAKECALL", "make_call returned status=%d call_id=%d", status, call_id));

	printf("make_call status=%d call_id=%d\n", status, call_id);

	if (status != PJ_SUCCESS)
		return -1;
	//MessageBoxA(NULL, "STEP 10", "PJWRAPPER", MB_OK);
	return call_id;

}

extern "C" int pj_answer_call(int callId, int code)
{
	return pjsua_call_answer(callId, code, NULL, NULL);
}

//void ensure_thread_registered()
//{
//	if (!pj_thread_is_registered())
//	{
//		static thread_local pj_thread_desc desc;
//		static thread_local pj_thread_t* thread;
//
//		pj_bzero(&desc, sizeof(desc));
//		pj_thread_register("csharp_thread", desc, &thread);
//	}
//}
//

extern "C" int pj_hangup_call(int callId)
{
	//ensure_thread_registered();

	if (callId < 0)
		return PJ_EINVAL;
	pjsua_call_info ci;
	pj_status_t st = pjsua_call_get_info(callId, &ci);
	if (st != PJ_SUCCESS)
		return st;
	if (ci.state == PJSIP_INV_STATE_DISCONNECTED)
		return PJ_SUCCESS;
	return pjsua_call_hangup(callId, 0, NULL, NULL);
}

extern "C" __declspec(dllexport)
int pj_get_call_state_safe(int callId)
{
	pjsua_call_info info;

	if (pjsua_call_get_info(callId, &info) != PJ_SUCCESS)
	{
		return -1; // invalid call
	}

	return info.state;
}


extern "C" int pj_hold_call(int callId)
{
	return pjsua_call_set_hold(callId, NULL);
}

extern "C" __declspec(dllexport)
int pj_get_call_state(int callId)
{

	if (callId < 0)
		return -1;

	if (!pjsua_call_is_active(callId))  // ✅ CRITICAL CHECK
		return -1;

	pjsua_call_info ci;

	if (pjsua_call_get_info(callId, &ci) != PJ_SUCCESS)
		return -1;

	return (int)ci.state;

}

extern "C" __declspec(dllexport)
int pj_conf_disconnect(int src_slot, int dst_slot)
{
	return pjsua_conf_disconnect(src_slot, dst_slot);
}

extern "C" __declspec(dllexport)
int pj_conf_connect(int src_slot, int dst_slot)
{
	return pjsua_conf_connect(src_slot, dst_slot);
}


extern "C" __declspec(dllexport)
int pj_get_call_conf_slot(int call_id)
{
	pjsua_call_info ci;
	if (pjsua_call_get_info(call_id, &ci) != PJ_SUCCESS)
		return -1;

	for (unsigned i = 0; i < ci.media_cnt; ++i)
	{
		if (ci.media[i].type == PJMEDIA_TYPE_AUDIO)
			return ci.media[i].stream.aud.conf_slot;
	}

	return -1;
}

extern "C" int pj_unhold_call(int callId)
{
	return pjsua_call_reinvite(callId, PJ_TRUE, NULL);
}

//extern "C" int pj_blind_transfer(int callId, const char* targetUri)
//{
//	char dst_buf[256];
//	strncpy(dst_buf, targetUri, sizeof(dst_buf));
//	dst_buf[sizeof(dst_buf) - 1] = '\0';
//
//	pj_str_t dst = pj_str(dst_buf);
//
//
//	return pjsua_call_xfer(callId, &dst, NULL);
//
//
//}

static std::list<std::string> g_transfer_targets;

extern "C" int pj_blind_transfer(int callId, const char* targetUri)
{
	g_transfer_targets.emplace_back(targetUri);
	const std::string& stored = g_transfer_targets.back();

	//pj_pool_t* pool = pjsua_pool_create("xfer", 512, 512);

	pj_str_t dst;

	dst.ptr = (char*)stored.c_str();
	dst.slen = (pj_ssize_t)stored.length();


	//pj_strdup2(pool, &dst, targetUri);


	int res = pjsua_call_xfer(callId, &dst, NULL);

	// ❗ DO NOT release pool immediately if async (see below)

	return res;
}



std::string pj_get_call_remote_uri_safe(int callId)
{
	ensure_thread_registered();

	pjsua_call_info ci;
	if (pjsua_call_get_info(callId, &ci) != PJ_SUCCESS)
		return "";

	return std::string(ci.remote_info.ptr, ci.remote_info.slen);
}


static std::string g_remoteUri;

extern "C" __declspec(dllexport)
const char* pj_get_call_remote_uri(int callId)
{

	//static std::string result;

	//result = pj_get_call_remote_uri_safe(callId);
	//return result.c_str();

	g_remoteUri = pj_get_call_remote_uri_safe(callId);
	return g_remoteUri.c_str();


	//return pj_get_call_remote_uri_safe(callId);
	//static char uri[256];

	//pjsua_call_info ci;
	//pjsua_call_get_info(callId, &ci);

	//pj_ansi_snprintf(uri, sizeof(uri), "%.*s", (int)ci.remote_info.slen, ci.remote_info.ptr);

	//return uri;



}

extern "C" __declspec(dllexport)
int pj_call_xfer_replaces(int callA, int callB)
{

	pjsua_msg_data msg;
	pjsua_msg_data_init(&msg);

	return pjsua_call_xfer_replaces(callA, callB, 0, &msg);
}

extern "C" __declspec(dllexport)
int pj_call_xfer(int callId, const char* dest)
{

	pj_str_t uri = pj_str((char*)dest);

	return pjsua_call_xfer(callId, &uri, NULL);

}

// ===============================
// AUDIO DEVICE ENUMERATION (NEW API)
// ===============================



extern "C" int pj_set_audio_devices(int inputDev, int outputDev)
{

	/*if (g_audio_activated)
	{
		PJ_LOG(5, ("AUDIO", "FATAL: SetAudioDevices called after audio activation"));
		return PJ_EINVALIDOP;
	}*/

	g_capture_dev = inputDev;
	g_playback_dev = outputDev;


	//pj_status_t st = pjsua_set_snd_dev(inputDev, outputDev);
	//if (st != PJ_SUCCESS)
	//{
	//	PJ_LOG(5, ("AUDIO", "Failed to apply audio devices cap=%d play=%d", inputDev, outputDev));
	//	g_audio_activated = false;
	//	return st;
	//}



	//PJ_LOG(5, ("AUDIO", "Audio devices applied cap=%d play=%d", inputDev, outputDev));
	//g_audio_activated = true;

	return PJ_SUCCESS; // store only, do NOT touch audio yet


}

extern "C" int pj_use_default_audio_devices()
{
	return pjsua_set_snd_dev(
		PJMEDIA_AUD_DEFAULT_CAPTURE_DEV,
		PJMEDIA_AUD_DEFAULT_PLAYBACK_DEV
	);
}

