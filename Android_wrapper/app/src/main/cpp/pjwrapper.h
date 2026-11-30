#pragma once
#include <pjsua-lib/pjsua.h>

#ifdef _WIN32
#define PJ_EXPORT __declspec(dllexport)
#define PJ_CALL __cdecl
#else
#define PJ_EXPORT __attribute__((visibility("default")))
#define PJ_CALL
#endif


#ifdef __cplusplus
extern "C" {
#endif

	// === C# callback typedefs (MUST be CDECL) ===
	typedef void(PJ_CALL* CALLBACK_INCOMING_CALL)(int callId, const char* from);
	typedef void(PJ_CALL* CALLBACK_CALL_STATE)(int callId, int state);
	typedef void(PJ_CALL* CALLBACK_CALL_MEDIA)(int callId);
	typedef void(PJ_CALL* CALLBACK_PCM_FRAME)(int callId, const short* data, int samples);

	// === Startup / Shutdown ===
	// sipUser     => extension number (SIP identity user)
	// sipAuthId   => authentication ID used with password
	// sipPass     => password
	// sipDomain   => e.g. "pbx.company.com"
	// sipPort     => e.g. 5060, 5061, 7000
	// localPort   => 0 = auto, or custom SIP listen port
	PJ_EXPORT
		int pj_start(
			int transport_protocol,
			const char* capture_device_name,   // MMDevice.FriendlyName
			const char* playback_device_name,
			const char* sipUser,
			const char* sipAuthId,
			const char* sipPass,
			const char* sipDomain,
			int sipPort,
			int localPort,
			bool enableLogging,
			const char** codecs,
			int codecCount,
			const char* STUNServer, 
			bool useICE );

	PJ_EXPORT void pj_wrapper_shutdown();

	PJ_EXPORT int pj_probe_audio_devices(void);

	// === Call Control ===
	PJ_EXPORT	 int pj_make_call(const char* targetUri);
	PJ_EXPORT int pj_answer_call(int callId, int code);
	PJ_EXPORT int pj_hangup_call(int callId);
	PJ_EXPORT int pj_hold_call(int callId);
	PJ_EXPORT int pj_unhold_call(int callId);
	PJ_EXPORT int pj_blind_transfer(int callId, const char* targetUri);

	// === Callback registration ===
	PJ_EXPORT void pj_set_on_incoming_call(CALLBACK_INCOMING_CALL cb);
	PJ_EXPORT void pj_set_on_call_state(CALLBACK_CALL_STATE cb);
	PJ_EXPORT void pj_set_on_call_media(CALLBACK_CALL_MEDIA cb);
	PJ_EXPORT void pj_set_on_pcm_frame(CALLBACK_PCM_FRAME cb);

	// === Audio device switching ===
	PJ_EXPORT        int pj_set_audio_devices(int inputDev, int outputDev);


	PJ_EXPORT        void pj_enable_file_logging(const char* path);

	PJ_EXPORT        void set_managed_log_callback(void(*cb)(const char*));

	
	
	extern "C" PJ_EXPORT        void pj_dump_call_media(int call_id);


#ifdef __cplusplus
}
#endif