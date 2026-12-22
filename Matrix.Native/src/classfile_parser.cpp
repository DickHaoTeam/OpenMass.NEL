#include "matrix_native/classfile_parser.hpp"

namespace matrix_native::classfile {

namespace {

class Reader {
  public:
    explicit Reader(std::span<const std::uint8_t> data) noexcept : data_(data) {
    }

    [[nodiscard]] std::size_t Offset() const noexcept {
        return pos_;
    }
    [[nodiscard]] std::size_t Remaining() const noexcept {
        return data_.size() - pos_;
    }

    [[nodiscard]] bool ReadU1(std::uint8_t& out) noexcept {
        if (Remaining() < 1)
            return false;
        out = data_[pos_++];
        return true;
    }

    [[nodiscard]] bool ReadU2(std::uint16_t& out) noexcept {
        if (Remaining() < 2)
            return false;
        out = static_cast<std::uint16_t>((static_cast<std::uint32_t>(data_[pos_]) << 8u) |
                                         static_cast<std::uint32_t>(data_[pos_ + 1]));
        pos_ += 2;
        return true;
    }

    [[nodiscard]] bool ReadU4(std::uint32_t& out) noexcept {
        if (Remaining() < 4)
            return false;
        out = (static_cast<std::uint32_t>(data_[pos_]) << 24u) | (static_cast<std::uint32_t>(data_[pos_ + 1]) << 16u) |
              (static_cast<std::uint32_t>(data_[pos_ + 2]) << 8u) | static_cast<std::uint32_t>(data_[pos_ + 3]);
        pos_ += 4;
        return true;
    }

    [[nodiscard]] bool ReadBytes(std::size_t count, std::span<const std::uint8_t>& out) noexcept {
        if (count > Remaining())
            return false;
        out = data_.subspan(pos_, count);
        pos_ += count;
        return true;
    }

    [[nodiscard]] bool Skip(std::size_t count) noexcept {
        if (count > Remaining())
            return false;
        pos_ += count;
        return true;
    }

