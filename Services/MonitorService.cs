using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using GravityGrid.Native;

namespace GravityGrid.Services
{
    public class MonitorInfo
    {
        public string DeviceName { get; set; } = string.Empty;
        public NativeMethods.RECT Bounds { get; set; }
        public NativeMethods.RECT WorkingArea { get; set; }
        public bool IsPrimary { get; set; }
    }

    public class MonitorService
    {
        public List<MonitorInfo> GetMonitors()
        {
            var monitors = new List<MonitorInfo>();
            
            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr hMonitor, IntPtr hdcMonitor, ref NativeMethods.RECT lprcMonitor, IntPtr dwData) =>
            {
                var mi = new NativeMethods.MONITORINFOEX();
                mi.cbSize = Marshal.SizeOf(typeof(NativeMethods.MONITORINFOEX));
                if (NativeMethods.GetMonitorInfo(hMonitor, ref mi))
                {
                    monitors.Add(new MonitorInfo
                    {
                        DeviceName = mi.szDevice,
                        Bounds = mi.rcMonitor,
                        WorkingArea = mi.rcWork,
                        IsPrimary = (mi.dwFlags & 1) != 0
                    });
                }
                return true;
            }, IntPtr.Zero);

            return monitors;
        }

        private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref NativeMethods.RECT lprcMonitor, IntPtr dwData);

        [DllImport("user32.dll")]
        private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);
    }
}
