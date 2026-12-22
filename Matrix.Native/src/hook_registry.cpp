#include "matrix_native/spoof_hooks.hpp"

#include "matrix_native/platform_util.hpp"
#include "matrix_native/smbios_rewrite.hpp"

#include <winternl.h>

#include <cstddef>
#include <cstring>
#include <format>
#include <mutex>
#include <string>
#include <unordered_map>
#include <vector>

namespace matrix_native {

namespace {

RuntimeState* g_state = nullptr;
std::mutex g_key_mutex;
std::unordered_map<HKEY, std::wstring> g_key_paths;

using RegOpenKeyWFn = LSTATUS(APIENTRY*)(HKEY, LPCWSTR, PHKEY);
using RegOpenKeyAFn = LSTATUS(APIENTRY*)(HKEY, LPCSTR, PHKEY);
using RegCreateKeyExWFn = LSTATUS(APIENTRY*)(HKEY, LPCWSTR, DWORD, LPWSTR, DWORD, REGSAM, const LPSECURITY_ATTRIBUTES,
                                             PHKEY, LPDWORD);
using RegCreateKeyExAFn = LSTATUS(APIENTRY*)(HKEY, LPCSTR, DWORD, LPSTR, DWORD, REGSAM, const LPSECURITY_ATTRIBUTES,
                                             PHKEY, LPDWORD);
using RegCloseKeyFn = LSTATUS(APIENTRY*)(HKEY);
using RegQueryValueExWFn = LSTATUS(APIENTRY*)(HKEY, LPCWSTR, LPDWORD, LPDWORD, LPBYTE, LPDWORD);
using RegQueryValueExAFn = LSTATUS(APIENTRY*)(HKEY, LPCSTR, LPDWORD, LPDWORD, LPBYTE, LPDWORD);
using RegGetValueWFn = LSTATUS(APIENTRY*)(HKEY, LPCWSTR, LPCWSTR, DWORD, LPDWORD, PVOID, LPDWORD);
using NtQueryKeyFn = NTSTATUS(NTAPI*)(HANDLE, ULONG, PVOID, ULONG, PULONG);
constexpr ULONG kKeyNameInformation = 3u;

RegOpenKeyWFn g_orig_reg_open_w = nullptr;
RegOpenKeyAFn g_orig_reg_open_a = nullptr;
RegCreateKeyExWFn g_orig_reg_create_w = nullptr;
RegCreateKeyExAFn g_orig_reg_create_a = nullptr;
RegCloseKeyFn g_orig_reg_close = nullptr;
RegQueryValueExWFn g_orig_reg_query_w = nullptr;
RegQueryValueExAFn g_orig_reg_query_a = nullptr;
RegGetValueWFn g_orig_reg_get_w = nullptr;
NtQueryKeyFn g_orig_nt_query_key = nullptr;

struct KeyNameInfo {
    ULONG name_length;
    WCHAR name[1];
};

std::wstring PredefinedRootName(HKEY key) {
    if (key == HKEY_CLASSES_ROOT)
        return L"HKCR";
    if (key == HKEY_CURRENT_USER)
        return L"HKCU";
    if (key == HKEY_LOCAL_MACHINE)
        return L"HKLM";
    if (key == HKEY_USERS)
        return L"HKU";
    if (key == HKEY_PERFORMANCE_DATA)
        return L"HKPD";
    if (key == HKEY_CURRENT_CONFIG)
        return L"HKCC";
    return {};
}

std::wstring NormalizeRegistryPath(std::wstring path) {
    std::wstring lower = ToLowerAscii(path);
    auto replace_prefix = [&path, &lower](std::wstring_view from, std::wstring_view to) {
        if (lower.rfind(from, 0) == 0) {
            path = std::wstring(to) + path.substr(from.size());
            lower = ToLowerAscii(path);
        }
    };
    replace_prefix(L"\\registry\\machine", L"HKLM");
    replace_prefix(L"\\registry\\user", L"HKU");
    replace_prefix(L"\\registry\\a", L"HKCR");
    return path;
}

std::wstring QueryKeyPathRaw(HKEY key) {
    if (key == nullptr)
        return {};
    const std::wstring root = PredefinedRootName(key);
    if (!root.empty())
        return root;

    {
        std::scoped_lock lock(g_key_mutex);
        const auto it = g_key_paths.find(key);
        if (it != g_key_paths.end()) {
            return it->second;
        }
    }
    if (g_orig_nt_query_key == nullptr)
        return {};

    std::vector<std::uint8_t> buffer(2048, 0);
    ULONG returned = 0;
    const NTSTATUS st =
        g_orig_nt_query_key(key, kKeyNameInformation, buffer.data(), static_cast<ULONG>(buffer.size()), &returned);
    if (st < 0) {
        return {};
    }
    const auto* info = reinterpret_cast<const KeyNameInfo*>(buffer.data());
    constexpr std::size_t kNameOffset = offsetof(KeyNameInfo, name);
    if (info->name_length == 0 || (info->name_length & 1u) != 0 || info->name_length > buffer.size() - kNameOffset) {
        return {};
    }
    std::wstring path(info->name, info->name_length / sizeof(wchar_t));
    return NormalizeRegistryPath(std::move(path));
}

std::wstring ComposeKeyPath(HKEY parent, const wchar_t* subkey) {
    std::wstring base = QueryKeyPathRaw(parent);
    if (subkey != nullptr && *subkey != L'\0') {
        if (!base.empty())
            base.push_back(L'\\');
        base.append(subkey);
    }
    return base;
}

void TrackKey(HKEY key, const std::wstring& path) {
    if (key == nullptr || path.empty() || !PredefinedRootName(key).empty())
        return;
    std::scoped_lock lock(g_key_mutex);
    if (g_key_paths.size() > 4096) {
        g_key_paths.clear();
    }
    g_key_paths[key] = path;
}

void UntrackKey(HKEY key) {
    if (key == nullptr)
        return;
    std::scoped_lock lock(g_key_mutex);
    g_key_paths.erase(key);
}

std::string WideToAnsi(std::wstring_view text) {
    if (text.empty())
        return {};
    const int needed =
        ::WideCharToMultiByte(CP_ACP, 0, text.data(), static_cast<int>(text.size()), nullptr, 0, nullptr, nullptr);
    if (needed <= 0)
        return {};
    std::string out(static_cast<std::size_t>(needed), '\0');
    ::WideCharToMultiByte(CP_ACP, 0, text.data(), static_cast<int>(text.size()), out.data(), needed, nullptr, nullptr);
    return out;
}

bool BuildSpoofValue(const std::wstring& path, const std::wstring& value_name, std::wstring& out) {
    if (g_state == nullptr || !g_state->profile.loaded)
        return false;
    const HwidProfile& p = g_state->profile;
    const std::wstring lower_name = ToLowerAscii(value_name);
    auto assign_if = [&out](const std::string& value) -> bool {
        if (value.empty())
            return false;
        out = Utf8ToWide(value);
        return !out.empty();
    };

    if (lower_name == L"machineguid") {
        std::uint8_t uuid[16]{};
        if (TryParseUuidCanonical(p.system_uuid, uuid)) {
            out = Utf8ToWide(FormatUuidLower(uuid));
            return !out.empty();
        }
        return assign_if(p.system_uuid);
    }
    if (lower_name == L"productid") {
        if (p.system_uuid.empty() && p.processor_id.empty())
            return false;
        const std::string material = p.system_uuid + "|" + p.processor_id;
        const std::uint64_t hash = Fnv1a64(material);
        const std::uint64_t tail = (hash * 0x9E3779B97F4A7C15ULL) >> 40u;
        out = std::format(L"{:05X}-{:05X}-{:05X}-{:05X}", static_cast<unsigned>(hash & 0xFFFFFu),
                          static_cast<unsigned>((hash >> 20) & 0xFFFFFu),
                          static_cast<unsigned>((hash >> 40) & 0xFFFFFu), static_cast<unsigned>(tail & 0xFFFFFu));
        return true;
    }
    if (lower_name == L"processorname" || lower_name == L"processornamestring") {
        return assign_if(p.processor_name);
    }
    if (lower_name == L"vendoridentifier")
        return assign_if(p.processor_vendor_id);
    if (lower_name == L"identifier")
        return assign_if(p.processor_id);
    if (lower_name == L"baseboardproduct")
        return assign_if(p.baseboard_product);
    if (lower_name == L"systemproductname")
        return assign_if(p.system_product);
    if (lower_name == L"baseboardmanufacturer")
        return assign_if(p.baseboard_manufacturer);
    if (lower_name == L"systemmanufacturer")
        return assign_if(p.system_manufacturer);
    if (lower_name == L"driverdesc" || lower_name == L"devicedesc") {
        if (ContainsIgnoreCaseAscii(WideToUtf8(path), "network") && !p.adapters.empty()) {
            const AdapterProfileEntry& e = p.adapters.front();
            if (!e.description.empty())
                return assign_if(e.description);
            if (!e.name.empty())
                return assign_if(e.name);
        }
        return assign_if(p.gpu_name);
    }
    return false;
}

LSTATUS ReplaceQueryW(const std::wstring& path, const std::wstring& value_name, LPDWORD type, LPBYTE data, LPDWORD size,
                      bool& handled) {
    handled = false;
    std::wstring replacement;
    if (!BuildSpoofValue(path, value_name, replacement)) {
        return ERROR_SUCCESS;
    }
    handled = true;
    if (size == nullptr) {
        return ERROR_INVALID_PARAMETER;
    }
    const std::size_t bytes = (replacement.size() + 1) * sizeof(wchar_t);
    if (type != nullptr)
        *type = REG_SZ;
    if (data == nullptr) {
        *size = static_cast<DWORD>(bytes);
        return ERROR_SUCCESS;
    }
    if (*size < bytes) {
        if (g_state != nullptr) {
            g_state->logger.WriteLine("WARN", std::format("Registry replacement buffer-too-small path={} value={} "
                                                          "required={} capacity={}",
                                                          WideToUtf8(path), WideToUtf8(value_name), bytes, *size));
        }
        *size = static_cast<DWORD>(bytes);
        return ERROR_MORE_DATA;
    }
    std::memcpy(data, replacement.c_str(), bytes);
    *size = static_cast<DWORD>(bytes);
    if (g_state != nullptr) {
        g_state->logger.WriteLine("INFO", std::format("Registry probe path={} value={} status=0 type=REG_SZ",
                                                      WideToUtf8(path), WideToUtf8(value_name)));
    }
    return ERROR_SUCCESS;
}

LSTATUS ReplaceQueryA(const std::wstring& path, const std::wstring& value_name, LPDWORD type, LPBYTE data, LPDWORD size,
                      bool& handled) {
    handled = false;
    std::wstring replacement_w;
    if (!BuildSpoofValue(path, value_name, replacement_w)) {
        return ERROR_SUCCESS;
    }
    handled = true;
    if (size == nullptr)
        return ERROR_INVALID_PARAMETER;
    const std::string replacement = WideToAnsi(replacement_w);
    const std::size_t bytes = replacement.size() + 1;
    if (type != nullptr)
        *type = REG_SZ;
    if (data == nullptr) {
        *size = static_cast<DWORD>(bytes);
        return ERROR_SUCCESS;
    }
    if (*size < bytes) {
        *size = static_cast<DWORD>(bytes);
        return ERROR_MORE_DATA;
    }
    std::memcpy(data, replacement.c_str(), bytes);
    *size = static_cast<DWORD>(bytes);
    return ERROR_SUCCESS;
}

LSTATUS APIENTRY RegOpenKeyWDetour(HKEY key, LPCWSTR subkey, PHKEY result) {
    const LSTATUS st = g_orig_reg_open_w(key, subkey, result);
    if (st == ERROR_SUCCESS && result != nullptr) {
        TrackKey(*result, ComposeKeyPath(key, subkey));
    }
    return st;
}

LSTATUS APIENTRY RegOpenKeyADetour(HKEY key, LPCSTR subkey, PHKEY result) {
    const LSTATUS st = g_orig_reg_open_a(key, subkey, result);
    if (st == ERROR_SUCCESS && result != nullptr) {
        TrackKey(*result, ComposeKeyPath(key, subkey != nullptr ? Utf8ToWide(subkey).c_str() : nullptr));
    }
    return st;
}

LSTATUS APIENTRY RegCreateKeyExWDetour(HKEY key, LPCWSTR subkey, DWORD reserved, LPWSTR cls, DWORD options, REGSAM sam,
                                       const LPSECURITY_ATTRIBUTES sa, PHKEY result, LPDWORD disposition) {
    const LSTATUS st = g_orig_reg_create_w(key, subkey, reserved, cls, options, sam, sa, result, disposition);
    if (st == ERROR_SUCCESS && result != nullptr) {
        TrackKey(*result, ComposeKeyPath(key, subkey));
    }
    return st;
}

LSTATUS APIENTRY RegCreateKeyExADetour(HKEY key, LPCSTR subkey, DWORD reserved, LPSTR cls, DWORD options, REGSAM sam,
                                       const LPSECURITY_ATTRIBUTES sa, PHKEY result, LPDWORD disposition) {
    const LSTATUS st = g_orig_reg_create_a(key, subkey, reserved, cls, options, sam, sa, result, disposition);
    if (st == ERROR_SUCCESS && result != nullptr) {
        TrackKey(*result, ComposeKeyPath(key, subkey != nullptr ? Utf8ToWide(subkey).c_str() : nullptr));
    }
    return st;
}

LSTATUS APIENTRY RegCloseKeyDetour(HKEY key) {
    UntrackKey(key);
    return g_orig_reg_close(key);
}

LSTATUS APIENTRY RegQueryValueExWDetour(HKEY key, LPCWSTR value_name, LPDWORD reserved, LPDWORD type, LPBYTE data,
                                        LPDWORD size) {
    if (value_name != nullptr && g_state != nullptr && g_state->profile.loaded) {
        const std::wstring path = QueryKeyPathRaw(key);
        const std::wstring name(value_name);
        bool handled = false;
        const LSTATUS st = ReplaceQueryW(path, name, type, data, size, handled);
        if (handled) {
            (void)reserved;
            return st;
        }
    }
    return g_orig_reg_query_w(key, value_name, reserved, type, data, size);
}

LSTATUS APIENTRY RegQueryValueExADetour(HKEY key, LPCSTR value_name, LPDWORD reserved, LPDWORD type, LPBYTE data,
                                        LPDWORD size) {
    if (value_name != nullptr && g_state != nullptr && g_state->profile.loaded) {
        const std::wstring path = QueryKeyPathRaw(key);
        const std::wstring name = Utf8ToWide(value_name);
        bool handled = false;
        const LSTATUS st = ReplaceQueryA(path, name, type, data, size, handled);
        if (handled) {
            (void)reserved;
            return st;
        }
    }
    return g_orig_reg_query_a(key, value_name, reserved, type, data, size);
}

LSTATUS APIENTRY RegGetValueWDetour(HKEY key, LPCWSTR subkey, LPCWSTR value_name, DWORD flags, LPDWORD type, PVOID data,
                                    LPDWORD size) {
    if (value_name != nullptr && g_state != nullptr && g_state->profile.loaded) {
        std::wstring path = QueryKeyPathRaw(key);
        if (subkey != nullptr && *subkey != L'\0') {
            if (!path.empty())
                path.push_back(L'\\');
            path.append(subkey);
        }
        bool handled = false;
        const LSTATUS st = ReplaceQueryW(path, value_name, type, static_cast<LPBYTE>(data), size, handled);
        if (handled) {
            (void)flags;
            return st;
        }
    }
    return g_orig_reg_get_w(key, subkey, value_name, flags, type, data, size);
}

NTSTATUS NTAPI NtQueryKeyDetour(HANDLE key, ULONG info_class, PVOID buffer, ULONG length, PULONG result_length) {
    return g_orig_nt_query_key(key, info_class, buffer, length, result_length);
}

bool HookApi(RuntimeState& state, const wchar_t* module_name, const char* proc_name, void* detour, void** original) {
    if (!state.hooks.CreateAndEnableHookApi(module_name, proc_name, detour, original)) {
        state.logger.WriteLine("ERROR", std::format("registry hook failed stage=create export={}", proc_name));
        return false;
    }
    return true;
}

}

bool InstallRegistryHooks(RuntimeState& state) {
    g_state = &state;
    HMODULE advapi = ::LoadLibraryW(L"advapi32.dll");
    if (advapi == nullptr) {
        state.logger.WriteLine("ERROR",
                               std::format("registry hook failed stage=load-advapi32 error={}", ::GetLastError()));
        return false;
    }
    (void)state.hooks.PinModule(advapi);

    HMODULE ntdll = ::GetModuleHandleW(L"ntdll.dll");
    if (ntdll != nullptr) {
        FARPROC nt_query_key = ::GetProcAddress(ntdll, "NtQueryKey");
        if (nt_query_key != nullptr) {
            (void)state.hooks.PinModule(ntdll);
            (void)state.hooks.CreateAndEnableHook(reinterpret_cast<void*>(nt_query_key),
                                                  reinterpret_cast<void*>(&NtQueryKeyDetour),
                                                  reinterpret_cast<void**>(&g_orig_nt_query_key));
        }
    }

    bool ok = true;
    ok &= HookApi(state, L"advapi32.dll", "RegOpenKeyW", reinterpret_cast<void*>(&RegOpenKeyWDetour),
                  reinterpret_cast<void**>(&g_orig_reg_open_w));
    ok &= HookApi(state, L"advapi32.dll", "RegOpenKeyA", reinterpret_cast<void*>(&RegOpenKeyADetour),
                  reinterpret_cast<void**>(&g_orig_reg_open_a));
    ok &= HookApi(state, L"advapi32.dll", "RegCreateKeyExW", reinterpret_cast<void*>(&RegCreateKeyExWDetour),
                  reinterpret_cast<void**>(&g_orig_reg_create_w));
    ok &= HookApi(state, L"advapi32.dll", "RegCreateKeyExA", reinterpret_cast<void*>(&RegCreateKeyExADetour),
                  reinterpret_cast<void**>(&g_orig_reg_create_a));
    ok &= HookApi(state, L"advapi32.dll", "RegCloseKey", reinterpret_cast<void*>(&RegCloseKeyDetour),
                  reinterpret_cast<void**>(&g_orig_reg_close));
    ok &= HookApi(state, L"advapi32.dll", "RegQueryValueExW", reinterpret_cast<void*>(&RegQueryValueExWDetour),
                  reinterpret_cast<void**>(&g_orig_reg_query_w));
    ok &= HookApi(state, L"advapi32.dll", "RegQueryValueExA", reinterpret_cast<void*>(&RegQueryValueExADetour),
                  reinterpret_cast<void**>(&g_orig_reg_query_a));
    ok &= HookApi(state, L"advapi32.dll", "RegGetValueW", reinterpret_cast<void*>(&RegGetValueWDetour),
                  reinterpret_cast<void**>(&g_orig_reg_get_w));
    if (ok) {
        state.logger.WriteLine("INFO", "registry hooks ready count=8 + NtQueryKey");
    }
    return ok;
}

}
