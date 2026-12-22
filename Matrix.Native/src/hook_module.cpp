#include "matrix_native/spoof_hooks.hpp"

#include "matrix_native/module_allowlist.hpp"
#include "matrix_native/platform_util.hpp"

#include <algorithm>
#include <format>

namespace matrix_native {

namespace {

RuntimeState* g_state = nullptr;
using K32EnumProcessModulesFn = BOOL(WINAPI*)(HANDLE, HMODULE*, DWORD, LPDWORD);
using K32GetModuleBaseNameWFn = DWORD(WINAPI*)(HANDLE, HMODULE, LPWSTR, DWORD);
K32EnumProcessModulesFn g_orig_enum_modules = nullptr;
K32GetModuleBaseNameWFn g_get_module_base_name = nullptr;

BOOL WINAPI K32EnumProcessModulesDetour(HANDLE process, HMODULE* modules, DWORD cb, LPDWORD needed) {
    if (g_orig_enum_modules == nullptr)
        return FALSE;
    const BOOL result = g_orig_enum_modules(process, modules, cb, needed);
    if (!result || modules == nullptr || needed == nullptr || cb == 0) {
        return result;
    }
    const DWORD available_bytes = std::min<DWORD>(*needed, cb);
    const DWORD native_count = available_bytes / static_cast<DWORD>(sizeof(HMODULE));
    if (native_count == 0) {
        return result;
    }

    DWORD kept = 0;
    for (DWORD i = 0; i < native_count; ++i) {
        wchar_t base_name[260]{};
        bool allowed = false;
        if (g_get_module_base_name != nullptr && g_get_module_base_name(process, modules[i], base_name, 260) != 0) {
            allowed = IsAllowedModuleName(base_name);
        }
        if (allowed) {
            modules[kept++] = modules[i];
        }
    }
    *needed = kept * static_cast<DWORD>(sizeof(HMODULE));
    if (g_state != nullptr) {
        g_state->logger.WriteLine("INFO",
                                  std::format("Module K32EnumProcessModules native={} allowed={}", native_count, kept));
    }
    return TRUE;
}

}

bool InstallModuleBypassHooks(RuntimeState& state) {
    g_state = &state;
    HMODULE kernel32 = ::GetModuleHandleW(L"kernel32.dll");
    if (kernel32 == nullptr) {
        state.logger.WriteLine("ERROR", "Module hook failed stage=resolve-export error=6");
        return false;
    }
    FARPROC enum_proc = ::GetProcAddress(kernel32, "K32EnumProcessModules");
    FARPROC base_proc = ::GetProcAddress(kernel32, "K32GetModuleBaseNameW");
    if (base_proc == nullptr) {
        HMODULE kernelbase = ::GetModuleHandleW(L"kernelbase.dll");
        base_proc = kernelbase != nullptr ? ::GetProcAddress(kernelbase, "K32GetModuleBaseNameW") : nullptr;
    }
    if (enum_proc == nullptr || base_proc == nullptr) {
        state.logger.WriteLine("ERROR", "Module hook failed stage=resolve-export K32EnumProcessModules");
        return false;
    }
    g_get_module_base_name = reinterpret_cast<K32GetModuleBaseNameWFn>(base_proc);
    (void)state.hooks.PinModule(kernel32);
    if (!state.hooks.CreateAndEnableHook(reinterpret_cast<void*>(enum_proc),
                                         reinterpret_cast<void*>(&K32EnumProcessModulesDetour),
                                         reinterpret_cast<void**>(&g_orig_enum_modules))) {
        state.logger.WriteLine("ERROR", "Module hook failed api=K32EnumProcessModules stage=minhook-install");
        return false;
    }
    state.logger.WriteLine("INFO", "Module hook ready K32EnumProcessModules allowlist=144");
    return true;
}

}
