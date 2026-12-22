#include "matrix_native/hook_manager.hpp"

#include "MinHook.h"

namespace matrix_native {

HookManager::~HookManager() {
    Uninitialize();
}

bool HookManager::Initialize() {
    std::scoped_lock lock(mutex_);
    if (initialized_) {
        return true;
    }
    if (MH_Initialize() != MH_OK) {
        return false;
    }
    initialized_ = true;
    return true;
}

void HookManager::Uninitialize() noexcept {
    std::scoped_lock lock(mutex_);
    if (!initialized_) {
        return;
    }
    (void)MH_DisableHook(MH_ALL_HOOKS);
    for (void* target : targets_) {
        (void)MH_RemoveHook(target);
    }
    targets_.clear();
    (void)MH_Uninitialize();
    initialized_ = false;
}

bool HookManager::CreateAndEnableHook(void* target, void* detour, void** original_out) {
    if (target == nullptr || detour == nullptr) {
        return false;
    }

    std::scoped_lock lock(mutex_);
    if (!initialized_) {
        return false;
    }
    if (MH_CreateHook(target, detour, original_out) != MH_OK) {
        return false;
    }
    if (MH_EnableHook(target) != MH_OK) {
        (void)MH_RemoveHook(target);
        return false;
    }
    targets_.push_back(target);
    return true;
}

bool HookManager::CreateAndEnableHookApi(const wchar_t* module_name, const char* proc_name, void* detour,
                                         void** original_out, void** target_out) {
    if (module_name == nullptr || proc_name == nullptr || detour == nullptr) {
        return false;
    }
    HMODULE mod = ::GetModuleHandleW(module_name);
    if (mod == nullptr) {
        return false;
    }
    FARPROC proc = ::GetProcAddress(mod, proc_name);
    if (proc == nullptr) {
        return false;
    }
    void* target = reinterpret_cast<void*>(proc);
    if (!CreateAndEnableHook(target, detour, original_out)) {
        return false;
    }
    if (target_out != nullptr) {
        *target_out = target;
    }
    return true;
}

bool HookManager::DisableAll() noexcept {
    std::scoped_lock lock(mutex_);
    if (!initialized_) {
        return true;
    }
    return MH_DisableHook(MH_ALL_HOOKS) == MH_OK;
}

bool HookManager::PinModule(HMODULE module) noexcept {
    if (module == nullptr) {
        return false;
    }
    HMODULE pinned = nullptr;
    return ::GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_PIN | GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS,
                                reinterpret_cast<LPCWSTR>(module), &pinned) != FALSE;
}

bool HookManager::PinModuleByName(const wchar_t* module_name) noexcept {
    if (module_name == nullptr) {
        return false;
    }
    HMODULE pinned = nullptr;
    return ::GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_PIN, module_name, &pinned) != FALSE;
}

}
