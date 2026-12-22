#include "matrix_native/logger.hpp"

#include "matrix_native/config.hpp"

#include <windows.h>

#include <algorithm>
#include <filesystem>
#include <format>
#include <limits>
#include <string>
#include <utility>
#include <vector>

namespace matrix_native {

Logger::~Logger() {
    Close();
}

Logger::Logger(Logger&& other) noexcept : file_handle_(std::exchange(other.file_handle_, nullptr)) {
}

Logger& Logger::operator=(Logger&& other) noexcept {
    if (this != &other) {
        Close();
        file_handle_ = std::exchange(other.file_handle_, nullptr);
    }
    return *this;
}

bool Logger::OpenForCurrentProcess(std::wstring_view base_dir) {
    Close();
    if (base_dir.empty()) {
        return false;
    }

    std::error_code ec;
    const std::filesystem::path log_dir = std::filesystem::path(base_dir) / L"data" / L"logs" / L"native";
    std::filesystem::create_directories(log_dir, ec);
    if (ec) {
        return false;
    }

    const std::wstring filename = std::format(L"{}-{}.log", config::kLogPrefix, ::GetCurrentProcessId());
    const std::filesystem::path log_path = log_dir / filename;

    HANDLE h = ::CreateFileW(log_path.c_str(), FILE_APPEND_DATA, FILE_SHARE_READ | FILE_SHARE_WRITE, nullptr,
                             OPEN_ALWAYS, FILE_ATTRIBUTE_NORMAL, nullptr);
    if (h == INVALID_HANDLE_VALUE) {
        return false;
    }
    file_handle_ = h;
    (void)RotateLogsKeepNewest(log_dir, config::kLogPrefix, config::kLogRetentionCount);
    return true;
}

void Logger::WriteLine(std::string_view message) {
    if (file_handle_ == nullptr) {
        return;
    }

    const std::string line = std::format("[{}] pid={} tid={} {}\n", ::GetTickCount64(), ::GetCurrentProcessId(),
                                         ::GetCurrentThreadId(), message);
    if (line.size() > std::numeric_limits<DWORD>::max()) {
        return;
    }

    DWORD written = 0;
    ::WriteFile(static_cast<HANDLE>(file_handle_), line.data(), static_cast<DWORD>(line.size()), &written, nullptr);
}

void Logger::WriteLine(std::string_view level, std::string_view message) {
    WriteLine(std::format("[{}] {}", level, message));
}

void Logger::Close() noexcept {
    if (file_handle_ != nullptr) {
        ::CloseHandle(static_cast<HANDLE>(file_handle_));
        file_handle_ = nullptr;
    }
}

std::size_t Logger::RotateLogsKeepNewest(const std::filesystem::path& log_dir, std::wstring_view prefix,
                                         std::size_t keep_count) {
    std::error_code ec;
    if (!std::filesystem::exists(log_dir, ec) || ec || !std::filesystem::is_directory(log_dir, ec) || ec) {
        return 0;
    }

    const std::wstring head = std::wstring(prefix) + L"-";
    struct Entry {
        std::filesystem::path path;
        std::filesystem::file_time_type mtime;
    };
    std::vector<Entry> matches;
    std::filesystem::directory_iterator it(log_dir, std::filesystem::directory_options::skip_permission_denied, ec);
    for (const std::filesystem::directory_iterator end; !ec && it != end; it.increment(ec)) {
        std::error_code entry_ec;
        if (!it->is_regular_file(entry_ec) || entry_ec) {
            continue;
        }
        const std::wstring name = it->path().filename().wstring();
        if (name.size() > head.size() + 4 && name.starts_with(head) && name.ends_with(L".log")) {
            const auto mtime = it->last_write_time(entry_ec);
            if (!entry_ec) {
                matches.push_back({it->path(), mtime});
            }
        }
    }

    if (matches.size() <= keep_count) {
        return 0;
    }
    std::ranges::sort(matches, std::ranges::greater{}, &Entry::mtime);

    std::size_t deleted = 0;
    for (std::size_t i = keep_count; i < matches.size(); ++i) {
        std::error_code rm_ec;
        if (std::filesystem::remove(matches[i].path, rm_ec) && !rm_ec) {
            ++deleted;
        }
    }
    return deleted;
}

}
