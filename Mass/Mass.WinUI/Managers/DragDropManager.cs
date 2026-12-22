using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace Mass.WinUI.Managers;

public static class DragDropManager
{
    public static event Action<bool>? DragStatusChanged;

    public static event Action<string[]>? FilesDropped;

    [DllImport("kernel32.dll")]
    private static extern nint GlobalLock(nint hMem);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalUnlock(nint hMem);

    [DllImport("ole32.dll")]
    private static extern void ReleaseStgMedium(ref STGMEDIUM pmedium);

    [DllImport("ole32.dll")]
    private static extern int RegisterDragDrop(nint hwnd, IDropTarget pDropTarget);

    [DllImport("shell32.dll", CharSet = CharSet.Auto)]
    private static extern uint DragQueryFile(nint hDrop, uint iFile, [Out] StringBuilder? lpszFile, uint cch);

    public static void Register(Window window)
    {
        try
        {
            RegisterDragDrop(WindowNative.GetWindowHandle(window), new NativeDropTarget());
        }
        catch (Exception exception)
        {
            App.Logger.Error(exception, "Failed to register drop target.");
        }
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("00000122-0000-0000-C000-000000000046")]
    private interface IDropTarget
    {
        [PreserveSig]
        int DragEnter([In][MarshalAs(UnmanagedType.Interface)] IDataObject pDataObj, [In] uint grfKeyState,
            [In] Point pt, [In][Out] ref uint pdwEffect);

        [PreserveSig]
        int DragOver([In] uint grfKeyState, [In] Point pt, [In][Out] ref uint pdwEffect);

        [PreserveSig]
        int DragLeave();

        [PreserveSig]
        int Drop([In][MarshalAs(UnmanagedType.Interface)] IDataObject pDataObj, [In] uint grfKeyState, [In] Point pt,
            [In][Out] ref uint pdwEffect);
    }

    private struct Point(int x, int y)
    {
        public int x = x;

        public int y = y;
    }

    private class NativeDropTarget : IDropTarget
    {
        public int DragEnter(IDataObject pDataObj, uint grfKeyState, Point pt, ref uint pdwEffect)
        {
            DragStatusChanged?.Invoke(true);
            pdwEffect = 1u;
            return 0;
        }

        public int DragOver(uint grfKeyState, Point pt, ref uint pdwEffect)
        {
            DragStatusChanged?.Invoke(true);
            pdwEffect = 1u;
            return 0;
        }

        public int DragLeave()
        {
            DragStatusChanged?.Invoke(false);
            return 0;
        }

        public int Drop(IDataObject pDataObj, uint grfKeyState, Point pt, ref uint pdwEffect)
        {
            DragStatusChanged?.Invoke(false);
            string[] array = [.. ParseDataObject(pDataObj).Distinct()];
            if (array.Length != 0) FilesDropped?.Invoke(array);
            return 0;
        }

        private List<string> ParseDataObject(object dataObject)
        {
            List<string> list = [];
            var format = new FORMATETC
            {
                cfFormat = 15,
                dwAspect = DVASPECT.DVASPECT_CONTENT,
                lindex = -1,
                tymed = TYMED.TYMED_HGLOBAL
            };
            ((IDataObject)dataObject).GetData(ref format, out var medium);
            if (medium.unionmember == IntPtr.Zero) return list;
            try
            {
                var num = GlobalLock(medium.unionmember);
                if (num == IntPtr.Zero) return list;
                try
                {
                    var num2 = DragQueryFile(num, uint.MaxValue, null, 0u);
                    for (var num3 = 0u; num3 < num2; num3++)
                    {
                        var stringBuilder = new StringBuilder(260);
                        DragQueryFile(num, num3, stringBuilder, 260u);
                        list.Add(stringBuilder.ToString());
                    }

                    return list;
                }
                finally
                {
                    GlobalUnlock(medium.unionmember);
                }
            }
            finally
            {
                ReleaseStgMedium(ref medium);
            }
        }
    }
}
