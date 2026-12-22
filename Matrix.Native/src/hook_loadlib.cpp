#include "matrix_native/spoof_hooks.hpp"

#include "matrix_native/config.hpp"
#include "matrix_native/jvm_bridge.hpp"
#include "matrix_native/platform_util.hpp"

#include <atomic>
#include <format>
#include <string>

namespace matrix_native {

namespace {

RuntimeState* g_trigger_state = nullptr;
using LoadLibraryAFn = HMODULE(WINAPI*)(LPCSTR);
LoadLibraryAFn g_orig_load_library_a = nullptr;
std::atomic<bool> g_triggered{false};

HMODULE WINAPI LoadLibraryADetour(LPCSTR library_name) {
    HMODULE result = g_orig_load_library_a != nullptr ? g_orig_load_library_a(library_name) : nullptr;
    if (library_name != nullptr && g_trigger_state != nullptr && !g_triggered.load()) {
        std::string path(library_name);
        for (char& ch : path) {
            if (ch == '/')
                ch = '\\';
        }
        const std::size_t sep = path.find_last_of('\\');
        const std::string_view base =
            sep == std::string::npos ? std::string_view(path) : std::string_view(path).substr(sep + 1);
        if (EqualsIgnoreCaseAscii(base, WideToUtf8(config::kTriggerModuleName))) {
            if (g_trigger_state->logger.IsOpen()) {
                g_trigger_state->logger.WriteLine("INFO", "Legacy packet redirect triggered api=LoadLibraryA");
            }
            if (StartJvmPipeline(*g_trigger_state)) {
                g_triggered = true;
            } else if (g_trigger_state->logger.IsOpen()) {
                g_trigger_state->logger.WriteLine("WARN",
                                                  "Legacy packet redirect startup failed; next load will retry");
            }
        }
    }
    return result;
}

}

bool InstallLoadLibraryTrigger(RuntimeState& state) {
    g_trigger_state = &state;
    HMODULE kernel32 = ::GetModuleHandleW(L"kernel32.dll");
    if (kernel32 != nullptr) {
        (void)state.hooks.PinModule(kernel32);
    }
    FARPROC proc =
        ::GetProcAddress(kernel32 != nullptr ? kernel32 : ::GetModuleHandleW(L"kernel32.dll"), "LoadLibraryA");
    if (proc == nullptr) {
        state.logger.WriteLine("ERROR", "Legacy packet redirect trigger hook failed api=LoadLibraryA error=resolve");
        return false;
    }
    if (!state.hooks.CreateAndEnableHook(reinterpret_cast<void*>(proc), reinterpret_cast<void*>(&LoadLibraryADetour),
                                         reinterpret_cast<void**>(&g_orig_load_library_a))) {
        state.logger.WriteLine(
            "ERROR", std::format("Legacy packet redirect trigger hook failed api=LoadLibraryA target={} error={}",
                                 static_cast<void*>(proc), ::GetLastError()));
        return false;
    }
    if (::GetModuleHandleW(config::kTriggerModuleName) != nullptr) {
        state.logger.WriteLine(
            "INFO", "Legacy packet redirect armed after MaxHook.dll was loaded; trigger requires another load request");
    }
    state.logger.WriteLine("INFO", "Legacy packet redirect armed; waiting for LoadLibraryA(MaxHook.dll)");
    return true;
}

}
