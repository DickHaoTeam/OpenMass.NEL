#pragma once

#include <cstdint>
#include <string_view>

namespace matrix_native::config {

inline constexpr wchar_t kLauncherPathSpoofSuffix[] = L"\\FeverApps\\MC\\WPFLauncher.exe";
inline constexpr wchar_t kTriggerModuleName[] = L"MaxHook.dll";
inline constexpr wchar_t kJvmModuleName[] = L"jvm.dll";
inline constexpr wchar_t kNetModuleName[] = L"net.dll";
inline constexpr wchar_t kMinecraftDirName[] = L".minecraft";

inline constexpr std::string_view kDefaultGpuPnpId = R"(PCI\VEN_10DE&DEV_2489)";
inline constexpr std::string_view kDefaultGpuDriverVer = "32.0.15.9100";

inline constexpr std::string_view kSyncTokenClassInternal = "com/heypixel/heypixelmod/SyncToken";
inline constexpr std::string_view kRedirectClassInternal = "sun/awt/util/PerformanceLogger";
inline constexpr std::string_view kRedirectClassDesc = "Lsun/awt/util/PerformanceLogger;";
inline constexpr std::string_view kSyncTokenClassDesc = "Lcom/heypixel/heypixelmod/SyncToken;";
inline constexpr std::string_view kConnectionClassName = "net/minecraft/network/Connection";
inline constexpr std::string_view kChannelActiveName = "channelActive";
inline constexpr std::string_view kChannelActiveDesc = "(Lio/netty/channel/ChannelHandlerContext;)V";

inline constexpr std::string_view kFilteredPacketChannel = "floodgate:form";
inline constexpr std::string_view kAntiCheatNoticeMarker =
    "\"title\":\"\xC2\xA7"
    "4\xC2\xA7"
    "l\xE6\xB8\xB8\xE6\x88\x8F\xE4\xBF\xA1\xE6\x81\xAF\xE6\x94\xB6\xE9\x9B\x86\xE4\xB8\x8E\xE5\x8F\x8D\xE4\xBD\x9C\xE5"
    "\xBC\x8A\xE5\x91\x8A\xE7\x9F\xA5\xE4\xB9\xA6\"";
inline constexpr std::string_view kRelayNotJoinedMessage =
    "\xC2\xA7"
    "f[\xC2\xA7"
    "eMatrix\xC2\xA7"
    "f] \xC2\xA7"
    "f\xE7\x99\xBD\xE7\xAB\xAF\xE6\x9C\xAA\xE8\xBF\x9B\xE6\x9C\x8D";
inline constexpr std::string_view kRelayMotd = "mass";

inline constexpr std::string_view kActualRelayBindHost = "0.0.0.0";
inline constexpr std::string_view kLoggedRelayLoopback = "127.0.0.1";
inline constexpr std::uint16_t kLoggedRelayPort = 25565;

inline constexpr wchar_t kLogPrefix[] = L"matrix_native";
inline constexpr std::string_view kLogDirRelative = R"(\data\logs\native)";
inline constexpr std::size_t kLogRetentionCount = 3;

}
