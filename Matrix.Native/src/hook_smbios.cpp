#include "matrix_native/spoof_hooks.hpp"

#include "matrix_native/smbios_rewrite.hpp"

#include <cstring>
#include <format>
#include <mutex>
#include <vector>

namespace matrix_native {

namespace {

RuntimeState* g_state = nullptr;
using GetSystemFirmwareTableFn = UINT(WINAPI*)(DWORD, DWORD, PVOID, DWORD);
GetSystemFirmwareTableFn g_orig_get_firmware_table = nullptr;

std::mutex g_cache_mutex;
std::vector<std::uint8_t> g_rewritten_table;
bool g_cache_valid = false;
bool g_cache_attempted = false;

constexpr DWORD kProviderRsmb = 0x52534D42u;

bool EnsureRewrittenTableLocked(RuntimeState& state) {
    if (g_cache_valid) {
        return true;
    }
    if (g_orig_get_firmware_table == nullptr) {
        return false;
    }
    const UINT native_size = g_orig_get_firmware_table(kProviderRsmb, 0, nullptr, 0);
    if (native_size == 0 || native_size > 16u * 1024u * 1024u) {
        state.logger.WriteLine("WARN",
                               std::format("SMBIOS native snapshot failed stage=size error={}", ::GetLastError()));
        return false;
    }
    std::vector<std::uint8_t> raw(native_size);
    UINT got = g_orig_get_firmware_table(kProviderRsmb, 0, raw.data(), native_size);
    if (got == 0) {
        state.logger.WriteLine("WARN",
                               std::format("SMBIOS native snapshot failed stage=read error={}", ::GetLastError()));
        return false;
    }
    if (got > raw.size()) {
        raw.resize(got);
        got = g_orig_get_firmware_table(kProviderRsmb, 0, raw.data(), got);
        if (got == 0 || got > raw.size()) {
            state.logger.WriteLine("WARN",
                                   std::format("SMBIOS native snapshot failed stage=read error={}", ::GetLastError()));
            return false;
        }
    }
    raw.resize(got);

    std::vector<std::uint8_t> rewritten;
    std::string error;
    if (!RewriteSmbiosTable(raw, state.profile, rewritten, error)) {
        state.logger.WriteLine("WARN", std::format("SMBIOS rewrite failed stage={} offset={}",
                                                   error.empty() ? "unknown" : error, raw.size()));
        state.logger.WriteLine(
            "WARN", std::format("SMBIOS rewrite fallback provider=RSMB table={} native_size={}", 0, native_size));
        return false;
    }
    g_rewritten_table = std::move(rewritten);
    g_cache_valid = true;
    g_cache_attempted = true;
    return true;
}

UINT WINAPI GetSystemFirmwareTableDetour(DWORD provider, DWORD table_id, PVOID buffer, DWORD buffer_size) {
    if (g_orig_get_firmware_table == nullptr) {
        return 0;
    }
    if (provider != kProviderRsmb || table_id != 0 || g_state == nullptr || !g_state->profile.loaded) {
        return g_orig_get_firmware_table(provider, table_id, buffer, buffer_size);
    }

    std::scoped_lock lock(g_cache_mutex);
    if (!g_cache_valid && !g_cache_attempted) {
        (void)EnsureRewrittenTableLocked(*g_state);
    }
    if (!g_cache_valid) {
        return g_orig_get_firmware_table(provider, table_id, buffer, buffer_size);
    }

    const UINT required = static_cast<UINT>(g_rewritten_table.size());
    if (buffer == nullptr || buffer_size == 0) {
        return required;
    }
    if (buffer_size < required) {
        ::SetLastError(ERROR_INSUFFICIENT_BUFFER);
        return required;
    }
    std::memcpy(buffer, g_rewritten_table.data(), required);
    ::SetLastError(ERROR_SUCCESS);
    return required;
}

}

bool InstallSmbiosHooks(RuntimeState& state) {
    g_state = &state;
    if (!state.hooks.CreateAndEnableHookApi(L"kernel32.dll", "GetSystemFirmwareTable",
                                            reinterpret_cast<void*>(&GetSystemFirmwareTableDetour),
                                            reinterpret_cast<void**>(&g_orig_get_firmware_table))) {
        state.logger.WriteLine("ERROR", "SMBIOS hook failed stage=resolve-export GetSystemFirmwareTable");
        return false;
    }
    state.logger.WriteLine("INFO", "SMBIOS hook ready");
    return true;
}

}
