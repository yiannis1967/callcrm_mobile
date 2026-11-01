#ifndef __PJ_CONFIG_SITE_H__
#define __PJ_CONFIG_SITE_H__

/* Platform */
#define PJ_IS_BIG_ENDIAN 0
#define PJ_IS_LITTLE_ENDIAN 1
#define PJ_WIN32 1
#define PJ_MSC 1

#ifndef PJ_WIN32_WINNT
#define PJ_WIN32_WINNT 0x0601
#endif


/* Core configuration */
#define PJ_HAS_EXCEPTION_HANDLING 1
#define PJ_LOG_MAX_LEVEL 5
#define PJ_ENABLE_EXTRA_CHECK 1

/* Audio: WMME only */
#define PJMEDIA_HAS_WMME            1
#define PJMEDIA_HAS_WASAPI          0
#define PJMEDIA_HAS_ALSA            0
#define PJMEDIA_HAS_PORTAUDIO       0

/* Disable video */
#define PJMEDIA_HAS_VIDEO           0
#define PJMEDIA_VIDEO_DEV_HAS_OPENGL 0
#define PJMEDIA_VIDEO_DEV_HAS_SDL    0

/* Disable all resamplers (modern API uses only RESAMPLE_IMP) */
#define PJMEDIA_RESAMPLE_IMP        PJMEDIA_RESAMPLE_IMP_NONE

/* Disable old deprecated defines */
#undef PJMEDIA_HAS_LIBRESAMPLE
#undef PJMEDIA_HAS_SPEEX_RESAMPLER
#undef PJMEDIA_HAS_BUILTIN_RESAMPLE

/* Codecs */
#define PJMEDIA_HAS_G711_CODEC      1
#define PJMEDIA_HAS_L16_CODEC       1
#define PJMEDIA_HAS_G722_CODEC      0
#define PJMEDIA_HAS_OPUS_CODEC      0
#define PJMEDIA_HAS_SPEEX_CODEC     0
#define PJMEDIA_HAS_ILBC_CODEC      0
#define PJMEDIA_HAS_GSM_CODEC       0

/* Security */
#define PJMEDIA_HAS_SRTP            0
#define PJMEDIA_SRTP_HAS_DTLS       0

/* NAT */
#define PJNATH_HAS_STUN             1
#define PJNATH_HAS_TURN             1

#endif