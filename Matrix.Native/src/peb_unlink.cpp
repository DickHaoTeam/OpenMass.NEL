#include "matrix_native/peb_unlink.hpp"

#include <intrin.h>

#include <cstring>

namespace matrix_native {

namespace {

struct UnicodeStringView {
    USHORT length;
    USHORT maximum_length;
    PWSTR buffer;
};

struct LdrDataEntryLayout {
    LIST_ENTRY in_load_order_links;
    LIST_ENTRY in_memory_order_links;
    LIST_ENTRY in_initialization_order_links;
    PVOID dll_base;
    PVOID entry_point;
    ULONG size_of_image;
    UnicodeStringView full_dll_name;
    UnicodeStringView base_dll_name;
};

struct PebLdrDataLayout {
    ULONG length;
    BOOLEAN initialized;
    PVOID ss_handle;
    LIST_ENTRY in_load_order_module_list;
};

struct PebLayout {
    BYTE reserved[0x18];
    PebLdrDataLayout* ldr;
};

void UnlinkEntry(LIST_ENTRY* entry) noexcept {
    if (entry == nullptr || entry->Flink == nullptr || entry->Blink == nullptr) {
        return;
    }
    entry->Blink->Flink = entry->Flink;
    entry->Flink->Blink = entry->Blink;
    entry->Flink = entry;
    entry->Blink = entry;
}

void ZeroUnicodeBuffer(UnicodeStringView& str) noexcept {
    if (str.buffer != nullptr && str.length != 0) {
        std::memset(str.buffer, 0, str.length);
    }
}

}

bool UnlinkModuleFromPeb(HMODULE module) noexcept {
    if (module == nullptr) {
        return false;
    }
#ifdef _M_X64
    auto* peb = reinterpret_cast<PebLayout*>(__readgsqword(0x60));
    if (peb == nullptr || peb->ldr == nullptr) {
        return false;
    }

    LIST_ENTRY* head = &peb->ldr->in_load_order_module_list;
    if (head->Flink == nullptr) {
        return false;
    }

    for (LIST_ENTRY* cur = head->Flink; cur != nullptr && cur != head; cur = cur->Flink) {
        auto* entry = reinterpret_cast<LdrDataEntryLayout*>(cur);
        if (entry->dll_base == static_cast<PVOID>(module)) {
            UnlinkEntry(&entry->in_load_order_links);
            UnlinkEntry(&entry->in_memory_order_links);
            UnlinkEntry(&entry->in_initialization_order_links);
            ZeroUnicodeBuffer(entry->full_dll_name);
            ZeroUnicodeBuffer(entry->base_dll_name);
            return true;
        }
    }
#else
    (void)module;
#endif
    return false;
}

}
