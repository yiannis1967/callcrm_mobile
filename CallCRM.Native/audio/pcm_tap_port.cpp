#include "pcm_tap_port.h"
#include <pjmedia.h>
#include <pjlib.h>
#include <string.h>

static pj_status_t TapPutFrame(pjmedia_port* p, pjmedia_frame* frame)
{
    PcmTapPort* self = (PcmTapPort*)p->port_data.pdata;

    if (!self->OnPcm || frame->size == 0)
        return PJ_SUCCESS;

    const pj_int16_t* pcm = (const pj_int16_t*)frame->buf;
    size_t count = frame->size / sizeof(pj_int16_t);

    self->OnPcm(pcm, count);
    return PJ_SUCCESS;
}

PcmTapPort::PcmTapPort(const std::string& r)
    : role(r)
{
    // Zero initialize entire structure
    memset(&port, 0, sizeof(port));

    // ONLY field guaranteed to exist
    port.info.name = pj_str(const_cast<char*>("pcmtap"));

    // Required callback
    port.put_frame = &TapPutFrame;

    // Store pointer to this object
    port.port_data.pdata = this;
}

PcmTapPort::~PcmTapPort()
{
}