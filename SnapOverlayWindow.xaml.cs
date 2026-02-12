using System;
using System.Windows;
using System.Windows.Interop;
using GravityGrid.Native;

namespace GravityGrid
{
    public partial class SnapOverlayWindow : Window
    {
        public SnapOverlayWindow()
        {
            InitializeComponent();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var hwnd = new WindowInteropHelper(this).Handle;
            
            // Tornar a janela "click-through" e removê-la do alternador de janelas (Alt+Tab)
            int extendedStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, extendedStyle | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_TOOLWINDOW);
        }

        public void ShowAt(int x, int y, int width, int height)
        {
            this.Left = x;
            this.Top = y;
            this.Width = width;
            this.Height = height;
            this.Show();
        }
    }
}
