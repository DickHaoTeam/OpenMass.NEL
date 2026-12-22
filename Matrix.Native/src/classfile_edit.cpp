#include "matrix_native/classfile_edit.hpp"

#include <algorithm>
#include <cstring>
#include <format>

namespace matrix_native::classfile {

namespace {

constexpr std::uint16_t kAccPublic = 0x0001;
constexpr std::uint16_t kAccStatic = 0x0008;
constexpr std::uint16_t kAccSuper = 0x0020;
constexpr std::uint16_t kAccNative = 0x0100;

class Reader {
  public:
    explicit Reader(std::span<const std::uint8_t> data) noexcept : data_(data) {
    }
    explicit Reader(const std::vector<std::uint8_t>& data) noexcept : data_(data) {
    }

    [[nodiscard]] bool Ok() const noexcept {
        return ok_;
    }
    [[nodiscard]] std::size_t Pos() const noexcept {
        return pos_;
    }
    [[nodiscard]] std::size_t Remaining() const noexcept {
        return data_.size() - pos_;
    }
    [[nodiscard]] std::span<const std::uint8_t> Data() const noexcept {
        return data_;
    }

    bool ReadU1(std::uint8_t& out) {
        if (Remaining() < 1) {
            ok_ = false;
            return false;
        }
        out = data_[pos_++];
        return true;
    }
    bool ReadU2(std::uint16_t& out) {
        if (Remaining() < 2) {
            ok_ = false;
            return false;
        }
        out = static_cast<std::uint16_t>((data_[pos_] << 8u) | data_[pos_ + 1]);
        pos_ += 2;
        return true;
    }
    bool ReadU4(std::uint32_t& out) {
        if (Remaining() < 4) {
            ok_ = false;
            return false;
        }
        out = (static_cast<std::uint32_t>(data_[pos_]) << 24u) | (static_cast<std::uint32_t>(data_[pos_ + 1]) << 16u) |
              (static_cast<std::uint32_t>(data_[pos_ + 2]) << 8u) | static_cast<std::uint32_t>(data_[pos_ + 3]);
        pos_ += 4;
        return true;
    }
    bool ReadBytes(std::size_t count, std::span<const std::uint8_t>& out) {
        if (count > Remaining()) {
            ok_ = false;
            return false;
        }
        out = data_.subspan(pos_, count);
        pos_ += count;
        return true;
    }
    bool Skip(std::size_t count) {
        if (count > Remaining()) {
            ok_ = false;
            return false;
        }
        pos_ += count;
        return true;
    }

