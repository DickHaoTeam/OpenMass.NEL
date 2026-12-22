#include "matrix_native/spoof_hooks.hpp"

#include "matrix_native/config.hpp"
#include "matrix_native/platform_util.hpp"

#include <winternl.h>

#include <algorithm>
#include <cstring>
#include <format>
#include <mutex>
#include <string>
#include <unordered_set>

namespace matrix_native {

namespace {

RuntimeState* g_state = nullptr;

using NtQuerySystemInformationFn = NTSTATUS(NTAPI*)(SYSTEM_INFORMATION_CLASS, PVOID, ULONG, PULONG);
using OpenProcessFn = HANDLE(WINAPI*)(DWORD, BOOL, DWORD);
using QueryFullProcessImageNameWFn = BOOL(WINAPI*)(HANDLE, DWORD, LPWSTR, PDWORD);
using CreateFileWFn = HANDLE(WINAPI*)(LPCWSTR, DWORD, DWORD, LPSECURITY_ATTRIBUTES, DWORD, DWORD, HANDLE);
using GetModuleFileNameAFn = DWORD(WINAPI*)(HMODULE, LPSTR, DWORD);
using GetModuleFileNameWFn = DWORD(WINAPI*)(HMODULE, LPWSTR, DWORD);
using CloseHandleFn = BOOL(WINAPI*)(HANDLE);

NtQuerySystemInformationFn g_orig_nt_query_system = nullptr;
OpenProcessFn g_orig_open_process = nullptr;
QueryFullProcessImageNameWFn g_orig_query_process_name = nullptr;
CreateFileWFn g_orig_create_file = nullptr;
GetModuleFileNameAFn g_orig_get_module_name_a = nullptr;
GetModuleFileNameWFn g_orig_get_module_name_w = nullptr;
CloseHandleFn g_orig_close_handle = nullptr;

std::mutex g_mark_mutex;
std::unordered_set<HANDLE> g_marked_handles;
std::wstring g_real_main_path;

constexpr ULONG kSystemProcessInformationClass = 5;
constexpr ULONG kSystemExtendedProcessInformationClass = 57;
constexpr ULONG kSystemFullProcessInformationClass = 64;

struct SystemProcessEntryHeader {
    ULONG NextEntryOffset;
    ULONG NumberOfThreads;
    LARGE_INTEGER WorkingSetPrivateSize;
    ULONG HardFaultCount;
    ULONG NumberOfThreadsHighWatermark;
    ULONGLONG CycleTime;
    LARGE_INTEGER CreateTime;
    LARGE_INTEGER UserTime;
    LARGE_INTEGER KernelTime;
    UNICODE_STRING ImageName;
    LONG BasePriority;
    ULONG Padding0;
    ULONG_PTR UniqueProcessId;
    ULONG_PTR InheritedFromUniqueProcessId;
};
static_assert(offsetof(SystemProcessEntryHeader, ImageName) == 0x38);
static_assert(offsetof(SystemProcessEntryHeader, UniqueProcessId) == 0x50);

std::wstring GetRealMainPath() {
    if (!g_real_main_path.empty()) {
        return g_real_main_path;
    }
    if (g_orig_get_module_name_w == nullptr) {
        return {};
    }
    std::wstring path(MAX_PATH, L'\0');
    for (;;) {
        const DWORD len = g_orig_get_module_name_w(nullptr, path.data(), static_cast<DWORD>(path.size()));
        if (len == 0) {
            return {};
        }
        if (len < path.size()) {
            path.resize(len);
            return path;
        }
        if (path.size() >= 32768) {
            return {};
        }
        path.resize(path.size() * 2);
    }
}

std::wstring BuildVirtualLauncherPath() {
    const std::wstring current = GetRealMainPath();
    if (current.size() >= 2 && current[1] == L':' &&
        ((current[0] >= L'A' && current[0] <= L'Z') || (current[0] >= L'a' && current[0] <= L'z'))) {
        std::wstring path;
        path.push_back(current[0]);
        path.push_back(L':');
        path.append(config::kLauncherPathSpoofSuffix);
        return path;
    }
    if (g_state != nullptr && !g_state->profile.wpf_launcher_path.empty()) {
        return Utf8ToWide(g_state->profile.wpf_launcher_path);
    }
    return {};
}

bool IsMarkedHandle(HANDLE handle) {
    if (handle == ::GetCurrentProcess()) {
        return true;
    }
    std::scoped_lock lock(g_mark_mutex);
    return g_marked_handles.contains(handle);
}

bool ReplaceUnicodeInPlace(UNICODE_STRING& str, std::uint8_t* buffer_base, std::size_t buffer_size,
                           std::wstring_view replacement, const char*& result) {
    if (str.Buffer == nullptr || str.Length == 0) {
        result = "target-absent";
        return false;
    }
    const auto* base = reinterpret_cast<const std::uint8_t*>(str.Buffer);
    if (base < buffer_base || base + str.Length > buffer_base + buffer_size) {
        result = "invalid-buffer";
        return false;
    }
    const std::size_t needed = (replacement.size() + 1) * sizeof(wchar_t);
    if (str.MaximumLength < needed) {
        result = "capacity-insufficient";
        return false;
    }
    std::memcpy(str.Buffer, replacement.data(), replacement.size() * sizeof(wchar_t));
    str.Buffer[replacement.size()] = L'\0';
    str.Length = static_cast<USHORT>(replacement.size() * sizeof(wchar_t));
    result = "replaced";
    return true;
}

NTSTATUS NTAPI NtQuerySystemInformationDetour(SYSTEM_INFORMATION_CLASS info_class, PVOID buffer, ULONG length,
                                              PULONG return_length) {
    const NTSTATUS st = g_orig_nt_query_system(info_class, buffer, length, return_length);
    const ULONG cls = static_cast<ULONG>(info_class);
    if (st < 0 || buffer == nullptr || g_state == nullptr || !g_state->profile.loaded) {
        return st;
    }
    if (cls != kSystemProcessInformationClass && cls != kSystemExtendedProcessInformationClass &&
        cls != kSystemFullProcessInformationClass) {
        return st;
    }
    const std::uint64_t target_pid = g_state->profile.mass_winui_process_id;
    if (target_pid == 0)
        return st;

    const std::size_t total =
        return_length != nullptr && *return_length != 0 && *return_length <= length ? *return_length : length;
    auto* bytes = static_cast<std::uint8_t*>(buffer);
    std::size_t offset = 0;
    bool found = false;
    for (std::size_t guard = 0; guard < 65536 && offset + sizeof(SystemProcessEntryHeader) <= total; ++guard) {
        auto* entry = reinterpret_cast<SystemProcessEntryHeader*>(bytes + offset);
        if (entry->UniqueProcessId == target_pid) {
            found = true;
            const char* result = "target-absent";
            if (cls == kSystemProcessInformationClass || cls == kSystemExtendedProcessInformationClass ||
                cls == kSystemFullProcessInformationClass) {
                (void)ReplaceUnicodeInPlace(entry->ImageName, bytes, total, L"WPFLauncher.exe", result);
            }
            g_state->logger.WriteLine(
                "INFO",
                std::format("Process NtQuerySystemInformation replacement class={} layout=name pid={} result={}", cls,
                            target_pid, result));
            break;
        }
        if (entry->NextEntryOffset == 0)
            break;
        if (entry->NextEntryOffset >= total - offset)
            break;
        offset += entry->NextEntryOffset;
    }
    if (!found) {
        g_state->logger.WriteLine(
            "DEBUG", std::format("Process NtQuerySystemInformation target absent class={} pid={}", cls, target_pid));
    }
    return st;
}

HANDLE WINAPI OpenProcessDetour(DWORD access, BOOL inherit, DWORD pid) {
    HANDLE handle = g_orig_open_process(access, inherit, pid);
    if (handle != nullptr && g_state != nullptr && g_state->profile.loaded &&
        static_cast<std::uint64_t>(pid) == g_state->profile.mass_winui_process_id) {
        std::scoped_lock lock(g_mark_mutex);
        if (g_marked_handles.size() >= 128) {
            g_state->logger.WriteLine("WARN", std::format("Process OpenProcess mark table full pid={} handle={} "
                                                          "capacity={}",
                                                          pid, handle, 128));
        } else {
            g_marked_handles.insert(handle);
        }
        g_state->logger.WriteLine("INFO", std::format("Process OpenProcess marked pid={} handle={}", pid, handle));
    }
    return handle;
}

BOOL WINAPI QueryFullProcessImageNameWDetour(HANDLE process, DWORD flags, LPWSTR exe_name, PDWORD size) {
    if (process == nullptr || exe_name == nullptr || size == nullptr) {
        return g_orig_query_process_name(process, flags, exe_name, size);
    }
    if (g_state != nullptr && g_state->profile.loaded && IsMarkedHandle(process)) {
        const std::wstring spoof = BuildVirtualLauncherPath();
        if (!spoof.empty()) {
            const DWORD capacity = *size;
            const DWORD needed = static_cast<DWORD>(spoof.size() + 1);
            if (capacity < needed) {
                *size = needed;
                ::SetLastError(ERROR_INSUFFICIENT_BUFFER);
                return FALSE;
            }
            std::memcpy(exe_name, spoof.c_str(), needed * sizeof(wchar_t));
            *size = static_cast<DWORD>(spoof.size());
            ::SetLastError(ERROR_SUCCESS);
            g_state->logger.WriteLine(
                "INFO",
                std::format("Process QueryFullProcessImageNameW spoof handle={} flags={} result=1 output_length={}",
                            process, flags, *size));
            return TRUE;
        }
    }
    return g_orig_query_process_name(process, flags, exe_name, size);
}

HANDLE WINAPI CreateFileWDetour(LPCWSTR file_name, DWORD access, DWORD share, LPSECURITY_ATTRIBUTES sa,
                                DWORD disposition, DWORD flags, HANDLE template_file) {
    if (file_name != nullptr && g_state != nullptr && g_state->profile.loaded) {
        const std::wstring normalized = NormalizePathForCompare(file_name);
        const std::wstring virtual_path = NormalizePathForCompare(BuildVirtualLauncherPath());
        if (!virtual_path.empty() && normalized == virtual_path) {
            const std::wstring redirect = GetRealMainPath();
            if (!redirect.empty()) {
                HANDLE h = g_orig_create_file(redirect.c_str(), access, share, sa, disposition, flags, template_file);
                g_state->logger.WriteLine(
                    "INFO", std::format("Process CreateFileW redirect result={} error={}", h, ::GetLastError()));
                if (h != INVALID_HANDLE_VALUE)
                    return h;
            }
            if (!g_state->profile.wpf_launcher_path.empty()) {
                const std::wstring profile_launcher = Utf8ToWide(g_state->profile.wpf_launcher_path);
                if (!profile_launcher.empty() && NormalizePathForCompare(profile_launcher) != normalized) {
                    HANDLE h = g_orig_create_file(profile_launcher.c_str(), access, share, sa, disposition, flags,
                                                  template_file);
                    g_state->logger.WriteLine(
                        "INFO", std::format("Process CreateFileW redirect result={} error={}", h, ::GetLastError()));
                    if (h != INVALID_HANDLE_VALUE)
                        return h;
                }
            }
        }
    }
    return g_orig_create_file(file_name, access, share, sa, disposition, flags, template_file);
}

DWORD WriteSpoofedModuleNameW(LPWSTR buffer, DWORD size, const std::wstring& spoof) {
    if (buffer == nullptr || size == 0) {
        ::SetLastError(ERROR_INSUFFICIENT_BUFFER);
        return 0;
    }
    const std::size_t copy_len = std::min<std::size_t>(spoof.size(), static_cast<std::size_t>(size - 1));
    std::memcpy(buffer, spoof.data(), copy_len * sizeof(wchar_t));
    buffer[copy_len] = L'\0';
    if (copy_len < spoof.size()) {
        ::SetLastError(ERROR_INSUFFICIENT_BUFFER);
        return size;
    }
    ::SetLastError(ERROR_SUCCESS);
    return static_cast<DWORD>(spoof.size());
}

DWORD WINAPI GetModuleFileNameWDetour(HMODULE module, LPWSTR file_name, DWORD size) {
    const HMODULE main_module = ::GetModuleHandleW(nullptr);
    if ((module == nullptr || module == main_module) && g_state != nullptr && g_state->profile.loaded) {
        const std::wstring spoof = BuildVirtualLauncherPath();
        if (!spoof.empty()) {
            return WriteSpoofedModuleNameW(file_name, size, spoof);
        }
    }
    return g_orig_get_module_name_w(module, file_name, size);
}

DWORD WINAPI GetModuleFileNameADetour(HMODULE module, LPSTR file_name, DWORD size) {
    const HMODULE main_module = ::GetModuleHandleW(nullptr);
    if ((module == nullptr || module == main_module) && g_state != nullptr && g_state->profile.loaded) {
        const std::wstring spoof = BuildVirtualLauncherPath();
        if (!spoof.empty()) {
            const std::string ansi = WideToUtf8(spoof);
            if (file_name == nullptr || size == 0) {
                ::SetLastError(ERROR_INSUFFICIENT_BUFFER);
                return 0;
            }
            const std::size_t copy_len = std::min<std::size_t>(ansi.size(), static_cast<std::size_t>(size - 1));
            std::memcpy(file_name, ansi.data(), copy_len);
            file_name[copy_len] = '\0';
            if (copy_len < ansi.size()) {
                ::SetLastError(ERROR_INSUFFICIENT_BUFFER);
                return size;
            }
            ::SetLastError(ERROR_SUCCESS);
            return static_cast<DWORD>(ansi.size());
        }
    }
    return g_orig_get_module_name_a(module, file_name, size);
}

BOOL WINAPI CloseHandleDetour(HANDLE handle) {
    bool was_marked = false;
    {
        std::scoped_lock lock(g_mark_mutex);
        was_marked = g_marked_handles.erase(handle) != 0;
    }
    const BOOL ok = g_orig_close_handle(handle);
    if (was_marked && g_state != nullptr) {
        if (ok) {
            g_state->logger.WriteLine("INFO", std::format("Process CloseHandle removed mark handle={}", handle));
        } else {
            bool restored = false;
            {
                std::scoped_lock lock(g_mark_mutex);
                if (g_marked_handles.size() < 128) {
                    g_marked_handles.insert(handle);
                    restored = true;
                }
            }
            if (!restored) {
                g_state->logger.WriteLine("WARN", std::format("Process CloseHandle failed to restore mark handle={} "
                                                              "error={}",
                                                              handle, ::GetLastError()));
            }
        }
    }
    return ok;
}

bool HookApi(RuntimeState& state, const wchar_t* module_name, const char* name, void* detour, void** original) {
    if (!state.hooks.CreateAndEnableHookApi(module_name, name, detour, original)) {
        state.logger.WriteLine("ERROR", std::format("Process hook failed api={} stage=minhook-install", name));
        return false;
    }
    return true;
}

}

bool InstallProcessBypassHooks(RuntimeState& state) {
    g_state = &state;
    g_real_main_path = GetModuleFilePath(nullptr);
    bool ok = true;
    ok &= HookApi(state, L"ntdll.dll", "NtQuerySystemInformation",
                  reinterpret_cast<void*>(&NtQuerySystemInformationDetour),
                  reinterpret_cast<void**>(&g_orig_nt_query_system));
    ok &= HookApi(state, L"kernel32.dll", "OpenProcess", reinterpret_cast<void*>(&OpenProcessDetour),
                  reinterpret_cast<void**>(&g_orig_open_process));
    ok &= HookApi(state, L"kernel32.dll", "QueryFullProcessImageNameW",
                  reinterpret_cast<void*>(&QueryFullProcessImageNameWDetour),
                  reinterpret_cast<void**>(&g_orig_query_process_name));
    ok &= HookApi(state, L"kernel32.dll", "CreateFileW", reinterpret_cast<void*>(&CreateFileWDetour),
                  reinterpret_cast<void**>(&g_orig_create_file));
    ok &= HookApi(state, L"kernel32.dll", "GetModuleFileNameA", reinterpret_cast<void*>(&GetModuleFileNameADetour),
                  reinterpret_cast<void**>(&g_orig_get_module_name_a));
    ok &= HookApi(state, L"kernel32.dll", "GetModuleFileNameW", reinterpret_cast<void*>(&GetModuleFileNameWDetour),
                  reinterpret_cast<void**>(&g_orig_get_module_name_w));
    ok &= HookApi(state, L"kernel32.dll", "CloseHandle", reinterpret_cast<void*>(&CloseHandleDetour),
                  reinterpret_cast<void**>(&g_orig_close_handle));
    if (ok) {
        state.logger.WriteLine("INFO", "Process hooks ready NtQuerySystemInformation mode=read-only");
    }
    return ok;
}

}