  private:
    std::span<const std::uint8_t> data_;
    std::size_t pos_ = 0;
};

std::string_view LookupUtf8(const std::vector<ConstantPoolEntry>& cp, std::uint16_t idx) noexcept {
    if (idx == 0 || idx >= cp.size() || cp[idx].tag != 1) {
        return {};
    }
    return cp[idx].utf8;
}

std::string_view LookupClassName(const std::vector<ConstantPoolEntry>& cp, std::uint16_t idx) noexcept {
    if (idx == 0 || idx >= cp.size() || cp[idx].tag != 7) {
        return {};
    }
    return LookupUtf8(cp, cp[idx].index1);
}

bool SkipAttributes(Reader& r, std::uint16_t count, std::string& err) {
    for (std::uint16_t i = 0; i < count; ++i) {
        std::uint16_t name_idx = 0;
        std::uint32_t attr_len = 0;
        if (!r.ReadU2(name_idx) || !r.ReadU4(attr_len) || !r.Skip(attr_len)) {
            err = "class_edit: too short";
            return false;
        }
    }
    return true;
}

}

bool ParseClassFile(std::span<const std::uint8_t> bytes, ParsedClassFile& out, std::string& out_error) {
    out = {};
    if (bytes.size() < 10) {
        out_error = "class_edit: too short";
        return false;
    }

    Reader r(bytes);
    std::uint32_t magic = 0;
    if (!r.ReadU4(magic) || magic != 0xCAFEBABEu) {
        out_error = "class_edit: bad magic";
        return false;
    }

    std::uint16_t cp_count = 0;
    if (!r.ReadU2(out.minor_version) || !r.ReadU2(out.major_version) || !r.ReadU2(cp_count) || cp_count == 0) {
        out_error = "class_edit: too short";
        return false;
    }

    out.constant_pool.resize(cp_count);
    for (std::uint16_t i = 1; i < cp_count; ++i) {
        std::uint8_t tag = 0;
        if (!r.ReadU1(tag)) {
            out_error = "class_edit: too short";
            return false;
        }
        ConstantPoolEntry& e = out.constant_pool[i];
        e.tag = tag;
        switch (tag) {
        case 1: {
            std::uint16_t len = 0;
            std::span<const std::uint8_t> utf8_bytes;
            if (!r.ReadU2(len) || !r.ReadBytes(len, utf8_bytes)) {
                out_error = "class_edit: too short";
                return false;
            }
            e.utf8.assign(reinterpret_cast<const char*>(utf8_bytes.data()), utf8_bytes.size());
            break;
        }
        case 3:
        case 4:
            if (!r.Skip(4)) {
                out_error = "class_edit: too short";
                return false;
            }
            break;
        case 5:
        case 6:
            if (!r.Skip(8)) {
                out_error = "class_edit: too short";
                return false;
            }
            if (i + 1 >= cp_count) {
                out_error = "classfile: constant pool overflow";
                return false;
            }
            ++i;
            break;
        case 7:
        case 8:
        case 16:
        case 19:
        case 20:
            if (!r.ReadU2(e.index1)) {
                out_error = "class_edit: too short";
                return false;
            }
            break;
        case 9:
        case 10:
        case 11:
        case 12:
        case 17:
        case 18:
            if (!r.ReadU2(e.index1) || !r.ReadU2(e.index2)) {
                out_error = "class_edit: too short";
                return false;
            }
            break;
        case 15:
            if (!r.Skip(3)) {
                out_error = "class_edit: too short";
                return false;
            }
            break;
        default:
            out_error = "class_edit: unknown constant pool tag " + std::to_string(tag);
            return false;
        }
    }

    std::uint16_t this_idx = 0;
    std::uint16_t super_idx = 0;
    std::uint16_t iface_count = 0;
    if (!r.ReadU2(out.access_flags) || !r.ReadU2(this_idx) || !r.ReadU2(super_idx) || !r.ReadU2(iface_count)) {
        out_error = "class_edit: too short";
        return false;
    }
    out.this_class = std::string(LookupClassName(out.constant_pool, this_idx));
    out.super_class = std::string(LookupClassName(out.constant_pool, super_idx));

    if (!r.Skip(static_cast<std::size_t>(iface_count) * 2)) {
        out_error = "class_edit: too short";
        return false;
    }

    std::uint16_t field_count = 0;
    if (!r.ReadU2(field_count)) {
        out_error = "class_edit: too short";
        return false;
    }
    for (std::uint16_t i = 0; i < field_count; ++i) {
        std::uint16_t acc = 0, name = 0, desc = 0, attr_count = 0;
        if (!r.ReadU2(acc) || !r.ReadU2(name) || !r.ReadU2(desc) || !r.ReadU2(attr_count) ||
            !SkipAttributes(r, attr_count, out_error)) {
            if (out_error.empty())
                out_error = "class_edit: too short";
            return false;
        }
    }

    std::uint16_t method_count = 0;
    if (!r.ReadU2(method_count)) {
        out_error = "class_edit: too short";
        return false;
    }
    for (std::uint16_t i = 0; i < method_count; ++i) {
        std::uint16_t acc = 0, name_idx = 0, desc_idx = 0, attr_count = 0;
        if (!r.ReadU2(acc) || !r.ReadU2(name_idx) || !r.ReadU2(desc_idx) || !r.ReadU2(attr_count)) {
            out_error = "class_edit: too short";
            return false;
        }
        MethodCodeLocation loc;
        loc.name = std::string(LookupUtf8(out.constant_pool, name_idx));
        loc.descriptor = std::string(LookupUtf8(out.constant_pool, desc_idx));
        bool has_code = false;
        for (std::uint16_t a = 0; a < attr_count; ++a) {
            const std::size_t attr_off = r.Offset();
            std::uint16_t aname = 0;
            std::uint32_t alen = 0;
            if (!r.ReadU2(aname) || !r.ReadU4(alen)) {
                out_error = "class_edit: too short";
                return false;
            }
            const std::size_t body_off = r.Offset();
            if (LookupUtf8(out.constant_pool, aname) == "Code") {
                std::uint16_t max_stack = 0, max_locals = 0;
                std::uint32_t code_len = 0;
                if (alen < 8 || !r.ReadU2(max_stack) || !r.ReadU2(max_locals) || !r.ReadU4(code_len)) {
                    out_error = "class_edit: too short";
                    return false;
                }
                loc.code_attr_offset = attr_off;
                loc.bytecode_offset = r.Offset();
                loc.bytecode_len = code_len;
                loc.max_stack = max_stack;
                loc.max_locals = max_locals;
                has_code = true;
                if (alen < r.Offset() - body_off || !r.Skip(alen - (r.Offset() - body_off))) {
                    out_error = "class_edit: too short";
                    return false;
                }
            } else if (!r.Skip(alen)) {
                out_error = "class_edit: too short";
                return false;
            }
        }
        if (has_code) {
            out.methods.push_back(std::move(loc));
        }
    }
    return true;
}

std::optional<MethodCodeLocation> FindMethodCode(const ParsedClassFile& cf, std::string_view method_name,
                                                 std::string_view descriptor) noexcept {
    for (const MethodCodeLocation& m : cf.methods) {
        if (m.name == method_name && m.descriptor == descriptor) {
            return m;
        }
    }
    return std::nullopt;
}

}
