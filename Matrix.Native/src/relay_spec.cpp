#include "matrix_native/relay_spec.hpp"

#include "matrix_native/config.hpp"

#include <iterator>

namespace matrix_native::relay {

namespace {

constexpr RedirectMethodSpec kSyncTokenRedirects[] = {
    {"accept", "(Ljava/lang/String;)V", config::kRedirectClassDesc, "setStartTime"},
    {"logout", "()V", config::kRedirectClassDesc, "outputLog"},
};

constexpr std::string_view kStatusCodes[] = {
    "R01", "R02", "R03", "R04", "R05", "R06", "R07", "R08", "R09", "R10", "R11", "R12",
    "R13", "R14", "R15", "R16", "R17", "R18", "R19", "C01", "C02", "C03", "OK",
};

constexpr std::string_view kSyntheticWords[] = {
    "Azure",   "Amber",   "Arcane",   "Aurora", "Blaze",   "Bramble", "Bright", "Cinder",  "Cipher",   "Cobalt",
    "Comet",   "Crimson", "Crystal",  "Dawn",   "Deep",    "Divine",  "Dream",  "Ember",   "Ethereal", "Fable",
    "Fallen",  "Feral",   "Flare",    "Flux",   "Frost",   "Gale",    "Gilded", "Glacier", "Glass",    "Glimmer",
    "Glow",    "Grace",   "Grim",     "Hallow", "Haze",    "Heavy",   "Hidden", "Hollow",  "Horizon",  "Iron",
    "Ivory",   "Jade",    "Karma",    "Keen",   "Lantern", "Lattice", "Lich",   "Lucid",   "Lunar",    "Marble",
    "Mirror",  "Mist",    "Moon",     "Myth",   "Nebula",  "Nexus",   "Night",  "Nova",    "Obsidian", "Onyx",
    "Orbit",   "Pale",    "Phantom",  "Phase",  "Prism",   "Pulse",   "Quartz", "Quiet",   "Radiant",  "Raven",
    "Reactor", "Relic",   "Ridge",    "Rift",   "Rune",    "Saga",    "Sable",  "Scarlet", "Shadow",   "Shard",
    "Silent",  "Silver",  "Solstice", "Somber", "Solar",   "Sonic",   "Spark",  "Stellar", "Storm",    "Swift",
    "Thunder", "Titan",   "Umbral",   "Vector", "Vestige", "Vortex",
};

static_assert(std::size(kSyntheticWords) == 96);

}

std::span<const RedirectMethodSpec> GetSyncTokenRedirectSpecs() noexcept {
    return kSyncTokenRedirects;
}

std::span<const std::string_view> GetSyncTokenStatusCodes() noexcept {
    return kStatusCodes;
}

std::span<const std::string_view> GetSyntheticNameDictionary() noexcept {
    return kSyntheticWords;
}

bool MatchesAntiCheatNoticeForm(std::string_view channel, std::string_view json_payload) noexcept {
    return channel == config::kFilteredPacketChannel &&
           json_payload.find(config::kAntiCheatNoticeMarker) != std::string_view::npos;
}

std::string FormatSyntheticClassName(std::size_t first_idx, std::size_t second_idx) {
    constexpr std::size_t n = std::size(kSyntheticWords);
    const std::string_view first = kSyntheticWords[first_idx % n];
    const std::string_view second = kSyntheticWords[second_idx % n];
    std::string out;
    out.reserve(first.size() + second.size());
    out.append(first);
    out.append(second);
    return out;
}

}
