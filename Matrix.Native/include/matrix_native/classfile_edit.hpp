#pragma once

#include <cstdint>
#include <span>
#include <string>
#include <string_view>
#include <vector>

namespace matrix_native::classfile {

[[nodiscard]] bool InjectMethodPrologue(std::span<const std::uint8_t> class_bytes, std::string_view expected_this_class,
                                        std::string_view method_name, std::string_view method_descriptor,
                                        std::string_view bridge_class_internal, std::string_view bridge_method_name,
                                        std::string_view bridge_method_descriptor, std::vector<std::uint8_t>& out_bytes,
                                        std::string& out_error, std::uint16_t* out_methodref_index = nullptr);

[[nodiscard]] bool PatchConnectionChannelActive(std::span<const std::uint8_t> class_bytes,
                                                std::vector<std::uint8_t>& out_bytes, std::string& out_error);

[[nodiscard]] bool BuildHookBridgeClass(std::vector<std::uint8_t>& out_bytes, std::string& out_error);

[[nodiscard]] bool BuildRelayHandlerClass(std::string_view class_name, std::vector<std::uint8_t>& out_bytes,
                                          std::string& out_error);

[[nodiscard]] bool BuildBSideHandlerClass(std::string_view class_name, std::vector<std::uint8_t>& out_bytes,
                                          std::string& out_error);

[[nodiscard]] bool BuildChannelInitializerClass(std::string_view class_name, std::vector<std::uint8_t>& out_bytes,
                                                std::string& out_error);

class ClassBuilder {
  public:
    ClassBuilder(std::string_view this_class, std::string_view super_class);

    std::uint16_t AddUtf8(std::string_view text);
    std::uint16_t AddClass(std::string_view internal_name);
    std::uint16_t AddNameAndType(std::string_view name, std::string_view descriptor);
    std::uint16_t AddMethodref(std::string_view owner, std::string_view name, std::string_view descriptor);
    std::uint16_t AddFieldref(std::string_view owner, std::string_view name, std::string_view descriptor);

    void AddDefaultConstructor();
    void AddNativeMethod(std::string_view name, std::string_view descriptor, bool is_static, bool is_public = true);

    [[nodiscard]] bool Finish(std::vector<std::uint8_t>& out_bytes, std::string& out_error) const;

  private:
    struct Entry {
        std::uint8_t tag = 0;
        std::string utf8;
        std::uint16_t a = 0;
        std::uint16_t b = 0;
    };
    std::vector<Entry> entries_;
    std::uint16_t this_class_index_ = 0;
    std::uint16_t super_class_index_ = 0;
    std::vector<std::uint8_t> method_blobs_;
    std::uint16_t method_count_ = 0;
};

}
