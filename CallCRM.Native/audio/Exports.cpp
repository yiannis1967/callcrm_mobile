#include "pcm_tap_port.h"
#include <string.h>

static void(*g_micCb)(const short*, int) = nullptr;
static void(*g_remoteCb)(const short*, int) = nullptr;

extern "C"
{
    __declspec(dllexport)
        void SetAudioCallbacks(
            void(*micCallback)(const short*, int),
            void(*remoteCallback)(const short*, int))
    {
        g_micCb = micCallback;
        g_remoteCb = remoteCallback;
    }

    __declspec(dllexport)
        PcmTapPort* CreatePcmTap(const char* role)
    {
        auto tap = new PcmTapPort(role);

        tap->OnPcm = [=](const pj_int16_t* pcm, size_t count)
        {
            if (strcmp(role, "mic") == 0 && g_micCb)
                g_micCb(pcm, (int)count);

            if (strcmp(role, "remote") == 0 && g_remoteCb)
                g_remoteCb(pcm, (int)count);
        };

        return tap;
    }

    __declspec(dllexport)
        void DestroyPcmTap(PcmTapPort* tap)
    {
        delete tap;
    }

    __declspec(dllexport)
        pjmedia_port* GetPcmTapPort(PcmTapPort* tap)
    {
        if (!tap)
            return nullptr;
        return &tap->port;
    }
}