using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;

namespace MetaForgeSetup;

public partial class MainWindow : Window
{
    private readonly HttpClient _http = new();
    public MainWindow() => InitializeComponent();

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose installation folder" };
        if (dialog.ShowDialog() == true) InstallPath.Text = dialog.FolderName;
    }

    private async void Install_Click(object sender, RoutedEventArgs e)
    {
        InstallButton.IsEnabled = false;
        try
        {
            var payload = Path.Combine(AppContext.BaseDirectory, "payload");
            if (!Directory.Exists(payload) || !File.Exists(Path.Combine(payload, "MetaForge.exe")))
                throw new DirectoryNotFoundException("Setup payload is missing. Download the complete MetaForge installer package and try again.");

            if (!HasDesktopRuntime())
            {
                StatusText.Text = "Downloading the official .NET 8 Desktop Runtime…";
                RequirementText.Text = "The required .NET Desktop Runtime is missing. MetaForge Setup will download and launch Microsoft's official installer.";
                var installer = Path.Combine(Path.GetTempPath(), "windowsdesktop-runtime-8-installer.exe");
                var bytes = await _http.GetByteArrayAsync("https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe");
                await File.WriteAllBytesAsync(installer, bytes);
                StatusText.Text = "Starting Microsoft .NET Runtime installer. Complete that installer, then return here.";
                var process = Process.Start(new ProcessStartInfo(installer) { UseShellExecute = true, Verb = "runas", Arguments = "/install /quiet /norestart" });
                if (process is null) throw new InvalidOperationException("Could not start the .NET runtime installer.");
                await process.WaitForExitAsync();
                if (process.ExitCode != 0 && process.ExitCode != 3010) throw new InvalidOperationException("The .NET Runtime installation did not complete successfully. Exit code: " + process.ExitCode);
                if (!HasDesktopRuntime()) throw new InvalidOperationException(".NET 8 Desktop Runtime is still not detected. Restart Windows if the runtime installer requested it, then run Setup again.");
            }

            var destination = InstallPath.Text.Trim();
            if (string.IsNullOrWhiteSpace(destination)) throw new InvalidOperationException("Choose an installation folder.");
            StatusText.Text = "Installing MetaForge…";
            Directory.CreateDirectory(destination);
            CopyDirectory(payload, destination);
            var exe = Path.Combine(destination, "MetaForge.exe");
            if (DesktopShortcut.IsChecked == true) CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "MetaForge.lnk"), exe);
            if (StartMenuShortcut.IsChecked == true)
            {
                var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "MetaForge");
                Directory.CreateDirectory(folder);
                CreateShortcut(Path.Combine(folder, "MetaForge.lnk"), exe);
            }
            InstallProgress.Value = 100;
            StatusText.Text = "Installation completed.";
            InstallButton.Content = "Finish";
            InstallButton.IsEnabled = true;
            InstallButton.Click -= Install_Click;
            InstallButton.Click += (_, _) => Close();
            MessageBox.Show("MetaForge was installed successfully.", "MetaForge Setup", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            StatusText.Text = "Installation failed.";
            MessageBox.Show(ex.Message, "MetaForge Setup", MessageBoxButton.OK, MessageBoxImage.Error);
            InstallButton.IsEnabled = true;
        }
    }

    private static bool HasDesktopRuntime()
    {
        foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                using var key = baseKey.OpenSubKey(@"SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App");
                if (key?.GetValueNames().Any(v => v.StartsWith("8.", StringComparison.Ordinal)) == true) return true;
            }
            catch { }
        }
        return false;
    }

    private static void CopyDirectory(string source, string destination)
    {
        foreach (var file in Directory.GetFiles(source)) File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
        foreach (var dir in Directory.GetDirectories(source)) CopyDirectory(dir, Path.Combine(destination, Path.GetFileName(dir)));
    }

    private static void CreateShortcut(string shortcutPath, string targetPath)
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("Windows Script Host is unavailable.");
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(shortcutPath);
        shortcut.TargetPath = targetPath;
        shortcut.WorkingDirectory = Path.GetDirectoryName(targetPath);
        shortcut.Description = "MetaForge metadata editor";
        shortcut.Save();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}