  private:
    std::span<const std::uint8_t> data_;
    std::size_t pos_ = 0;
    bool ok_ = true;
};

void PutU1(std::vector<std::uint8_t>& out, std::uint8_t v) {
    out.push_back(v);
}
void PutU2(std::vector<std::uint8_t>& out, std::uint16_t v) {
    out.push_back(static_cast<std::uint8_t>(v >> 8u));
    out.push_back(static_cast<std::uint8_t>(v & 0xFFu));
}
void PutU4(std::vector<std::uint8_t>& out, std::uint32_t v) {
    out.push_back(static_cast<std::uint8_t>(v >> 24u));
    out.push_back(static_cast<std::uint8_t>((v >> 16u) & 0xFFu));
    out.push_back(static_cast<std::uint8_t>((v >> 8u) & 0xFFu));
    out.push_back(static_cast<std::uint8_t>(v & 0xFFu));
}
void PutBytes(std::vector<std::uint8_t>& out, std::span<const std::uint8_t> bytes) {
    out.insert(out.end(), bytes.begin(), bytes.end());
}

struct CpEntry {
    std::uint8_t tag = 0;
    std::string utf8;
    std::uint16_t a = 0;
    std::uint16_t b = 0;
};

std::string_view CpUtf8(const std::vector<CpEntry>& cp, std::uint16_t idx) noexcept {
    if (idx == 0 || idx >= cp.size() || cp[idx].tag != 1) {
        return {};
    }
    return cp[idx].utf8;
}

bool ParseConstantPool(Reader& r, std::uint16_t& out_count, std::vector<CpEntry>& cp, std::vector<std::uint8_t>* raw) {
    if (!r.ReadU2(out_count) || out_count == 0) {
        return false;
    }
    cp.assign(out_count, {});
    for (std::uint16_t i = 1; i < out_count; ++i) {
        std::uint8_t tag = 0;
        if (!r.ReadU1(tag))
            return false;
        cp[i].tag = tag;
        switch (tag) {
        case 1: {
            std::uint16_t len = 0;
            std::span<const std::uint8_t> bytes;
            if (!r.ReadU2(len) || !r.ReadBytes(len, bytes))
                return false;
            cp[i].utf8.assign(reinterpret_cast<const char*>(bytes.data()), bytes.size());
            if (raw) {
                PutU1(*raw, tag);
                PutU2(*raw, len);
                PutBytes(*raw, bytes);
            }
            break;
        }
        case 3:
        case 4: {
            std::span<const std::uint8_t> bytes;
            if (!r.ReadBytes(4, bytes))
                return false;
            if (raw) {
                PutU1(*raw, tag);
                PutBytes(*raw, bytes);
            }
            break;
        }
        case 5:
        case 6: {
            std::span<const std::uint8_t> bytes;
            if (!r.ReadBytes(8, bytes))
                return false;
            if (raw) {
                PutU1(*raw, tag);
                PutBytes(*raw, bytes);
            }
            ++i;
            break;
        }
        case 7:
        case 8:
        case 16:
        case 19:
        case 20: {
            std::uint16_t a = 0;
            if (!r.ReadU2(a))
                return false;
            cp[i].a = a;
            if (raw) {
                PutU1(*raw, tag);
                PutU2(*raw, a);
            }
            break;
        }
        case 9:
        case 10:
        case 11:
        case 12:
        case 17:
        case 18: {
            std::uint16_t a = 0, b = 0;
            if (!r.ReadU2(a) || !r.ReadU2(b))
                return false;
            cp[i].a = a;
            cp[i].b = b;
            if (raw) {
                PutU1(*raw, tag);
                PutU2(*raw, a);
                PutU2(*raw, b);
            }
            break;
        }
        case 15: {
            std::span<const std::uint8_t> bytes;
            if (!r.ReadBytes(3, bytes))
                return false;
            if (raw) {
                PutU1(*raw, tag);
                PutBytes(*raw, bytes);
            }
            break;
        }
        default:
            return false;
        }
    }
    return true;
}

void EncodeCpEntry(std::vector<std::uint8_t>& out, const CpEntry& e) {
    PutU1(out, e.tag);
    switch (e.tag) {
    case 1: {
        const std::uint16_t len = static_cast<std::uint16_t>(e.utf8.size());
        PutU2(out, len);
        out.insert(out.end(), e.utf8.begin(), e.utf8.end());
        break;
    }
    case 7:
    case 8:
    case 16:
    case 19:
    case 20:
        PutU2(out, e.a);
        break;
    case 9:
    case 10:
    case 11:
    case 12:
    case 17:
    case 18:
        PutU2(out, e.a);
        PutU2(out, e.b);
        break;
    default:
        break;
    }
}

bool VerificationTypeSize(std::span<const std::uint8_t> data, std::size_t pos, std::size_t& out_size) {
    if (pos >= data.size())
        return false;
    const std::uint8_t tag = data[pos];
    if (tag <= 6) {
        out_size = 1;
        return true;
    }
    if (tag == 7 || tag == 8) {
        if (pos + 3 > data.size())
            return false;
        out_size = 3;
        return true;
    }
    return false;
}

bool TransformStackMapTable(std::span<const std::uint8_t> body, std::vector<std::uint8_t>& out, std::string& err) {
    Reader r(body);
    std::uint16_t count = 0;
    if (!r.ReadU2(count)) {
        err = "stackmap too short";
        return false;
    }
    PutU2(out, count);
    std::span<const std::uint8_t> rest;
    if (!r.ReadBytes(r.Remaining(), rest)) {
        err = "stackmap too short";
        return false;
    }
    if (count == 0) {
        PutBytes(out, rest);
        return true;
    }

    const std::uint8_t frame_type = rest[0];
    auto need = [&](std::size_t n) { return n <= rest.size(); };
    if (frame_type <= 63) {
        const unsigned new_delta = static_cast<unsigned>(frame_type) + 5u;
        if (new_delta <= 63) {
            PutU1(out, static_cast<std::uint8_t>(new_delta));
        } else {
            PutU1(out, 251);
            PutU2(out, static_cast<std::uint16_t>(new_delta));
        }
        PutBytes(out, rest.subspan(1));
        return true;
    }
    if (frame_type >= 64 && frame_type <= 127) {
        const unsigned new_delta = static_cast<unsigned>(frame_type - 64) + 5u;
        std::size_t vtsize = 0;
        if (!VerificationTypeSize(rest, 1, vtsize)) {
            err = "stackmap verification type invalid";
            return false;
        }
        if (new_delta <= 63) {
            PutU1(out, static_cast<std::uint8_t>(64 + new_delta));
        } else {
            PutU1(out, 247);
            PutU2(out, static_cast<std::uint16_t>(new_delta));
        }
        PutBytes(out, rest.subspan(1, vtsize));
        PutBytes(out, rest.subspan(1 + vtsize));
        return true;
    }
    if (frame_type == 247) {
        if (!need(3)) {
            err = "stackmap too short";
            return false;
        }
        const std::uint16_t delta = static_cast<std::uint16_t>((rest[1] << 8u) | rest[2]);
        std::size_t vtsize = 0;
        if (!VerificationTypeSize(rest, 3, vtsize) || !need(3 + vtsize)) {
            err = "stackmap verification type invalid";
            return false;
        }
        PutU1(out, 247);
        PutU2(out, static_cast<std::uint16_t>(delta + 5u));
        PutBytes(out, rest.subspan(3));
        return true;
    }
    if (frame_type >= 248 && frame_type <= 255) {
        if (!need(3)) {
            err = "stackmap too short";
            return false;
        }
        const std::uint16_t delta = static_cast<std::uint16_t>((rest[1] << 8u) | rest[2]);
        PutU1(out, frame_type);
        PutU2(out, static_cast<std::uint16_t>(delta + 5u));
        PutBytes(out, rest.subspan(3));
        return true;
    }
    err = "stackmap frame type invalid";
    return false;
}

std::size_t JvmInstructionLength(std::span<const std::uint8_t> code, std::size_t pc, bool& is_switch, bool& malformed) {
    malformed = false;
    is_switch = false;
    if (pc >= code.size()) {
        malformed = true;
        return 0;
    }
    const std::uint8_t op = code[pc];
    auto u2_at = [&](std::size_t off) -> bool { return pc + off + 1 < code.size(); };
    auto u4_at = [&](std::size_t off) -> bool { return pc + off + 3 < code.size(); };
    if (op == 0xaa) {
        is_switch = true;
        std::size_t p = pc + 1;
        while ((p & 3u) != 0)
            ++p;
        if (p + 12 > code.size()) {
            malformed = true;
            return 0;
        }
        const std::uint32_t low = (static_cast<std::uint32_t>(code[p + 4]) << 24u) |
                                  (static_cast<std::uint32_t>(code[p + 5]) << 16u) |
                                  (static_cast<std::uint32_t>(code[p + 6]) << 8u) | code[p + 7];
        const std::uint32_t high = (static_cast<std::uint32_t>(code[p + 8]) << 24u) |
                                   (static_cast<std::uint32_t>(code[p + 9]) << 16u) |
                                   (static_cast<std::uint32_t>(code[p + 10]) << 8u) | code[p + 11];
        if (high < low) {
            malformed = true;
            return 0;
        }
        const std::uint64_t total = p + 12ull + 4ull * (static_cast<std::uint64_t>(high) - low + 1ull);
        if (total > code.size()) {
            malformed = true;
            return 0;
        }
        return static_cast<std::size_t>(total - pc);
    }
    if (op == 0xab) {
        is_switch = true;
        std::size_t p = pc + 1;
        while ((p & 3u) != 0)
            ++p;
        if (p + 8 > code.size()) {
            malformed = true;
            return 0;
        }
        const std::uint32_t npairs = (static_cast<std::uint32_t>(code[p + 4]) << 24u) |
                                     (static_cast<std::uint32_t>(code[p + 5]) << 16u) |
                                     (static_cast<std::uint32_t>(code[p + 6]) << 8u) | code[p + 7];
        const std::uint64_t total = p + 8ull + 8ull * npairs;
        if (total > code.size()) {
            malformed = true;
            return 0;
        }
        return static_cast<std::size_t>(total - pc);
    }
    switch (op) {
    case 0x10:
    case 0x12:
        return 2;
    case 0x11:
        return 3;
    case 0x13:
    case 0x14:
    case 0xb2:
    case 0xb3:
    case 0xb4:
    case 0xb5:
    case 0xb6:
    case 0xb7:
    case 0xb8:
    case 0xbb:
    case 0xbd:
    case 0xc0:
    case 0xc1:
    case 0xc6:
    case 0xc7:
        return 3;
    case 0x15:
    case 0x16:
    case 0x17:
    case 0x18:
    case 0x19:
    case 0x36:
    case 0x37:
    case 0x38:
    case 0x39:
    case 0x3a:
    case 0xa9:
        return 2;
    case 0x84:
        return 3;
    case 0x99:
    case 0x9a:
    case 0x9b:
    case 0x9c:
    case 0x9d:
    case 0x9e:
    case 0x9f:
    case 0xa0:
    case 0xa1:
    case 0xa2:
    case 0xa3:
    case 0xa4:
    case 0xa5:
    case 0xa6:
    case 0xa7:
    case 0xa8:
        return 3;
    case 0xc8:
    case 0xc9:
        return 5;
    case 0xb9:
    case 0xba:
    case 0xbc:
        return 5;
    case 0xc5:
        return 4;
    case 0xc4: {
        if (pc + 1 >= code.size()) {
            malformed = true;
            return 0;
        }
        const std::uint8_t sub = code[pc + 1];
        if (sub == 0x84)
            return 6;
        return 4;
    }
    default:
        break;
    }

    if (op >= 0x00 && op <= 0x0f)
        return 1;
    if (op >= 0x1a && op <= 0x35)
        return 1;
    if (op >= 0x3b && op <= 0x83)
        return 1;
    if (op >= 0x85 && op <= 0x98)
        return 1;
    if (op >= 0xac && op <= 0xb1)
        return 1;
    if (op >= 0xbe && op <= 0xbf)
        return 1;
    if (op >= 0xc2 && op <= 0xc3)
        return 1;
    if (op >= 0xca && op <= 0xff)
        return 1;
    malformed = true;
    return 0;
}

bool TransformCodeAttribute(std::span<const std::uint8_t> body, const std::vector<CpEntry>& cp,
                            std::uint16_t methodref_index, std::vector<std::uint8_t>& out, std::string& err) {
    Reader r(body);
    std::uint16_t max_stack = 0, max_locals = 0;
    std::uint32_t code_len = 0;
    if (!r.ReadU2(max_stack) || !r.ReadU2(max_locals) || !r.ReadU4(code_len)) {
        err = "code attribute truncated";
        return false;
    }
    std::span<const std::uint8_t> code;
    if (!r.ReadBytes(code_len, code)) {
        err = "code attribute truncated";
        return false;
    }

    for (std::size_t pc = 0; pc < code.size();) {
        bool is_switch = false, malformed = false;
        const std::size_t len = JvmInstructionLength(code, pc, is_switch, malformed);
        if (malformed || len == 0) {
            err = "bytecode decode failed";
            return false;
        }
        if (is_switch) {
            err = "switch bytecode unsupported for prologue injection";
            return false;
        }
        pc += len;
    }

    std::uint16_t ex_count = 0;
    if (!r.ReadU2(ex_count)) {
        err = "code attribute truncated";
        return false;
    }
    struct ExEntry {
        std::uint16_t start, end, handler, catch_type;
    };
    std::vector<ExEntry> ex;
    ex.reserve(ex_count);
    for (std::uint16_t i = 0; i < ex_count; ++i) {
        ExEntry e{};
        if (!r.ReadU2(e.start) || !r.ReadU2(e.end) || !r.ReadU2(e.handler) || !r.ReadU2(e.catch_type)) {
            err = "code attribute truncated";
            return false;
        }
        ex.push_back(e);
    }

    struct NestedAttr {
        std::uint16_t name_idx = 0;
        std::span<const std::uint8_t> body;
    };
    std::uint16_t nested_count = 0;
    if (!r.ReadU2(nested_count)) {
        err = "code attribute truncated";
        return false;
    }
    std::vector<NestedAttr> nested;
    nested.reserve(nested_count);
    for (std::uint16_t i = 0; i < nested_count; ++i) {
        std::uint16_t name_idx = 0;
        std::uint32_t len = 0;
        std::span<const std::uint8_t> nb;
        if (!r.ReadU2(name_idx) || !r.ReadU4(len) || !r.ReadBytes(len, nb)) {
            err = "code attribute truncated";
            return false;
        }
        nested.push_back({name_idx, nb});
    }

    const std::uint32_t new_code_len = code_len + 5u;
    PutU2(out, std::max<std::uint16_t>(max_stack, 2));
    PutU2(out, max_locals);
    PutU4(out, new_code_len);
    PutU1(out, 0x2a);
    PutU1(out, 0x2b);
    PutU1(out, 0xb8);
    PutU2(out, methodref_index);
    PutBytes(out, code);

    PutU2(out, ex_count);
    for (const ExEntry& e : ex) {
        if (e.start > code_len || e.end > code_len || e.handler > code_len) {
            err = "exception table offset out of range";
            return false;
        }
        PutU2(out, static_cast<std::uint16_t>(e.start + 5));
        PutU2(out, static_cast<std::uint16_t>(e.end + 5));
        PutU2(out, static_cast<std::uint16_t>(e.handler + 5));
        PutU2(out, e.catch_type);
    }

    PutU2(out, nested_count);
    for (const NestedAttr& attr : nested) {
        const std::string_view name = CpUtf8(cp, attr.name_idx);
        std::vector<std::uint8_t> nb;
        if (name == "LineNumberTable") {
            Reader ar(attr.body);
            std::uint16_t count = 0;
            if (!ar.ReadU2(count)) {
                err = "LineNumberTable truncated";
                return false;
            }
            PutU2(nb, count);
            for (std::uint16_t i = 0; i < count; ++i) {
                std::uint16_t start_pc = 0, line = 0;
                if (!ar.ReadU2(start_pc) || !ar.ReadU2(line)) {
                    err = "LineNumberTable truncated";
                    return false;
                }
                PutU2(nb, static_cast<std::uint16_t>(start_pc + 5));
                PutU2(nb, line);
            }
        } else if (name == "LocalVariableTable" || name == "LocalVariableTypeTable") {
            Reader ar(attr.body);
            std::uint16_t count = 0;
            if (!ar.ReadU2(count)) {
                err = "LocalVariableTable truncated";
                return false;
            }
            PutU2(nb, count);
            for (std::uint16_t i = 0; i < count; ++i) {
                std::uint16_t start_pc = 0, length = 0, name_idx = 0, desc_idx = 0, slot = 0;
                if (!ar.ReadU2(start_pc) || !ar.ReadU2(length) || !ar.ReadU2(name_idx) || !ar.ReadU2(desc_idx) ||
                    !ar.ReadU2(slot)) {
                    err = "LocalVariableTable truncated";
                    return false;
                }
                PutU2(nb, static_cast<std::uint16_t>(start_pc + 5));
                PutU2(nb, length);
                PutU2(nb, name_idx);
                PutU2(nb, desc_idx);
                PutU2(nb, slot);
            }
        } else if (name == "StackMapTable") {
            if (!TransformStackMapTable(attr.body, nb, err)) {
                return false;
            }
        } else {
            nb.assign(attr.body.begin(), attr.body.end());
        }
        PutU2(out, attr.name_idx);
        PutU4(out, static_cast<std::uint32_t>(nb.size()));
        PutBytes(out, nb);
    }
    return true;
}

struct MethodAttr {
    std::uint16_t name_idx = 0;
    std::span<const std::uint8_t> body;
    bool replace = false;
    std::vector<std::uint8_t> new_body;
};

struct MethodInfo {
    std::uint16_t access = 0;
    std::uint16_t name_idx = 0;
    std::uint16_t desc_idx = 0;
    std::vector<MethodAttr> attrs;
};

}

bool InjectMethodPrologue(std::span<const std::uint8_t> class_bytes, std::string_view expected_this_class,
                          std::string_view method_name, std::string_view method_descriptor,
                          std::string_view bridge_class_internal, std::string_view bridge_method_name,
                          std::string_view bridge_method_descriptor, std::vector<std::uint8_t>& out_bytes,
                          std::string& out_error, std::uint16_t* out_methodref_index) {
    out_bytes.clear();
    out_error.clear();
    if (class_bytes.size() < 10 || class_bytes[0] != 0xCA || class_bytes[1] != 0xFE || class_bytes[2] != 0xBA ||
        class_bytes[3] != 0xBE) {
        out_error = "class_edit: bad magic";
        return false;
    }

    Reader header(class_bytes);
    std::uint32_t magic = 0;
    std::uint16_t minor = 0, major = 0, cp_count = 0;
    if (!header.ReadU4(magic) || !header.ReadU2(minor) || !header.ReadU2(major)) {
        out_error = "class_edit: too short";
        return false;
    }

    const std::size_t cp_start = header.Pos();
    std::vector<CpEntry> cp;
    std::vector<std::uint8_t> original_cp_raw;
    if (!ParseConstantPool(header, cp_count, cp, &original_cp_raw)) {
        out_error = "class_edit: invalid constant pool";
        return false;
    }
    const std::size_t cp_end = header.Pos();

    Reader body(class_bytes.subspan(cp_end));
    std::uint16_t access_flags = 0, this_idx = 0, super_idx = 0, iface_count = 0;
    if (!body.ReadU2(access_flags) || !body.ReadU2(this_idx) || !body.ReadU2(super_idx) || !body.ReadU2(iface_count)) {
        out_error = "class_edit: too short";
        return false;
    }
    if (this_idx == 0 || this_idx >= cp.size() || cp[this_idx].tag != 7 || cp[this_idx].a >= cp.size() ||
        cp[cp[this_idx].a].tag != 1) {
        out_error = "class_edit: invalid this_class";
        return false;
    }
    const std::string_view this_name = cp[cp[this_idx].a].utf8;
    if (!expected_this_class.empty() && this_name != expected_this_class) {
        out_error = "class_edit: unexpected class " + std::string(this_name);
        return false;
    }
    if (!body.Skip(static_cast<std::size_t>(iface_count) * 2)) {
        out_error = "class_edit: too short";
        return false;
    }

    const std::size_t interfaces_and_fields_begin = cp_end;
    std::uint16_t field_count = 0;
    if (!body.ReadU2(field_count)) {
        out_error = "class_edit: too short";
        return false;
    }
    for (std::uint16_t i = 0; i < field_count; ++i) {
        std::uint16_t a = 0, n = 0, d = 0, ac = 0;
        if (!body.ReadU2(a) || !body.ReadU2(n) || !body.ReadU2(d) || !body.ReadU2(ac)) {
            out_error = "class_edit: too short";
            return false;
        }
        for (std::uint16_t j = 0; j < ac; ++j) {
            std::uint16_t an = 0;
            std::uint32_t al = 0;
            if (!body.ReadU2(an) || !body.ReadU4(al) || !body.Skip(al)) {
                out_error = "class_edit: too short";
                return false;
            }
        }
    }
    const std::size_t fields_end_offset = cp_end + body.Pos();

    std::uint16_t method_count = 0;
    if (!body.ReadU2(method_count)) {
        out_error = "class_edit: too short";
        return false;
    }
    std::vector<MethodInfo> methods;
    methods.reserve(method_count);
    bool found_target = false;
    for (std::uint16_t i = 0; i < method_count; ++i) {
        MethodInfo m;
        std::uint16_t attr_count = 0;
        if (!body.ReadU2(m.access) || !body.ReadU2(m.name_idx) || !body.ReadU2(m.desc_idx) ||
            !body.ReadU2(attr_count)) {
            out_error = "class_edit: too short";
            return false;
        }
        const bool is_target = CpUtf8(cp, m.name_idx) == method_name && CpUtf8(cp, m.desc_idx) == method_descriptor;
        for (std::uint16_t a = 0; a < attr_count; ++a) {
            MethodAttr attr;
            std::uint32_t len = 0;
            std::span<const std::uint8_t> ab;
            if (!body.ReadU2(attr.name_idx) || !body.ReadU4(len) || !body.ReadBytes(len, ab)) {
                out_error = "class_edit: too short";
                return false;
            }
            attr.body = ab;
            if (is_target && CpUtf8(cp, attr.name_idx) == "Code") {
                attr.replace = true;
                found_target = true;
            }
            m.attrs.push_back(std::move(attr));
        }
        methods.push_back(std::move(m));
    }
    const std::size_t class_attrs_offset = cp_end + body.Pos();
    std::span<const std::uint8_t> class_attrs_span = class_bytes.subspan(class_attrs_offset);
    if (body.Remaining() < 2) {
        out_error = "class_edit: too short";
        return false;
    }
    std::uint16_t class_attr_count = 0;
    {
        Reader car(class_attrs_span);
        if (!car.ReadU2(class_attr_count)) {
            out_error = "class_edit: too short";
            return false;
        }
        for (std::uint16_t i = 0; i < class_attr_count; ++i) {
            std::uint16_t n = 0;
            std::uint32_t l = 0;
            if (!car.ReadU2(n) || !car.ReadU4(l) || !car.Skip(l)) {
                out_error = "class_edit: too short";
                return false;
            }
        }
        class_attrs_span = class_attrs_span.subspan(0, car.Pos());
    }
    if (!found_target) {
        out_error = "class_edit: method not found";
        return false;
    }

    if (bridge_class_internal.size() > 0xFFFF || bridge_method_name.size() > 0xFFFF ||
        bridge_method_descriptor.size() > 0xFFFF) {
        out_error = "classfile: utf8 too long";
        return false;
    }
    const std::uint16_t appended_base = cp_count;
    std::vector<CpEntry> appended;
    auto push = [&](CpEntry e) -> std::uint16_t {
        appended.push_back(std::move(e));
        return static_cast<std::uint16_t>(appended_base + appended.size() - 1);
    };
    CpEntry utf_class;
    utf_class.tag = 1;
    utf_class.utf8 = std::string(bridge_class_internal);
    const std::uint16_t idx_utf_class = push(utf_class);
    CpEntry cls;
    cls.tag = 7;
    cls.a = idx_utf_class;
    const std::uint16_t idx_class = push(cls);
    CpEntry utf_name;
    utf_name.tag = 1;
    utf_name.utf8 = std::string(bridge_method_name);
    const std::uint16_t idx_utf_name = push(utf_name);
    CpEntry utf_desc;
    utf_desc.tag = 1;
    utf_desc.utf8 = std::string(bridge_method_descriptor);
    const std::uint16_t idx_utf_desc = push(utf_desc);
    CpEntry nat;
    nat.tag = 12;
    nat.a = idx_utf_name;
    nat.b = idx_utf_desc;
    const std::uint16_t idx_nat = push(nat);
    CpEntry mref;
    mref.tag = 10;
    mref.a = idx_class;
    mref.b = idx_nat;
    const std::uint16_t idx_mref = push(mref);

    if (static_cast<std::size_t>(cp_count) + appended.size() > 0xFFFFu) {
        out_error = "classfile: constant pool overflow";
        return false;
    }

    for (MethodInfo& m : methods) {
        for (MethodAttr& attr : m.attrs) {
            if (!attr.replace)
                continue;
            if (!TransformCodeAttribute(attr.body, cp, idx_mref, attr.new_body, out_error)) {
                return false;
            }
        }
    }

    out_bytes.reserve(class_bytes.size() + 64);
    PutU1(out_bytes, 0xCA);
    PutU1(out_bytes, 0xFE);
    PutU1(out_bytes, 0xBA);
    PutU1(out_bytes, 0xBE);
    PutU2(out_bytes, minor);
    PutU2(out_bytes, major);
    PutU2(out_bytes, static_cast<std::uint16_t>(cp_count + appended.size()));
    PutBytes(out_bytes, original_cp_raw);
    for (const CpEntry& e : appended) {
        EncodeCpEntry(out_bytes, e);
    }

    std::span<const std::uint8_t> pre_methods =
        class_bytes.subspan(interfaces_and_fields_begin, fields_end_offset - interfaces_and_fields_begin);
    PutBytes(out_bytes, pre_methods);

    PutU2(out_bytes, method_count);
    for (const MethodInfo& m : methods) {
        PutU2(out_bytes, m.access);
        PutU2(out_bytes, m.name_idx);
        PutU2(out_bytes, m.desc_idx);
        PutU2(out_bytes, static_cast<std::uint16_t>(m.attrs.size()));
        for (const MethodAttr& attr : m.attrs) {
            PutU2(out_bytes, attr.name_idx);
            if (attr.replace) {
                PutU4(out_bytes, static_cast<std::uint32_t>(attr.new_body.size()));
                PutBytes(out_bytes, attr.new_body);
            } else {
                PutU4(out_bytes, static_cast<std::uint32_t>(attr.body.size()));
                PutBytes(out_bytes, attr.body);
            }
        }
    }
    PutBytes(out_bytes, class_attrs_span);

    if (out_methodref_index != nullptr) {
        *out_methodref_index = idx_mref;
    }
    (void)cp_start;
    return true;
}

bool PatchConnectionChannelActive(std::span<const std::uint8_t> class_bytes, std::vector<std::uint8_t>& out_bytes,
                                  std::string& out_error) {
    return InjectMethodPrologue(class_bytes, "net/minecraft/network/Connection", "channelActive",
                                "(Lio/netty/channel/ChannelHandlerContext;)V", "MinecraftProxyNative",
                                "onChannelActive", "(Ljava/lang/Object;Ljava/lang/Object;)V", out_bytes, out_error);
}

ClassBuilder::ClassBuilder(std::string_view this_class, std::string_view super_class) {
    entries_.push_back({});
    this_class_index_ = AddClass(this_class);
    super_class_index_ = AddClass(super_class);
}

std::uint16_t ClassBuilder::AddUtf8(std::string_view text) {
    Entry e;
    e.tag = 1;
    e.utf8 = std::string(text);
    entries_.push_back(std::move(e));
    return static_cast<std::uint16_t>(entries_.size() - 1);
}

std::uint16_t ClassBuilder::AddClass(std::string_view internal_name) {
    const std::uint16_t name_idx = AddUtf8(internal_name);
    Entry e;
    e.tag = 7;
    e.a = name_idx;
    entries_.push_back(e);
    return static_cast<std::uint16_t>(entries_.size() - 1);
}

std::uint16_t ClassBuilder::AddNameAndType(std::string_view name, std::string_view descriptor) {
    const std::uint16_t name_idx = AddUtf8(name);
    const std::uint16_t desc_idx = AddUtf8(descriptor);
    Entry e;
    e.tag = 12;
    e.a = name_idx;
    e.b = desc_idx;
    entries_.push_back(e);
    return static_cast<std::uint16_t>(entries_.size() - 1);
}

std::uint16_t ClassBuilder::AddMethodref(std::string_view owner, std::string_view name, std::string_view descriptor) {
    const std::uint16_t owner_idx = AddClass(owner);
    const std::uint16_t nat_idx = AddNameAndType(name, descriptor);
    Entry e;
    e.tag = 10;
    e.a = owner_idx;
    e.b = nat_idx;
    entries_.push_back(e);
    return static_cast<std::uint16_t>(entries_.size() - 1);
}

std::uint16_t ClassBuilder::AddFieldref(std::string_view owner, std::string_view name, std::string_view descriptor) {
    const std::uint16_t owner_idx = AddClass(owner);
    const std::uint16_t nat_idx = AddNameAndType(name, descriptor);
    Entry e;
    e.tag = 9;
    e.a = owner_idx;
    e.b = nat_idx;
    entries_.push_back(e);
    return static_cast<std::uint16_t>(entries_.size() - 1);
}

void ClassBuilder::AddDefaultConstructor() {

    const Entry& cls = entries_[super_class_index_];
    const std::string& super_name = entries_[cls.a].utf8;
    const std::uint16_t super_ctor = AddMethodref(super_name, "<init>", "()V");
    const std::uint16_t init_name = AddUtf8("<init>");
    const std::uint16_t void_desc = AddUtf8("()V");
    const std::uint16_t code_name = AddUtf8("Code");

    std::vector<std::uint8_t> blob;
    PutU2(blob, kAccPublic);
    PutU2(blob, init_name);
    PutU2(blob, void_desc);
    PutU2(blob, 1);
    PutU2(blob, code_name);

    std::vector<std::uint8_t> code_body;
    PutU2(code_body, 1);
    PutU2(code_body, 1);
    PutU4(code_body, 5);
    PutU1(code_body, 0x2a);
    PutU1(code_body, 0xb7);
    PutU2(code_body, super_ctor);
    PutU1(code_body, 0xb1);
    PutU2(code_body, 0);
    PutU2(code_body, 0);
    PutU4(blob, static_cast<std::uint32_t>(code_body.size()));
    PutBytes(blob, code_body);

    method_blobs_.insert(method_blobs_.end(), blob.begin(), blob.end());
    ++method_count_;
}

void ClassBuilder::AddNativeMethod(std::string_view name, std::string_view descriptor, bool is_static, bool is_public) {
    const std::uint16_t name_idx = AddUtf8(name);
    const std::uint16_t desc_idx = AddUtf8(descriptor);
    std::uint16_t access = kAccNative;
    if (is_public)
        access |= kAccPublic;
    if (is_static)
        access |= kAccStatic;

    std::vector<std::uint8_t> blob;
    PutU2(blob, access);
    PutU2(blob, name_idx);
    PutU2(blob, desc_idx);
    PutU2(blob, 0);
    method_blobs_.insert(method_blobs_.end(), blob.begin(), blob.end());
    ++method_count_;
}

bool ClassBuilder::Finish(std::vector<std::uint8_t>& out_bytes, std::string& out_error) const {
    out_bytes.clear();
    if (entries_.size() > 0xFFFFu) {
        out_error = "classfile: constant pool overflow";
        return false;
    }
    for (const Entry& e : entries_) {
        if (e.tag == 1 && e.utf8.size() > 0xFFFFu) {
            out_error = "classfile: utf8 too long";
            return false;
        }
    }
    PutU1(out_bytes, 0xCA);
    PutU1(out_bytes, 0xFE);
    PutU1(out_bytes, 0xBA);
    PutU1(out_bytes, 0xBE);
    PutU2(out_bytes, 0);
    PutU2(out_bytes, 52);
    PutU2(out_bytes, static_cast<std::uint16_t>(entries_.size()));
    for (std::size_t i = 1; i < entries_.size(); ++i) {
        const Entry& e = entries_[i];
        PutU1(out_bytes, e.tag);
        switch (e.tag) {
        case 1: {
            PutU2(out_bytes, static_cast<std::uint16_t>(e.utf8.size()));
            out_bytes.insert(out_bytes.end(), e.utf8.begin(), e.utf8.end());
            break;
        }
        case 7:
            PutU2(out_bytes, e.a);
            break;
        case 9:
        case 10:
        case 11:
        case 12:
            PutU2(out_bytes, e.a);
            PutU2(out_bytes, e.b);
            break;
        default:
            out_error = "classfile: unsupported constant tag";
            out_bytes.clear();
            return false;
        }
    }
    PutU2(out_bytes, static_cast<std::uint16_t>(kAccPublic | kAccSuper));
    PutU2(out_bytes, this_class_index_);
    PutU2(out_bytes, super_class_index_);
    PutU2(out_bytes, 0);
    PutU2(out_bytes, 0);
    PutU2(out_bytes, method_count_);
    PutBytes(out_bytes, method_blobs_);
    PutU2(out_bytes, 0);
    return true;
}

bool BuildHookBridgeClass(std::vector<std::uint8_t>& out_bytes, std::string& out_error) {
    ClassBuilder b("MinecraftProxyNative", "java/lang/Object");
    b.AddNativeMethod("onChannelActive", "(Ljava/lang/Object;Ljava/lang/Object;)V", true);
    b.AddNativeMethod("trace", "(Ljava/lang/String;)V", true);
    return b.Finish(out_bytes, out_error);
}

namespace {

void AddNettyHandlerMethods(ClassBuilder& b, bool with_exception_caught) {
    b.AddDefaultConstructor();
    b.AddNativeMethod("channelActive", "(Lio/netty/channel/ChannelHandlerContext;)V", false);
    b.AddNativeMethod("channelInactive", "(Lio/netty/channel/ChannelHandlerContext;)V", false);
    b.AddNativeMethod("channelRead", "(Lio/netty/channel/ChannelHandlerContext;Ljava/lang/Object;)V", false);
    b.AddNativeMethod("write",
                      "(Lio/netty/channel/ChannelHandlerContext;Ljava/lang/Object;Lio/netty/channel/ChannelPromise;)V",
                      false);
    if (with_exception_caught) {
        b.AddNativeMethod("exceptionCaught", "(Lio/netty/channel/ChannelHandlerContext;Ljava/lang/Throwable;)V", false);
    }
}

}

bool BuildRelayHandlerClass(std::string_view class_name, std::vector<std::uint8_t>& out_bytes, std::string& out_error) {
    ClassBuilder b(class_name, "io/netty/channel/ChannelDuplexHandler");
    AddNettyHandlerMethods(b, false);
    return b.Finish(out_bytes, out_error);
}

bool BuildBSideHandlerClass(std::string_view class_name, std::vector<std::uint8_t>& out_bytes, std::string& out_error) {
    ClassBuilder b(class_name, "io/netty/channel/ChannelDuplexHandler");
    AddNettyHandlerMethods(b, true);
    return b.Finish(out_bytes, out_error);
}

bool BuildChannelInitializerClass(std::string_view class_name, std::vector<std::uint8_t>& out_bytes,
                                  std::string& out_error) {
    ClassBuilder b(class_name, "io/netty/channel/ChannelInitializer");
    b.AddDefaultConstructor();
    b.AddNativeMethod("initChannel", "(Lio/netty/channel/Channel;)V", false);
    return b.Finish(out_bytes, out_error);
}

}
