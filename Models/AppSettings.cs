using System;
using System.Collections.Generic;

namespace GravityGrid.Models
{
    public class AppSettings
    {
        public bool StartWithWindows { get; set; } = false;
        public string HotkeyAlwaysOnTop { get; set; } = "Ctrl+Alt+T";
        public string HotkeyRestoreWindow { get; set; } = "Ctrl+Alt+G";
        public List<LayoutRegion> CustomRegions { get; set; } = new List<LayoutRegion>();
    }

    public enum SnapType
    {
        Custom,
        LeftHalf,
        RightHalf,
        TopHalf,
        BottomHalf,
        TopLeftQuarter,
        TopRightQuarter,
        BottomLeftQuarter,
        BottomRightQuarter
    }

    public class LayoutRegion
    {
        public string MonitorId { get; set; } = string.Empty;
        public SnapType Type { get; set; } = SnapType.LeftHalf;
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }
    }

    public class FrozenWindow
    {
        public IntPtr Handle { get; set; }
        public string Title { get; set; } = string.Empty;
        public DateTime FrozenAt { get; set; }
    }
}
