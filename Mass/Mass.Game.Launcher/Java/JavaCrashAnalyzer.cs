using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mass.Game.Launcher.Paths;

namespace Mass.Game.Launcher.Java;

public static class JavaCrashAnalyzer
{
    public static string Analyze(MinecraftPath mcPath, IReadOnlyList<string> recentLog, int exitCode)
    {
        var logMc = ReadRecentLog(recentLog);
        var logCrash = ReadLatestCrashReport(mcPath);
        var logHs = ReadLatestHsErr(mcPath);
        var (reason, detail) = Classify(logMc, logCrash, logHs, (uint)exitCode);
        return BuildMessage(reason, detail);
    }

    private static string ReadRecentLog(IReadOnlyList<string> lines)
 => string.Join('\n', lines);

    private static string? ReadLatestCrashReport(MinecraftPath mcPath)
 => ReadNewestFile(Path.Combine(mcPath.Root, "crash-reports"), "crash-*.txt");

    private static string? ReadLatestHsErr(MinecraftPath mcPath)
 => ReadNewestFile(mcPath.Root, "hs_err_pid*.log");

    private static string? ReadNewestFile(string dir, string pattern)
    {
        try
        {
            if (!Directory.Exists(dir))
            {
                return null;
            }
            FileInfo? fileInfo = (from f in Directory.EnumerateFiles(dir, pattern)
                                  select new FileInfo(f) into f
                                  where f.Exists && f.Length > 0 && (DateTime.Now - f.LastWriteTime).TotalMinutes < 5.0
                                  select f).MaxBy((FileInfo f) => f.LastWriteTime);
            return (fileInfo == null) ? null : File.ReadAllText(fileInfo.FullName);
        }
        catch
        {
            return null;
        }
    }

    private static (CrashReason, string) Classify(string logMc, string? logCrash, string? logHs, uint exitCode)
    {
        (CrashReason, string)? tuple = AnalyzeCrit1(logMc, logCrash, logHs);
        if (tuple.HasValue)
        {
            return tuple.Value;
        }
        (CrashReason, string)? tuple2 = AnalyzeCrit2(logMc, logCrash);
        if (tuple2.HasValue)
        {
            return tuple2.Value;
        }
        (CrashReason, string)? tuple3 = AnalyzeCrit3(logMc, logCrash);
        if (!tuple3.HasValue)
        {
            (CrashReason, string)? tuple4 = AnalyzeExitCode(exitCode);
            if (tuple4.HasValue)
            {
                return tuple4.Value;
            }
            if (logHs != null)
            {
                return (CrashReason.HsErrCrash, string.Empty);
            }
            return (CrashReason.Unknown, string.Empty);
        }
        return tuple3.Value;
    }

    private static (CrashReason, string)? AnalyzeExitCode(uint exitCode)
    {
        return exitCode switch
        {
            3221225477u => ((CrashReason, string)?)(CrashReason.WindowsAccessViolation, "0xC0000005"),
            3221225794u => ((CrashReason, string)?)(CrashReason.WindowsDllInitializationFailed, "0xC0000142"),
            3221226356u => ((CrashReason, string)?)(CrashReason.WindowsHeapCorruption, "0xC0000374"),
            3221225595u => ((CrashReason, string)?)(CrashReason.WindowsInvalidImageFormat, "0xC000007B"),
            2147483651u => ((CrashReason, string)?)(CrashReason.WindowsBreakpoint, "0x80000003"),
            3221225785u => ((CrashReason, string)?)(CrashReason.WindowsEntryPointNotFound, "0xC0000139"),
            4294943961u or 4294943962u or 4294943963u or 23333u or 23334u or 23335u => ((CrashReason, string)?)(CrashReason.NativeComponentLoadFailed, ((int)exitCode).ToString()),
            3221225478u => ((CrashReason, string)?)(CrashReason.WindowsInPageError, "0xC0000006"),
            3221225786u => ((CrashReason, string)?)(CrashReason.WindowsControlC, "0xC000013A"),
            3221225781u => ((CrashReason, string)?)(CrashReason.WindowsDllNotFound, "0xC0000135"),
            3221225501u => ((CrashReason, string)?)(CrashReason.WindowsIllegalInstruction, "0xC000001D"),
            3221226505u => ((CrashReason, string)?)(CrashReason.WindowsStackBufferOverrun, "0xC0000409"),
            3221225495u => ((CrashReason, string)?)(CrashReason.WindowsOutOfMemory, "0xC0000017"),
            3221225622u => ((CrashReason, string)?)(CrashReason.WindowsPrivilegedInstruction, "0xC0000096"),
            3221225620u => ((CrashReason, string)?)(CrashReason.WindowsIntegerDivideByZero, "0xC0000094"),
            _ => null,
        };
    }

