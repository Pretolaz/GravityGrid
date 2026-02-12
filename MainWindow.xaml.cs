using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Forms;
using GravityGrid.Services;
using GravityGrid.Native;
using Button = System.Windows.Controls.Button;

namespace GravityGrid
{
    public partial class MainWindow : Window
    {
        private readonly MonitorService _monitorService = new MonitorService();
        private readonly WindowManagerService _windowManagerService = new WindowManagerService();
        private readonly SnapService _snapService = new SnapService();
        private readonly SettingsService _settingsService = new SettingsService();
        
        private HwndSource? _source;
        private const int HOTKEY_ID = 9000;
        private const int HOTKEY_RESTORE_ID = 9001;
        private NotifyIcon? _notifyIcon;
        private bool _isShuttingDown = false;

        public MainWindow()
        {
            InitializeComponent();
            LoadAppIcons();
            SetupTrayIcon();
            Loaded += MainWindow_Loaded;
            
            // Vincular a lista de janelas congeladas à UI
            FrozenWindowsList.ItemsSource = _windowManagerService.FrozenWindows;
        }

        private void LoadAppIcons()
        {
            try
            {
                string iconPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icon.ico");
                if (System.IO.File.Exists(iconPath))
                {
                    this.Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri(iconPath));
                }
            }
            catch { }
        }

        private void SetupTrayIcon()
        {
            System.Drawing.Icon trayIcon;
            try 
            {
                var iconUri = new Uri("pack://application:,,,/icon.ico");
                var streamInfo = System.Windows.Application.GetResourceStream(iconUri);
                using (var stream = streamInfo.Stream)
                {
                    trayIcon = new System.Drawing.Icon(stream);
                }
            }
            catch 
            {
                trayIcon = System.Drawing.SystemIcons.Application;
            }

            _notifyIcon = new NotifyIcon
            {
                Icon = trayIcon,
                Text = "GravityGrid",
                Visible = true
            };
            _notifyIcon.DoubleClick += (s, e) => { Show(); WindowState = WindowState.Normal; };
            
            var contextMenu = new ContextMenuStrip();
            contextMenu.Items.Add("Abrir Configurações", null, (s, e) => { Show(); WindowState = WindowState.Normal; });
            contextMenu.Items.Add("Sair", null, (s, e) => { _isShuttingDown = true; System.Windows.Application.Current.Shutdown(); });
            _notifyIcon.ContextMenuStrip = contextMenu;
        }

        private void ShowTrayToast(string title, string message)
        {
            new Microsoft.Toolkit.Uwp.Notifications.ToastContentBuilder()
                .AddText(title)
                .AddText(message)
                .Show();
        }

        protected override void OnStateChanged(EventArgs e)
        {
            if (WindowState == WindowState.Minimized)
            {
                this.Hide();
            }
            base.OnStateChanged(e);
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            var helper = new WindowInteropHelper(this);
            _source = HwndSource.FromHwnd(helper.Handle);
            _source.AddHook(HwndHook);

            RegisterGlobalHotKeys(helper.Handle);
            UpdateMonitorInfo();
            _snapService.Start();

            // Carregar configurações iniciais
            var settings = _settingsService.Load();
            
            // Iniciar oculto na bandeja como solicitado
            this.Hide();

            // Mensagem de boas-vindas e instrução de uso
            ShowTrayToast("GravityGrid Ativo", "O aplicativo está rodando na bandeja. Use Ctrl+Alt+G para abrir as configurações.");
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (!_isShuttingDown)
            {
                // Em vez de fechar, apenas esconde
                e.Cancel = true;
                this.Hide();
                ShowTrayToast("GravityGrid em Background", "O aplicativo continua rodando na bandeja. Use Ctrl+Alt+G para restaurar.");
            }
            base.OnClosing(e);
        }

        private void RegisterGlobalHotKeys(IntPtr handle)
        {
            // Ctrl + Alt + T (0x54)
            NativeMethods.RegisterHotKey(handle, HOTKEY_ID, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT, 0x54);
            // Ctrl + Alt + G (0x47)
            NativeMethods.RegisterHotKey(handle, HOTKEY_RESTORE_ID, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT, 0x47);
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_HOTKEY = 0x0312;
            if (msg == WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == HOTKEY_ID)
                {
                    OnHotKeyFired();
                    handled = true;
                }
                else if (id == HOTKEY_RESTORE_ID)
                {
                    OnRestoreHotKeyFired();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        private void OnRestoreHotKeyFired()
        {
            this.Show();
            this.WindowState = WindowState.Normal;
            this.Topmost = true;
            this.Activate();
        }

        private void OnHotKeyFired()
        {
            var targetHWnd = _windowManagerService.GetActiveWindow();
            
            // Evitar que a própria janela de config seja "congelada" por acidente se estiver em foco
            if (targetHWnd == new WindowInteropHelper(this).Handle) return;

            _windowManagerService.ToggleAlwaysOnTop(targetHWnd);
        }

        private void UnfreezeButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is IntPtr handle)
            {
                _windowManagerService.Unfreeze(handle);
            }
        }

        private void UpdateMonitorInfo()
        {
            var monitors = _monitorService.GetMonitors();
            MonitorStatusText.Text = $"{monitors.Count} monitor(es) identificado(s):";
            foreach (var m in monitors)
            {
                MonitorStatusText.Text += $"\n• {m.DeviceName} ({m.Bounds.Right - m.Bounds.Left}x{m.Bounds.Bottom - m.Bounds.Top})";
                if (m.IsPrimary) MonitorStatusText.Text += " [Principal]";
            }
        }

        private void ReloadMonitors_Click(object sender, RoutedEventArgs e)
        {
            UpdateMonitorInfo();
        }

        protected override void OnClosed(EventArgs e)
        {
            _source?.RemoveHook(HwndHook);
            NativeMethods.UnregisterHotKey(new WindowInteropHelper(this).Handle, HOTKEY_ID);
            _snapService.Stop();
            
            _notifyIcon?.Dispose();

            // Salvar configurações ao fechar
            _settingsService.Save(_settingsService.Load());
            
            base.OnClosed(e);
        }
    }
}