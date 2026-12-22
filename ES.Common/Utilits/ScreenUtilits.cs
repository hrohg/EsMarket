using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace ES.Common.Utilits
{
    public class ScreenUtilits
    {
        private const int MONITORINFOF_PRIMARY = 0x00000001;

        // Structures
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        private struct MONITORINFOEX
        {
            public int cbSize; // Size of the structure
            public Rect rcMonitor; // Monitor rectangle
            public Rect rcWork; // Work area rectangle
            public uint dwFlags; // Flags (e.g., primary monitor)

            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szDevice; // Monitor name
        }

        // Delegate for EnumDisplayMonitors
        private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, IntPtr lprcMonitor, IntPtr dwData);

        // Import User32.dll functions
        [DllImport("user32.dll")]
        private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX lpmi);

        private static List<MonitorInfo> _actualScreens = new List<MonitorInfo>();
        public static List<MonitorInfo> GetSecondaryScreens()
        {

            if (_actualScreens == null || _actualScreens.Count == 0)
            {
                _actualScreens = new List<MonitorInfo>();
                RefreshActualScreens();
            }

            return _actualScreens.Where(s => !s.IsPrimary).ToList();
        }
        public static void RefreshActualScreens()
        {
            _actualScreens.Clear();

            //var monitors = GetAllMonitors();

            //MonitorEnumProc callback = (IntPtr hMonitor, IntPtr hdc, ref Rect prect, int d) =>
            MonitorEnumProc callback = (IntPtr hMonitor, IntPtr hdcMonitor, IntPtr lprcMonitor, IntPtr dwData) =>
            {

                string displayName = string.Empty;
                var monitorInfo = new MONITORINFOEX
                {
                    cbSize = Marshal.SizeOf(typeof(MONITORINFOEX))
                };

                if (GetMonitorInfo(hMonitor, ref monitorInfo))
                {
                    _actualScreens.Add(new MonitorInfo()
                    {
                        Bounds = new Rect()
                        {
                            Left = monitorInfo.rcMonitor.Left,
                            Top = monitorInfo.rcMonitor.Top,
                            Right = monitorInfo.rcMonitor.Right,
                            Bottom = monitorInfo.rcMonitor.Bottom
                        },
                        IsPrimary = monitorInfo.dwFlags == 1,
                        DisplayName = monitorInfo.szDevice
                    });
                }
                IntPtr val = lprcMonitor;
                val = hdcMonitor;
                val = dwData;
                if (GetMonitorInfo(val, ref monitorInfo))
                {

                }
                return true;
            };

            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);
        }
    }

    public class MonitorInfo
    {
        public bool IsPrimary = false;
        public Rect Bounds = new Rect();
        public string DisplayName;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Rect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        // Calculate width and height from RECT
        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }
}
