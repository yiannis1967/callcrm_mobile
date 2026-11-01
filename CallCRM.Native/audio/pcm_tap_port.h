#pragma once

#include <pjmedia.h>
#include <functional>
#include <string>

class PcmTapPort
{
public:
    std::function<void(const pj_int16_t*, size_t)> OnPcm;
    std::string role;
    pjmedia_port port;

    PcmTapPort(const std::string& role);
    ~PcmTapPort();
};