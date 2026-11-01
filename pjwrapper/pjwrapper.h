#pragma once
#include <pjsua-lib/pjsua.h>

#ifdef __cplusplus
extern "C" {
#endif

	// === C# callback typedefs (MUST be CDECL) ===
	typedef void(__cdecl* CALLBACK_INCOMING_CALL)(int callId, const char* from);
	typedef void(__cdecl* CALLBACK_CALL_STATE)(int callId, int state);
	typedef void(__cdecl* CALLBACK_CALL_MEDIA)(int callId);
	typedef void(__cdecl* CALLBACK_PCM_FRAME)(int callId, const short* data, int samples);

	// === Startup / Shutdown ===
	// sipUser     => extension number (SIP identity user)
	// sipAuthId   => authentication ID used with password
	// sipPass     => password
	// sipDomain   => e.g. "pbx.company.com"
	// sipPort     => e.g. 5060, 5061, 7000
	// localPort   => 0 = auto, or custom SIP listen port
	__declspec(dllexport)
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

	__declspec(dllexport) void pj_wrapper_shutdown();

	__declspec(dllexport) int pj_probe_audio_devices(void);

	// === Call Control ===
	__declspec(dllexport) int pj_make_call(const char* targetUri);
	__declspec(dllexport) int pj_answer_call(int callId, int code);
	__declspec(dllexport) int pj_hangup_call(int callId);
	__declspec(dllexport) int pj_hold_call(int callId);
	__declspec(dllexport) int pj_unhold_call(int callId);
	__declspec(dllexport) int pj_blind_transfer(int callId, const char* targetUri);

	// === Callback registration ===
	__declspec(dllexport) void pj_set_on_incoming_call(CALLBACK_INCOMING_CALL cb);
	__declspec(dllexport) void pj_set_on_call_state(CALLBACK_CALL_STATE cb);
	__declspec(dllexport) void pj_set_on_call_media(CALLBACK_CALL_MEDIA cb);
	__declspec(dllexport) void pj_set_on_pcm_frame(CALLBACK_PCM_FRAME cb);

	// === Audio device switching ===
	__declspec(dllexport)        int pj_set_audio_devices(int inputDev, int outputDev);


	__declspec(dllexport)        void pj_enable_file_logging(const char* path);

	__declspec(dllexport)        void set_managed_log_callback(void(*cb)(const char*));

	
	
	extern "C" __declspec(dllexport)        void pj_dump_call_media(int call_id);


#ifdef __cplusplus
}
#endif