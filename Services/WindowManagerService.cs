using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using GravityGrid.Native;
using GravityGrid.Models;
using Microsoft.Toolkit.Uwp.Notifications;

namespace GravityGrid.Services
{
    public class WindowManagerService
    {
        public ObservableCollection<FrozenWindow> FrozenWindows { get; } = new ObservableCollection<FrozenWindow>();

        public void ToggleAlwaysOnTop(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return;

            var existing = FrozenWindows.FirstOrDefault(w => w.Handle == hWnd);
            string title = GetWindowTitle(hWnd);

            if (existing != null)
            {
                // Unfreeze
                Unfreeze(hWnd);
            }
            else
            {
                // Freeze
                NativeMethods.SetWindowPos(hWnd, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0, 
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_SHOWWINDOW);
                
                FrozenWindows.Add(new FrozenWindow { 
                    Handle = hWnd, 
                    Title = title, 
                    FrozenAt = DateTime.Now 
                });

                ShowToast("Janela Congelada", $"'{title}' agora está sempre no topo.");
            }
        }

        public void Unfreeze(IntPtr hWnd)
        {
            var existing = FrozenWindows.FirstOrDefault(w => w.Handle == hWnd);
            if (existing != null)
            {
                NativeMethods.SetWindowPos(hWnd, NativeMethods.HWND_NOTOPMOST, 0, 0, 0, 0, 
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_SHOWWINDOW);
                
                FrozenWindows.Remove(existing);
                ShowToast("Janela Descongelada", $"'{existing.Title}' voltou ao normal.");
            }
        }

        private void ShowToast(string title, string message)
        {
            new ToastContentBuilder()
                .AddText(title)
                .AddText(message)
                .Show();
        }

        public string GetWindowTitle(IntPtr hWnd)
        {
            const int nChars = 256;
            StringBuilder Buff = new StringBuilder(nChars);
            if (NativeMethods.GetWindowText(hWnd, Buff, nChars) > 0)
            {
                return Buff.ToString();
            }
            return "Janela Desconhecida";
        }

        public IntPtr GetActiveWindow()
        {
            return NativeMethods.GetForegroundWindow();
        }
    }
}