    private static (CrashReason, string)? AnalyzeCrit1(string logMc, string? logCrash, string? logHs)
    {
        if (logMc.Contains("Unrecognized option:"))
        {
            return (CrashReason.JvmArgError, string.Empty);
        }
        if (logMc.Contains("Open J9 is not supported") || logMc.Contains("OpenJ9 is incompatible") || logMc.Contains(".J9VMInternals."))
        {
            return (CrashReason.OpenJ9, string.Empty);
        }
        if (logMc.Contains("java.lang.NoSuchFieldException: ucp") || logMc.Contains("because module java.base does not export") || logMc.Contains("java.lang.ClassNotFoundException: jdk.nashorn.api.scripting.NashornScriptEngineFactory") || logMc.Contains("Unable to make protected final java.lang.Class java.lang.ClassLoader.defineClass"))
        {
            return (CrashReason.JavaVersionTooHigh, string.Empty);
        }
        if (logMc.Contains("Unsupported class file major version") || logMc.Contains("Unsupported major.minor version"))
        {
            return (CrashReason.JavaVersionIncompat, string.Empty);
        }
        if (logMc.Contains("The driver does not appear to support OpenGL"))
        {
            return (CrashReason.OpenGLNotSupported, string.Empty);
        }
        if (logMc.Contains("Couldn't set pixel format"))
        {
            return (CrashReason.PixelFormatError, string.Empty);
        }
        if (logMc.Contains("java.lang.OutOfMemoryError") || logMc.Contains("an out of memory error"))
        {
            return (CrashReason.OutOfMemory, string.Empty);
        }
        if (!logMc.Contains("Invalid maximum heap size") && (!logMc.Contains("Could not reserve enough space") || !logMc.Contains("for 1048576KB object heap")))
        {
            if (logMc.Contains("Could not reserve enough space") && !logMc.Contains("for 1048576KB object heap"))
            {
                return (CrashReason.OutOfMemory, string.Empty);
            }
            if (logMc.Contains("The directories below appear to be extracted jar files") || logMc.Contains("Extracted mod jars found, loading will NOT continue"))
            {
                return (CrashReason.ModExtracted, string.Empty);
            }
            if (logMc.Contains("DuplicateModsFoundException") || logMc.Contains("Found a duplicate mod") || logMc.Contains("Found duplicate mods") || logMc.Contains("ModResolutionException: Duplicate"))
            {
                return (CrashReason.ModDuplicate, ExtractDuplicateMod(logMc));
            }
            if (logMc.Contains("Incompatible mods found!"))
            {
                return (CrashReason.ModConflict, ExtractBetween(logMc, "Incompatible mods found!", "\n\tat ").Trim());
            }
            if (logMc.Contains("Missing or unsupported mandatory dependencies:"))
            {
                return (CrashReason.ModMissingDep, ExtractAfter(logMc, "Missing or unsupported mandatory dependencies:").Trim());
            }
            if (logMc.Contains("Caught exception from "))
            {
                return (CrashReason.ModCrash, ExtractAfter(logMc, "Caught exception from ").Split('\n', StringSplitOptions.None)[0].Trim());
            }
            if (!logMc.Contains("Failed loading config file "))
            {
                if (logCrash != null)
                {
                    if (logCrash.Contains("Manually triggered debug crash"))
                    {
                        return (CrashReason.ManualDebugCrash, string.Empty);
                    }
                    if (logCrash.Contains("java.lang.OutOfMemoryError"))
                    {
                        return (CrashReason.OutOfMemory, string.Empty);
                    }
                    if (logCrash.Contains("Pixel format not accelerated"))
                    {
                        return (CrashReason.PixelFormatError, string.Empty);
                    }
                    if (logCrash.Contains("LoaderExceptionModCrash: Caught exception from "))
                    {
                        return (CrashReason.ModCrash, ExtractAfter(logCrash, "LoaderExceptionModCrash: Caught exception from ").Split('\n', StringSplitOptions.None)[0].Trim());
                    }
                    if (logCrash.Contains("Failed loading config file "))
                    {
                        return (CrashReason.ModConfigError, ExtractAfter(logCrash, "Failed loading config file ").Split('\n', StringSplitOptions.None)[0].Trim());
                    }
                }
                if (logHs != null)
                {
                    if (logHs.Contains("The system is out of physical RAM or swap space") || logHs.Contains("Out of Memory Error"))
                    {
                        return (CrashReason.OutOfMemory, string.Empty);
                    }
                    if (logHs.Contains("EXCEPTION_UNCAUGHT_CXX_EXCEPTION") && logHs.Contains("com.netease.mc.mod.network.common.Library") && (logHs.Contains("Library.preInit()") || logHs.Contains("Library.PreInit()") || logHs.Contains("Library.LoadLibrary()")))
                    {
                        return (CrashReason.GameCoreVerificationLibraryCrash, string.Empty);
                    }
                    if (logHs.Contains("EXCEPTION_ACCESS_VIOLATION"))
                    {
                        if (logHs.Contains("# C  [ig"))
                        {
                            return (CrashReason.GpuDriverIntelCrash, string.Empty);
                        }
                        if (logHs.Contains("# C  [atio"))
                        {
                            return (CrashReason.GpuDriverAmdCrash, string.Empty);
                        }
                        if (logHs.Contains("# C  [nvoglv"))
                        {
                            return (CrashReason.GpuDriverNvidiaCrash, string.Empty);
                        }
                    }
                }
                return null;
            }
            return (CrashReason.ModConfigError, ExtractAfter(logMc, "Failed loading config file ").Split('\n', StringSplitOptions.None)[0].Trim());
        }
        return (CrashReason.OutOfMemory, string.Empty);
    }

