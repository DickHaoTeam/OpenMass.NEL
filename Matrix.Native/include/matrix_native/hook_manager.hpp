#pragma once

#include <windows.h>

#include <mutex>
#include <vector>

namespace matrix_native {

class HookManager {
  public:
    HookManager() = default;
    ~HookManager();

    HookManager(const HookManager&) = delete;
    HookManager& operator=(const HookManager&) = delete;
    HookManager(HookManager&&) = delete;
    HookManager& operator=(HookManager&&) = delete;

    [[nodiscard]] bool Initialize();
    void Uninitialize() noexcept;

    [[nodiscard]] bool CreateAndEnableHook(void* target, void* detour, void** original_out);
    [[nodiscard]] bool CreateAndEnableHookApi(const wchar_t* module_name, const char* proc_name, void* detour,
                                              void** original_out, void** target_out = nullptr);

    [[nodiscard]] bool DisableAll() noexcept;
    [[nodiscard]] bool IsInitialized() const noexcept {
        return initialized_;
    }

    [[nodiscard]] static bool PinModule(HMODULE module) noexcept;
    [[nodiscard]] static bool PinModuleByName(const wchar_t* module_name) noexcept;

  private:
    std::mutex mutex_;
    bool initialized_ = false;
    std::vector<void*> targets_;
};

}
