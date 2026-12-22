#include "matrix_native/runtime.hpp"

#include "matrix_native/ipc_server.hpp"
#include "matrix_native/jvm_bridge.hpp"
#include "matrix_native/module_hooks.hpp"
#include "matrix_native/platform_util.hpp"
#include "matrix_native/spoof_hooks.hpp"

#include <format>

namespace matrix_native {

DWORD WINAPI BootstrapWorker(LPVOID param) {
    auto* ctx = static_cast<RuntimeContext*>(param);
    if (ctx == nullptr || ctx->module == nullptr || ctx->state == nullptr) {
        return ERROR_INVALID_PARAMETER;
    }
    RuntimeState& state = *ctx->state;
    state.module = ctx->module;
    state.module_path = GetModuleFilePath(ctx->module);
    state.base_dir = GetModuleDirectoryPath(ctx->module);
    if (!state.base_dir.empty()) {
        (void)state.logger.OpenForCurrentProcess(state.base_dir);
    }
    state.logger.WriteLine("INFO", "initialization begin");

    if (!InitializeProfileFromBootstrap(state)) {
        state.logger.WriteLine("ERROR", "Bootstrap activation failed reason=ipc-bootstrap");
        return ERROR_FILE_NOT_FOUND;
    }

    const char* process_flag = state.profile.flags.process_bypass ? "enabled" : "disabled";
    const char* network_flag = state.profile.flags.network_bypass ? "enabled" : "disabled";
    const char* module_flag = state.profile.flags.module_bypass ? "enabled" : "disabled";
    state.logger.WriteLine("INFO", std::format("Runtime hook selection process={} network={} module={}", process_flag,
                                               network_flag, module_flag));

    if (!state.hooks.Initialize()) {
        state.logger.WriteLine("WARN", "MinHook initialization failed; continuing without installed hooks");
    }

    if (state.profile.flags.hwid_spoof) {
        if (!InstallGpuHooks(state)) {
            state.logger.WriteLine("ERROR", "HWID hooks failed component=gpu_hook");
        }
        if (!InstallAdapterHooks(state)) {
            state.logger.WriteLine("ERROR", "HWID hooks failed component=adapter_hook");
        }
        if (!InstallRegistryHooks(state)) {
            state.logger.WriteLine("ERROR", "HWID hooks failed component=registry_hook");
        }
        if (!InstallSmbiosHooks(state)) {
            state.logger.WriteLine("ERROR", "HWID hooks failed component=smbios_hook");
        }
        if (!InstallWmiHooks(state)) {
            state.logger.WriteLine("ERROR", "HWID hooks failed component=wmi_hook");
        }
        if (!InstallAccountHooks(state)) {
            state.logger.WriteLine("ERROR", "HWID hooks failed component=account_hook");
        }
        state.logger.WriteLine("INFO", "HWID hooks ready");
    }

    if (state.profile.flags.process_bypass) {
        if (!InstallProcessBypassHooks(state)) {
            state.logger.WriteLine("ERROR", "Runtime hooks incomplete process=failed");
        }
    }
    if (state.profile.flags.network_bypass) {
        if (!InstallNetworkBypassHooks(state)) {
            state.logger.WriteLine("ERROR", "Runtime hooks incomplete network=failed");
        }
    }
    if (state.profile.flags.module_bypass) {
        if (!InstallModuleBypassHooks(state)) {
            state.logger.WriteLine("ERROR", "Runtime hooks incomplete module=failed");
        }
    }

    if (state.profile.flags.packet_redirect_old) {
        if (!InstallLoadLibraryTrigger(state)) {
            state.logger.WriteLine("ERROR",
                                   "IPC bootstrap legacy packet redirect trigger installation failed; continuing");
        }
    }
    if (state.profile.flags.packet_redirect || state.profile.flags.ghost_client) {
        (void)StartJvmPipeline(state);
    }

    if (!StartIpcServer(state)) {
        state.logger.WriteLine("ERROR", "Bootstrap activation failed reason=ipc-bootstrap");
        return ERROR_GEN_FAILURE;
    }
    if (!state.profile.flags.ghost_client) {
        state.ready = true;
    }
    state.logger.WriteLine("INFO", "runtime ready; starting command worker");
    state.logger.WriteLine("INFO", "runtime initialization complete");
    return ERROR_SUCCESS;
}

}
