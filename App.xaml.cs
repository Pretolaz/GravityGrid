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
}

