#include "matrix_native/module_hooks.hpp"
#include "matrix_native/peb_unlink.hpp"
#include "matrix_native/runtime.hpp"

#include <windows.h>

namespace {
matrix_native::RuntimeState g_state{};
matrix_native::RuntimeContext g_context{};
}

BOOL APIENTRY DllMain(HMODULE module, DWORD reason, LPVOID) {
    if (reason == DLL_PROCESS_ATTACH) {
        ::DisableThreadLibraryCalls(module);
        g_context.module = module;
        g_context.state = &g_state;
        (void)matrix_native::UnlinkModuleFromPeb(module);

        HANDLE thread = ::CreateThread(nullptr, 0, &matrix_native::BootstrapWorker, &g_context, 0, nullptr);
        if (thread == nullptr) {
            return FALSE;
        }
        ::CloseHandle(thread);
    }
    return TRUE;
}
