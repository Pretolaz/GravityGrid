using System;
using System.Runtime.InteropServices;
using System.Windows;
using GravityGrid.Native;

namespace GravityGrid.Services
{
    public class SnapService
    {
        private IntPtr _hWinEventHook;
        private NativeMethods.WinEventDelegate _winEventDelegate;
        private readonly SnapOverlayWindow _overlay;
        private IntPtr _currentDraggingHwnd;
        private bool _isMovingOnly;
        private readonly MonitorService _monitorService = new MonitorService();

        public SnapService()
        {
            _overlay = new SnapOverlayWindow();
            _winEventDelegate = new NativeMethods.WinEventDelegate(WinEventProc);
        }

        public void Start()
        {
            // Hook para eventos de sistema (Movimentação de janelas)
            _hWinEventHook = NativeMethods.SetWinEventHook(
                0x0001, // EVENT_MIN
                0x800B, // EVENT_OBJECT_LOCATIONCHANGE
                IntPtr.Zero,
                _winEventDelegate,
                0, 0,
                NativeMethods.WINEVENT_OUTOFCONTEXT);
        }

        public void Stop()
        {
            if (_hWinEventHook != IntPtr.Zero)
            {
                NativeMethods.UnhookWinEvent(_hWinEventHook);
            }
        }

        private void WinEventProc(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            // idObject == 0 significa OBJID_WINDOW. Ignorar cursores (OBJID_CURSOR = -9) e outros objetos.
            if (idObject != 0) return;

            if (eventType == NativeMethods.EVENT_SYSTEM_MOVESIZESTART)
            {
                _currentDraggingHwnd = hwnd;
                _isMovingOnly = CheckIfDraggingByTitleBar(hwnd);
            }
            else if (eventType == 0x800B) // EVENT_OBJECT_LOCATIONCHANGE
            {
                if (_currentDraggingHwnd == hwnd && _isMovingOnly)
                {
                    UpdateOverlay(hwnd);
                }
            }
            else if (eventType == NativeMethods.EVENT_SYSTEM_MOVESIZEEND)
            {
                if (hwnd == _currentDraggingHwnd)
                {
                    if (_isMovingOnly)
                    {
                        HandleSnap(hwnd);
                    }
                    _overlay.Hide();
                    _currentDraggingHwnd = IntPtr.Zero;
                    _isMovingOnly = false;
                }
            }
        }

        private bool CheckIfDraggingByTitleBar(IntPtr hwnd)
        {
            if (NativeMethods.GetCursorPos(out var pt))
            {
                // WM_NCHITTEST espera as coordenadas em um único LPARAM (Y no high word, X no low word)
                IntPtr lParam = (IntPtr)((pt.Y << 16) | (pt.X & 0xFFFF));
                IntPtr result = NativeMethods.SendMessage(hwnd, NativeMethods.WM_NCHITTEST, IntPtr.Zero, lParam);
                return result.ToInt32() == NativeMethods.HTCAPTION;
            }
            return false;
        }

        private void UpdateOverlay(IntPtr hwnd)
        {
            if (NativeMethods.GetCursorPos(out var mousePos))
            {
                var monitor = GetMonitorAt(mousePos.X, mousePos.Y);
                if (monitor != null)
                {
                    var snapArea = CalculateSnapArea(mousePos.X, mousePos.Y, monitor);
                    _overlay.ShowAt(snapArea.X, snapArea.Y, snapArea.Width, snapArea.Height);
                }
            }
        }

        private struct SnapArea { public int X, Y, Width, Height; }

        private SnapArea CalculateSnapArea(int mouseX, int mouseY, MonitorInfo monitor)
        {
            int mX = monitor.WorkingArea.Left;
            int mY = monitor.WorkingArea.Top;
            int mW = monitor.WorkingArea.Right - monitor.WorkingArea.Left;
            int mH = monitor.WorkingArea.Bottom - monitor.WorkingArea.Top;

            double relX = (double)(mouseX - mX) / mW;
            double relY = (double)(mouseY - mY) / mH;

            // Sensibilidade: 15% das bordas para quadrantes e topo/base
            double threshold = 0.15;

            // 1. ZONA SUPERIOR
            if (relY < threshold)
            {
                if (relX < 0.25) return new SnapArea { X = mX, Y = mY, Width = mW / 2, Height = mH / 2 }; // Top-Left
                if (relX > 0.75) return new SnapArea { X = mX + mW / 2, Y = mY, Width = mW / 2, Height = mH / 2 }; // Top-Right
                return new SnapArea { X = mX, Y = mY, Width = mW, Height = mH / 2 }; // Top-Half
            }

            // 2. ZONA INFERIOR
            if (relY > (1.0 - threshold))
            {
                if (relX < 0.25) return new SnapArea { X = mX, Y = mY + mH / 2, Width = mW / 2, Height = mH / 2 }; // Bottom-Left
                if (relX > 0.75) return new SnapArea { X = mX + mW / 2, Y = mY + mH / 2, Width = mW / 2, Height = mH / 2 }; // Bottom-Right
                return new SnapArea { X = mX, Y = mY + mH / 2, Width = mW, Height = mH / 2 }; // Bottom-Half
            }

            // 3. LATERAIS (Snap Esquerda / Direita)
            if (relX < threshold) return new SnapArea { X = mX, Y = mY, Width = mW / 2, Height = mH }; 
            if (relX > (1.0 - threshold)) return new SnapArea { X = mX + mW / 2, Y = mY, Width = mW / 2, Height = mH };

            // Fallback
            if (relX < 0.5) return new SnapArea { X = mX, Y = mY, Width = mW / 2, Height = mH };
            return new SnapArea { X = mX + mW / 2, Y = mY, Width = mW / 2, Height = mH };
        }

        private MonitorInfo? GetMonitorAt(int x, int y)
        {
            foreach (var monitor in _monitorService.GetMonitors())
            {
                if (x >= monitor.Bounds.Left && x <= monitor.Bounds.Right &&
                    y >= monitor.Bounds.Top && y <= monitor.Bounds.Bottom)
                {
                    return monitor;
                }
            }
            return null;
        }

        private void HandleSnap(IntPtr hwnd)
        {
            if (NativeMethods.GetCursorPos(out var mousePos))
            {
                var monitor = GetMonitorAt(mousePos.X, mousePos.Y);
                if (monitor != null)
                {
                    var area = CalculateSnapArea(mousePos.X, mousePos.Y, monitor);
                    NativeMethods.SetWindowPos(hwnd, IntPtr.Zero, area.X, area.Y, area.Width, area.Height, 0x0040);
                }
            }
        }

        private void SetWindowPos(IntPtr hwnd, int x, int y, int width, int height)
        {
            // Usar user32.dll diretamente (já disponível via NativeMethods ou similar)
            NativeMethods.SetWindowPos(hwnd, IntPtr.Zero, x, y, width, height, 0x0040 /* SWP_SHOWWINDOW */);
        }
    }
}
