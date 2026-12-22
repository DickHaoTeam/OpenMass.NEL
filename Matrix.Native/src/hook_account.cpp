#include "matrix_native/spoof_hooks.hpp"

#include "matrix_native/platform_util.hpp"

#include <algorithm>
#include <cstring>
#include <format>
#include <mutex>
#include <string>
#include <unordered_map>
#include <vector>

namespace matrix_native {

namespace {

RuntimeState* g_state = nullptr;

using FindFirstFileExWFn = HANDLE(WINAPI*)(LPCWSTR, FINDEX_INFO_LEVELS, LPVOID, FINDEX_SEARCH_OPS, LPVOID, DWORD);
using FindNextFileWFn = BOOL(WINAPI*)(HANDLE, LPWIN32_FIND_DATAW);
using FindCloseFn = BOOL(WINAPI*)(HANDLE);
using GetFileAttributesWFn = DWORD(WINAPI*)(LPCWSTR);
using GetFileAttributesExWFn = BOOL(WINAPI*)(LPCWSTR, GET_FILEEX_INFO_LEVELS, LPVOID);

FindFirstFileExWFn g_orig_find_first = nullptr;
FindNextFileWFn g_orig_find_next = nullptr;
FindCloseFn g_orig_find_close = nullptr;
GetFileAttributesWFn g_orig_get_attrs = nullptr;
GetFileAttributesExWFn g_orig_get_attrs_ex = nullptr;

struct VirtualSearch {
    std::vector<WIN32_FIND_DATAW> entries;
    std::size_t next = 0;
};
std::mutex g_search_mutex;
std::unordered_map<HANDLE, VirtualSearch> g_searches;

enum class AccountPathKind { NotAccount, MinecraftRoot, MinecraftRootWildcard, Child };

struct AccountPathInfo {
    AccountPathKind kind = AccountPathKind::NotAccount;
    std::wstring child;
};

AccountPathInfo ClassifyAccountPath(std::wstring_view raw_path) {
    AccountPathInfo info;
    std::wstring path = ToLowerAscii(NormalizePathNoLower(raw_path));
    if (path.empty())
        return info;

    static constexpr std::wstring_view kMarker = L".minecraft";
    std::size_t search = 0;
    while (true) {
        const std::size_t pos = path.find(kMarker, search);
        if (pos == std::wstring::npos)
            return info;
        const bool start_ok = pos == 0 || path[pos - 1] == L'\\';
        const std::size_t after = pos + kMarker.size();
        if (start_ok && (after == path.size() || path[after] == L'\\')) {
            if (after == path.size()) {
                info.kind = AccountPathKind::MinecraftRoot;
                return info;
            }
            const std::wstring rest = path.substr(after + 1);
            if (rest.empty()) {
                info.kind = AccountPathKind::MinecraftRoot;
                return info;
            }
            if (rest == L"*" || rest == L"*.*") {
                info.kind = AccountPathKind::MinecraftRootWildcard;
                return info;
            }
            const std::size_t slash = rest.find(L'\\');
            const std::wstring first = slash == std::wstring::npos ? rest : rest.substr(0, slash);
            if (first.find(L'*') != std::wstring::npos || first.find(L'?') != std::wstring::npos) {
                return info;
            }
            info.kind = AccountPathKind::Child;
            info.child = first;
            return info;
        }
        search = pos + 1;
    }
}

bool IsListedAccount(const std::wstring& child) {
    if (g_state == nullptr)
        return false;
    const std::wstring child_lower = ToLowerAscii(child);
    for (const std::string& name : g_state->profile.user_list_info) {
        if (EqualsIgnoreCaseAscii(Utf8ToWide(name), child_lower)) {
            return true;
        }
    }
    return false;
}

std::wstring VirtualAccountName(std::size_t index) {
    if (g_state == nullptr || index >= g_state->profile.user_list_info.size())
        return {};
    return Utf8ToWide(g_state->profile.user_list_info[index]);
}

HANDLE WINAPI FindFirstFileExWDetour(LPCWSTR file_name, FINDEX_INFO_LEVELS info_level, LPVOID find_data,
                                     FINDEX_SEARCH_OPS search_op, LPVOID filter, DWORD flags) {
    if (file_name == nullptr || find_data == nullptr || g_state == nullptr || !g_state->profile.loaded ||
        g_state->profile.user_list_info.empty()) {
        return g_orig_find_first(file_name, info_level, find_data, search_op, filter, flags);
    }
    const AccountPathInfo info = ClassifyAccountPath(file_name);
    if (info.kind != AccountPathKind::MinecraftRootWildcard) {
        return g_orig_find_first(file_name, info_level, find_data, search_op, filter, flags);
    }
    if (info_level != FindExInfoBasic && info_level != FindExInfoStandard) {
        return g_orig_find_first(file_name, info_level, find_data, search_op, filter, flags);
    }

    WIN32_FIND_DATAW real_data{};
    HANDLE real_handle = g_orig_find_first(file_name, info_level, &real_data, search_op, filter, flags);
    if (real_handle == INVALID_HANDLE_VALUE) {
        return INVALID_HANDLE_VALUE;
    }

    VirtualSearch search;
    search.entries.reserve(g_state->profile.user_list_info.size());
    for (std::size_t i = 0; i < g_state->profile.user_list_info.size(); ++i) {
        const std::wstring name = VirtualAccountName(i);
        if (name.empty())
            continue;
        WIN32_FIND_DATAW entry{};
        entry.dwFileAttributes = FILE_ATTRIBUTE_DIRECTORY;
        entry.ftCreationTime = real_data.ftCreationTime;
        entry.ftLastAccessTime = real_data.ftLastAccessTime;
        entry.ftLastWriteTime = real_data.ftLastWriteTime;
        const std::size_t copy_len = std::min(name.size(), static_cast<std::size_t>(MAX_PATH - 1));
        std::memcpy(entry.cFileName, name.data(), copy_len * sizeof(wchar_t));
        entry.cFileName[copy_len] = L'\0';
        search.entries.push_back(entry);
    }

    if (search.entries.empty()) {
        g_orig_find_close(real_handle);
        ::SetLastError(ERROR_FILE_NOT_FOUND);
        return INVALID_HANDLE_VALUE;
    }
    *static_cast<WIN32_FIND_DATAW*>(find_data) = search.entries[0];
    search.next = 1;
    {
        std::scoped_lock lock(g_search_mutex);
        if (g_searches.size() > 1024)
            g_searches.clear();
        g_searches.emplace(real_handle, std::move(search));
    }
    if (g_state != nullptr) {
        g_state->logger.WriteLine("INFO", std::format("Account enumerate filtered directory={} virtual={}",
                                                      WideToUtf8(file_name), g_state->profile.user_list_info.size()));
    }
    ::SetLastError(ERROR_SUCCESS);
    return real_handle;
}

BOOL WINAPI FindNextFileWDetour(HANDLE find, LPWIN32_FIND_DATAW data) {
    if (g_orig_find_next == nullptr)
        return FALSE;
    {
        std::scoped_lock lock(g_search_mutex);
        const auto it = g_searches.find(find);
        if (it != g_searches.end()) {
            if (data == nullptr) {
                ::SetLastError(ERROR_INVALID_PARAMETER);
                return FALSE;
            }
            if (it->second.next < it->second.entries.size()) {
                *data = it->second.entries[it->second.next++];
                ::SetLastError(ERROR_SUCCESS);
                return TRUE;
            }
            ::SetLastError(ERROR_NO_MORE_FILES);
            return FALSE;
        }
    }
    return g_orig_find_next(find, data);
}

BOOL WINAPI FindCloseDetour(HANDLE find) {
    {
        std::scoped_lock lock(g_search_mutex);
        g_searches.erase(find);
    }
    return g_orig_find_close != nullptr ? g_orig_find_close(find) : FALSE;
}

DWORD WINAPI GetFileAttributesWDetour(LPCWSTR file_name) {
    if (file_name != nullptr && g_state != nullptr && g_state->profile.loaded &&
        !g_state->profile.user_list_info.empty()) {
        const AccountPathInfo info = ClassifyAccountPath(file_name);
        if (info.kind == AccountPathKind::Child) {
            if (IsListedAccount(info.child)) {
                g_state->logger.WriteLine(
                    "INFO", std::format("Account GetFileAttributesW virtual directory={}", WideToUtf8(file_name)));
                ::SetLastError(ERROR_SUCCESS);
                return FILE_ATTRIBUTE_DIRECTORY;
            }
            ::SetLastError(ERROR_FILE_NOT_FOUND);
            return INVALID_FILE_ATTRIBUTES;
        }
    }
    return g_orig_get_attrs(file_name);
}

BOOL WINAPI GetFileAttributesExWDetour(LPCWSTR file_name, GET_FILEEX_INFO_LEVELS level, LPVOID info) {
    if (file_name != nullptr && info != nullptr && g_state != nullptr && g_state->profile.loaded &&
        !g_state->profile.user_list_info.empty()) {
        const AccountPathInfo path_info = ClassifyAccountPath(file_name);
        if (path_info.kind == AccountPathKind::Child) {
            if (level != GetFileExInfoStandard) {
                return g_orig_get_attrs_ex(file_name, level, info);
            }
            if (IsListedAccount(path_info.child)) {
                auto* data = static_cast<WIN32_FILE_ATTRIBUTE_DATA*>(info);
                *data = {};
                data->dwFileAttributes = FILE_ATTRIBUTE_DIRECTORY;
                const FILETIME now = [] {
                    FILETIME ft{};
                    ::GetSystemTimeAsFileTime(&ft);
                    return ft;
                }();
                data->ftCreationTime = now;
                data->ftLastAccessTime = now;
                data->ftLastWriteTime = now;
                g_state->logger.WriteLine(
                    "INFO", std::format("Account GetFileAttributesExW virtual directory={}", WideToUtf8(file_name)));
                ::SetLastError(ERROR_SUCCESS);
                return TRUE;
            }
            ::SetLastError(ERROR_FILE_NOT_FOUND);
            return FALSE;
        }
    }
    return g_orig_get_attrs_ex(file_name, level, info);
}

bool HookApi(RuntimeState& state, const char* name, void* detour, void** original) {
    if (!state.hooks.CreateAndEnableHookApi(L"kernelbase.dll", name, detour, original)) {
        state.logger.WriteLine("ERROR", std::format("Account hook failed export={}", name));
        return false;
    }
    return true;
}

}

bool InstallAccountHooks(RuntimeState& state) {
    g_state = &state;
    HMODULE kb = ::LoadLibraryW(L"kernelbase.dll");
    if (kb == nullptr) {
        state.logger.WriteLine("ERROR",
                               std::format("Account hook failed stage=load-kernelbase error={}", ::GetLastError()));
        return false;
    }
    (void)state.hooks.PinModule(kb);
    bool ok = true;
    ok &= HookApi(state, "FindFirstFileExW", reinterpret_cast<void*>(&FindFirstFileExWDetour),
                  reinterpret_cast<void**>(&g_orig_find_first));
    ok &= HookApi(state, "FindNextFileW", reinterpret_cast<void*>(&FindNextFileWDetour),
                  reinterpret_cast<void**>(&g_orig_find_next));
    ok &= HookApi(state, "FindClose", reinterpret_cast<void*>(&FindCloseDetour),
                  reinterpret_cast<void**>(&g_orig_find_close));
    ok &= HookApi(state, "GetFileAttributesW", reinterpret_cast<void*>(&GetFileAttributesWDetour),
                  reinterpret_cast<void**>(&g_orig_get_attrs));
    ok &= HookApi(state, "GetFileAttributesExW", reinterpret_cast<void*>(&GetFileAttributesExWDetour),
                  reinterpret_cast<void**>(&g_orig_get_attrs_ex));
    if (ok) {
        state.logger.WriteLine("INFO", "Account hooks ready");
    }
    return ok;
}

}
