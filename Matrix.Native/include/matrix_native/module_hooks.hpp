#pragma once

#include "matrix_native/hook_manager.hpp"
#include "matrix_native/hwid_profile.hpp"
#include "matrix_native/logger.hpp"

#include <windows.h>

#include <atomic>
#include <cstdint>
#include <string>

namespace matrix_native {

struct RuntimeState {
    HMODULE module = nullptr;
    std::wstring module_path;
    std::wstring base_dir;
    Logger logger;
    HookManager hooks;
    HwidProfile profile;

    std::atomic<bool> profile_loaded{false};
    std::atomic<bool> ready{false};
    std::atomic<bool> ipc_ready{false};
    std::atomic<bool> sync_token_redirected{false};
    std::atomic<bool> ghost_ready{false};
    std::atomic<bool> shutting_down{false};
    std::atomic<bool> jvm_pipeline_started{false};
    std::atomic<std::uint16_t> active_relay_port{0};
};

}
