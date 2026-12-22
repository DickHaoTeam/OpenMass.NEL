#pragma once

#include <cstddef>
#include <filesystem>
#include <string_view>

namespace matrix_native {

class Logger {
  public:
    Logger() = default;
    ~Logger();

    Logger(const Logger&) = delete;
    Logger& operator=(const Logger&) = delete;
    Logger(Logger&& other) noexcept;
    Logger& operator=(Logger&& other) noexcept;

    [[nodiscard]] bool OpenForCurrentProcess(std::wstring_view base_dir);

    void WriteLine(std::string_view message);
    void WriteLine(std::string_view level, std::string_view message);
    void Close() noexcept;

    [[nodiscard]] bool IsOpen() const noexcept {
        return file_handle_ != nullptr;
    }

    [[nodiscard]] static std::size_t RotateLogsKeepNewest(const std::filesystem::path& log_dir,
                                                          std::wstring_view prefix, std::size_t keep_count);

  private:
    void* file_handle_ = nullptr;
};

}