    private static (CrashReason, string)? AnalyzeCrit2(string logMc, string? logCrash)
    {
        if (IsMixin(logMc, out var modName))
        {
            return (CrashReason.ModMixinFailed, modName ?? string.Empty);
        }
        if (logCrash == null || !IsMixin(logCrash, out var modName2))
        {
            if (logMc.Contains("due to errors, provided by "))
            {
                return (CrashReason.ModCrash, ExtractBetween(logMc, "due to errors, provided by '", "'").Trim());
            }
            return null;
        }
        return (CrashReason.ModMixinFailed, modName2 ?? string.Empty);
    }

    private static (CrashReason, string)? AnalyzeCrit3(string logMc, string? logCrash)
    {
        if (logMc.Contains("Failed to create mod instance."))
        {
            return (CrashReason.ModCrash, ExtractAfter(logMc, "Failed to create mod instance.").Split('\n', StringSplitOptions.None)[0].Trim());
        }
        if (logMc.Contains("Mod resolution failed"))
        {
            return (CrashReason.ModMissingDep, string.Empty);
        }
        if (logCrash != null && logCrash.Contains("-- MOD ") && logCrash.Contains(".jar"))
        {
            return (CrashReason.ModCrash, ExtractBetween(logCrash, "Mod File: ", "\n").Trim());
        }
        return null;
    }

    private static bool IsMixin(string log, out string? modName)
    {
        modName = null;
        if (!log.Contains("Mixin prepare failed ") && !log.Contains("Mixin apply failed ") && !log.Contains("MixinApplyError") && !log.Contains("MixinTransformerError") && !log.Contains("mixin.injection.throwables.") && !log.Contains(".json] FAILED during )"))
        {
            return false;
        }
        var text = ExtractBetween(log, "from mod ", "] from").Trim();
        if (!string.IsNullOrEmpty(text))
        {
            modName = text;
            return true;
        }
        var text2 = ExtractBetween(log, "for mod ", " failed").Trim();
        if (!string.IsNullOrEmpty(text2))
        {
            modName = text2;
            return true;
        }
        return true;
    }

