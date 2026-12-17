using System.Windows;

namespace MetaForgeSetup;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.Any(arg => arg.Equals("/uninstall", StringComparison.OrdinalIgnoreCase)))
        {
            UninstallService.Run(e.Args.Any(arg => arg.Equals("/quiet", StringComparison.OrdinalIgnoreCase)));
            Shutdown();
            return;
        }

        var window = new MetaForgeKurulum.MainWindow();
        MainWindow = window;
        window.Show();
    }
}