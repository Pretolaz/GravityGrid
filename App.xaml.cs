using System.Configuration;
using System.Data;
using System.Windows;

namespace GravityGrid;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        // --- SINGLE INSTANCE LOGIC ---
        _mutex = new System.Threading.Mutex(true, "GravityGrid_Unique_Mutex_ID", out bool isNewInstance);
        if (!isNewInstance)
        {
            System.Windows.MessageBox.Show("O GravityGrid já está em execução na bandeja do sistema.");
            System.Windows.Application.Current.Shutdown();
            return;
        }

        this.DispatcherUnhandledException += (s, args) =>
        {
            try {
                System.IO.File.WriteAllText("error_log.txt", args.Exception.ToString());
                System.Windows.MessageBox.Show("Ocorreu um erro fatal. Verifique o error_log.txt.\n\n" + args.Exception.Message);
            } catch { }
            args.Handled = true;
        };
        base.OnStartup(e);
    }
    
    private System.Threading.Mutex? _mutex;

    protected override void OnExit(ExitEventArgs e)
    {
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}