    private static string ExtractAfter(string s, string marker)
    {
        var num = s.IndexOf(marker, StringComparison.Ordinal);
        if (num >= 0)
        {
            var num2 = num + marker.Length;
            return s.Substring(num2, s.Length - num2);
        }
        return string.Empty;
    }

    private static string ExtractBetween(string s, string start, string end)
    {
        var num = s.IndexOf(start, StringComparison.Ordinal);
        if (num < 0)
        {
            return string.Empty;
        }
        num += start.Length;
        var num2 = s.IndexOf(end, num, StringComparison.Ordinal);
        if (num2 >= 0)
        {
            return s.Substring(num, num2 - num);
        }
        return s.Substring(num, s.Length - num);
    }

    private static string ExtractDuplicateMod(string logMc)
    {
        var text = ExtractAfter(logMc, "Found a duplicate mod");
        if (!string.IsNullOrEmpty(text))
        {
            return text.Split('\n')[0].Trim();
        }
        return string.Empty;
    }

    private static string BuildMessage(CrashReason reason, string? detail)
    {
        var text = (string.IsNullOrWhiteSpace(detail) ? string.Empty : ("（" + detail.Trim() + "）"));
        return reason switch
        {
            CrashReason.ModDuplicate => "检测到重复安装的 Mod" + text + "，导致游戏崩溃。\n请删除重复的 Mod 文件后重新启动。",
            CrashReason.ModConfigError => "Mod 配置文件损坏或格式错误" + text + "，导致游戏崩溃。\n请删除该配置文件，游戏重启后将自动重新生成。",
            CrashReason.OutOfMemory => "游戏内存不足导致崩溃。\n请尝试在启动设置中增加分配给游戏的内存，或关闭其他占用内存的程序。",
            CrashReason.GpuDriverNvidiaCrash => "NVIDIA 显卡驱动不兼容导致游戏崩溃（EXCEPTION_ACCESS_VIOLATION）。\n请更新 NVIDIA 显卡驱动程序。",
            CrashReason.NativeComponentLoadFailed => (!(detail == "23334") && !(detail == "-23334")) ? ((!(detail == "23335") && !(detail == "-23335")) ? "Mass 验证组件加载失败\n请重新启动客户端后重试。" : "Mass 原生组件初始化失败\n请重新启动客户端后重试；若持续出现，请使用「设置」→「游戏」→「影子端修复」。") : "Mass 验证组件加载失败\n请检查设备时间是否准确，并重启客户端后重试。",
            CrashReason.GpuDriverIntelCrash => "Intel 显卡驱动不兼容导致游戏崩溃（EXCEPTION_ACCESS_VIOLATION）。\n请更新 Intel 核显驱动，或尝试切换到独立显卡。",
            CrashReason.WindowsDllInitializationFailed => BuildWindowsExitCodeMessage(text, "DLL 初始化失败，可能与显卡驱动、运行库或原生组件异常有关。"),
            CrashReason.JavaVersionIncompat => "Java 版本与游戏不兼容，导致崩溃。\n请确认游戏使用了正确版本的 Java。",
            CrashReason.ModCrash => "Mod 导致游戏崩溃" + text + "。\n请尝试移除该 Mod 后重新启动。",
            CrashReason.OpenGLNotSupported => "显卡不支持 OpenGL，无法运行游戏。\n请更新显卡驱动，或在支持 OpenGL 的设备上运行。",
            CrashReason.ModExtracted => "有 Mod 文件被解压了，导致游戏无法继续运行。\nMod 应以 .jar 文件形式放入 mods 文件夹，不能解压。",
            CrashReason.WindowsPrivilegedInstruction => BuildWindowsExitCodeMessage(text, "程序执行了当前权限或处理器不允许的指令，可能是原生组件不兼容。"),
            CrashReason.OpenJ9 => "当前使用的 Java 为 OpenJ9，Minecraft 不支持 OpenJ9。\n请切换到 HotSpot 版本的 Java 后重新启动。",
            CrashReason.ModMixinFailed => "Mod Mixin 注入失败" + text + "，导致游戏崩溃。\n此 Mod 可能与当前游戏版本不兼容。",
            CrashReason.PixelFormatError => "显卡驱动不支持所需的像素格式，导致游戏无法启动。\n请尝试更新显卡驱动程序。",
            CrashReason.WindowsIllegalInstruction => BuildWindowsExitCodeMessage(text, "程序执行了当前处理器不支持或无效的指令，通常与游戏文件损坏、Java/Mod 不兼容或运行环境异常有关。"),
            CrashReason.WindowsBreakpoint => BuildWindowsExitCodeMessage(text, "程序触发了断点异常，可能由调试器或注入组件触发。"),
            CrashReason.WindowsIntegerDivideByZero => BuildWindowsExitCodeMessage(text, "程序执行了整数除零操作，属于原生代码运行异常。"),
            CrashReason.WindowsHeapCorruption => BuildWindowsExitCodeMessage(text, "检测到堆内存损坏，常见于原生 DLL、显卡驱动或 Mod 崩溃。"),
            CrashReason.WindowsInPageError => BuildWindowsExitCodeMessage(text, "程序读取内存页失败，可能与磁盘、文件损坏或内存映射异常有关。"),
            CrashReason.ManualDebugCrash => "检测到玩家手动触发了调试崩溃（F3+C）。\n这是正常行为，重新启动游戏即可。",
            CrashReason.WindowsOutOfMemory => BuildWindowsExitCodeMessage(text, "Windows 无法为程序分配所需内存，可能是系统内存或虚拟内存不足。"),
            CrashReason.ModConflict => "存在互不兼容的 Mod" + text + "，导致游戏崩溃。\n请移除冲突的 Mod 之一后重新启动。",
            CrashReason.HsErrCrash => "Java 虚拟机或原生组件发生崩溃，未能确定具体原因。\n如需排查，请查看游戏目录下的 hs_err_pid*.log 崩溃日志。",
            CrashReason.WindowsEntryPointNotFound => BuildWindowsExitCodeMessage(text, "DLL 中找不到程序需要的入口点，通常是 DLL 版本不匹配。"),
            CrashReason.JvmArgError => "Java 虚拟机参数有误，导致游戏无法启动。\n请检查启动设置中的 JVM 参数是否正确。",
            CrashReason.WindowsAccessViolation => BuildWindowsExitCodeMessage(text, "程序访问了无效的内存地址，通常与游戏文件损坏、显卡驱动、Java/Mod 不兼容或其他运行环境异常有关。"),
            CrashReason.ModMissingDep => "Mod 缺少前置依赖或游戏版本不匹配" + text + "。\n请检查 Mod 的要求并安装所需的前置 Mod。",
            CrashReason.GpuDriverAmdCrash => "AMD 显卡驱动不兼容导致游戏崩溃（EXCEPTION_ACCESS_VIOLATION）。\n请更新 AMD 显卡驱动程序。",
            CrashReason.WindowsDllNotFound => BuildWindowsExitCodeMessage(text, "启动所需的 DLL 文件不存在，可能是游戏文件或运行库不完整。"),
            CrashReason.JavaVersionTooHigh => "当前 Java 版本过高，与此版本游戏不兼容。\n游戏将自动使用匹配的 Java 版本，请重新启动。",
            CrashReason.GameCoreVerificationLibraryCrash => "游戏核心验证支持库崩溃\n解决方案：「设置」→「游戏」→「影子端修复 - 修复游戏」",
            CrashReason.WindowsInvalidImageFormat => BuildWindowsExitCodeMessage(text, "程序或 DLL 文件格式无效，常见于 32/64 位组件混用或运行库损坏。"),
            CrashReason.WindowsStackBufferOverrun => BuildWindowsExitCodeMessage(text, "程序触发了栈缓冲区溢出保护，通常与原生组件异常有关。"),
            CrashReason.WindowsControlC => BuildWindowsExitCodeMessage(text, "进程收到 Ctrl+C 或终止信号，可能是用户中止或被外部程序终止。"),
            _ => "游戏发生了崩溃，未能确定具体原因。\n如需排查，请查看游戏目录下 crash-reports 文件夹中的崩溃报告。",
        };
    }

    private static string BuildWindowsExitCodeMessage(string detail, string cause)
 => $"Windows 返回值 {detail}：{cause}\n解决方案：「设置」→「游戏」→「影子端修复 - 修复游戏」";
}
