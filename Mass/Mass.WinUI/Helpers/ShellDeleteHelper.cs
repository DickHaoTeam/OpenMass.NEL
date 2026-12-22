using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Mass.WinUI.Helpers;

internal static class ShellDeleteHelper
{
    internal static unsafe void ConfirmAndDeleteDirectory(nint owner, object path)
    {
        fixed (char* ptr = (string?)path + "\0")
        {
            int num;
            int aborted;
            if (IntPtr.Size != 4)
            {
                var operation = new FileOperation64
                {
                    Owner = owner,
                    Function = 3u,
                    From = (nint)ptr,
                    Flags = 16384
                };
                num = SHFileOperationW(ref operation);
                aborted = operation.Aborted;
            }
            else
            {
                var operation2 = new FileOperation32
                {
                    Owner = owner,
                    Function = 3u,
                    From = (nint)ptr,
                    Flags = 16384
                };
                num = SHFileOperationW(ref operation2);
                aborted = operation2.Aborted;
            }

            if (num != 0 && aborted == 0) throw new IOException($"Windows Shell delete failed (0x{num:X}).");
        }
    }

    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern int SHFileOperationW(ref FileOperation32 operation);

    [DllImport("shell32.dll", ExactSpelling = true)]
    private static extern int SHFileOperationW(ref FileOperation64 operation);

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct FileOperation32
    {
        public nint Owner;

        public uint Function;

        public nint From;

        public nint To;

        public ushort Flags;

        public int Aborted;

        public nint NameMappings;

        public nint ProgressTitle;
    }

    private struct FileOperation64
    {
        public nint Owner;

        public uint Function;

        public nint From;

        public nint To;

        public ushort Flags;

        public int Aborted;

        public nint NameMappings;

        public nint ProgressTitle;
    }
}
