using Microsoft.Win32;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace MetaForgeKurulum;

public partial class MainWindow : Window
{
    private static readonly HttpClient Http = new();

    public MainWindow()
    {
        InitializeComponent();
        LanguageSelector.SelectedIndex = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName switch
        {
            "tr" => 1, "de" => 2, "fr" => 3, "es" => 4, _ => 0
        };
    }

    private void LanguageSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded) return;
        ApplyLanguage(LanguageSelector.SelectedIndex);
    }

    private void ApplyLanguage(int language)
    {
        var text = language switch
        {
            1 => new[] { "MetaForge'u yükle", "Dil ve kurulum seçeneklerini belirleyin.", "Kurulum klasörü", "Gözat", "Masaüstü kısayolu oluştur", "Başlat menüsünde kısayol oluştur", "Sistem gereksinimleri", ".NET 8 Masaüstü Çalışma Zamanı otomatik denetlenir. Eksikse Microsoft'un resmî yükleyicisi başlatılır.", "İptal", "Yükle", "Hazır" },
            2 => new[] { "MetaForge installieren", "Sprache und Installationsoptionen auswählen.", "Installationsordner", "Durchsuchen", "Desktop-Verknüpfung erstellen", "Verknüpfung im Startmenü erstellen", "Systemanforderungen", "Die .NET 8 Desktop Runtime wird automatisch geprüft. Falls sie fehlt, wird der offizielle Microsoft-Installer gestartet.", "Abbrechen", "Installieren", "Bereit" },
            3 => new[] { "Installer MetaForge", "Choisissez la langue et les options d’installation.", "Dossier d’installation", "Parcourir", "Créer un raccourci sur le bureau", "Créer un raccourci dans le menu Démarrer", "Configuration requise", "Le runtime .NET 8 Desktop est vérifié automatiquement. S’il manque, l’installeur officiel de Microsoft sera lancé.", "Annuler", "Installer", "Prêt" },
            4 => new[] { "Instalar MetaForge", "Elige el idioma y las opciones de instalación.", "Carpeta de instalación", "Examinar", "Crear acceso directo en el escritorio", "Crear acceso directo en el menú Inicio", "Requisitos del sistema", "Se comprobará automáticamente .NET 8 Desktop Runtime. Si falta, se iniciará el instalador oficial de Microsoft.", "Cancelar", "Instalar", "Listo" },
            _ => new[] { "Install MetaForge", "Choose your language and installation options.", "Installation folder", "Browse", "Create a desktop shortcut", "Create a Start menu shortcut", "System requirements", ".NET 8 Desktop Runtime is checked automatically. If it is missing, the official Microsoft installer will be started.", "Cancel", "Install", "Ready" }
        };
        Title = text[0];
        HeaderTitle.Text = text[0];
        HeaderSubtitle.Text = text[1];
        PathLabel.Text = text[2];
        BrowseButton.Content = text[3];
        DesktopShortcut.Content = text[4];
        StartMenuShortcut.Content = text[5];
        RequirementsTitle.Text = text[6];
        RequirementText.Text = text[7];
        CancelButton.Content = text[8];
        if (InstallButton.Content?.ToString() != "Finish") InstallButton.Content = text[9];
        if (StatusText.Text == "Ready" || StatusText.Text == "Hazır" || StatusText.Text == "Bereit" || StatusText.Text == "Prêt" || StatusText.Text == "Listo")
            StatusText.Text = text[10];
    }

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
                throw new DirectoryNotFoundException("The installer payload is missing. Download and extract the complete Windows installer package.");

            if (!HasDesktopRuntime())
            {
                StatusText.Text = "Downloading the official .NET 8 Desktop Runtime…";
                var installer = Path.Combine(Path.GetTempPath(), "windowsdesktop-runtime-8-installer.exe");
                var bytes = await Http.GetByteArrayAsync("https://aka.ms/dotnet/8.0/windowsdesktop-runtime-win-x64.exe");
                await File.WriteAllBytesAsync(installer, bytes);
                using var process = Process.Start(new ProcessStartInfo(installer) { UseShellExecute = true, Arguments = "/install /quiet /norestart" })
                    ?? throw new InvalidOperationException("Could not start the .NET runtime installer.");
                await process.WaitForExitAsync();
                if (process.ExitCode != 0 && process.ExitCode != 3010)
                    throw new InvalidOperationException("The .NET runtime installer failed. Exit code: " + process.ExitCode);
                if (!HasDesktopRuntime())
                    throw new InvalidOperationException("The .NET 8 Desktop Runtime was not detected after installation. Restart Windows if requested, then run Setup again.");
            }

            var destination = Path.GetFullPath(InstallPath.Text.Trim());
            if (destination.Length < 8 || destination == Path.GetPathRoot(destination))
                throw new InvalidOperationException("Choose a valid application installation folder.");

            StatusText.Text = "Installing MetaForge…";
            Directory.CreateDirectory(destination);
            CopyDirectory(payload, destination);
            var setupExe = Environment.ProcessPath ?? throw new InvalidOperationException("Could not locate the installer executable.");
            var uninstaller = Path.Combine(destination, "MetaForgeUninstall.exe");
            File.Copy(setupExe, uninstaller, true);
            var appExe = Path.Combine(destination, "MetaForge.exe");

            if (DesktopShortcut.IsChecked == true)
                CreateShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "MetaForge.lnk"), appExe);
            if (StartMenuShortcut.IsChecked == true)
            {
                var menu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "MetaForge");
                Directory.CreateDirectory(menu);
                CreateShortcut(Path.Combine(menu, "MetaForge.lnk"), appExe);
                CreateShortcut(Path.Combine(menu, "Uninstall MetaForge.lnk"), uninstaller, "/uninstall");
            }

            SaveLanguageSetting(LanguageCode(LanguageSelector.SelectedIndex));
            RegisterInstalledApp(destination, uninstaller);
            InstallProgress.Value = 100;
            StatusText.Text = "Installation completed.";
            InstallButton.Content = "Finish";
            InstallButton.IsEnabled = true;
            InstallButton.Click -= Install_Click;
            InstallButton.Click += (_, _) => Close();
            MessageBox.Show("MetaForge was installed successfully. You can uninstall it from Windows Settings > Apps > Installed apps.", "MetaForge Setup", MessageBoxButton.OK, MessageBoxImage.Information);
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
        try
        {
            using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = root.OpenSubKey(@"SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App");
            return key?.GetValueNames().Any(name => Version.TryParse(name, out var version) && version.Major == 8) == true;
        }
        catch { return false; }
    }

    private static void RegisterInstalledApp(string installPath, string uninstaller)
    {
        using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = root.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\MetaForge", true)
            ?? throw new InvalidOperationException("Could not register MetaForge in Windows Installed apps.");
        key.SetValue("DisplayName", "MetaForge");
        key.SetValue("DisplayVersion", "2.0.0");
        key.SetValue("Publisher", "MetaForge");
        key.SetValue("InstallLocation", installPath);
        key.SetValue("DisplayIcon", Path.Combine(installPath, "MetaForge.exe"));
        key.SetValue("UninstallString", $"\"{uninstaller}\" /uninstall");
        key.SetValue("QuietUninstallString", $"\"{uninstaller}\" /uninstall /quiet");
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        key.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
    }

    private static void SaveLanguageSetting(string language)
    {
        var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MetaForge");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "settings.json");
        Dictionary<string, string> settings = File.Exists(path)
            ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? new()
            : new();
        settings["language"] = language;
        File.WriteAllText(path, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
    }

    private static string LanguageCode(int index) => index switch { 1 => "tr", 2 => "de", 3 => "fr", 4 => "es", _ => "en" };

    private static void CopyDirectory(string source, string destination)
    {
        foreach (var file in Directory.GetFiles(source)) File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
        foreach (var dir in Directory.GetDirectories(source)) CopyDirectory(dir, Path.Combine(destination, Path.GetFileName(dir)));
    }

    private static void CreateShortcut(string shortcutPath, string targetPath, string arguments = "")
    {
        var shellType = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("Windows Script Host is unavailable.");
        dynamic shell = Activator.CreateInstance(shellType)!;
        dynamic shortcut = shell.CreateShortcut(shortcutPath);
        shortcut.TargetPath = targetPath;
        shortcut.Arguments = arguments;
        shortcut.WorkingDirectory = Path.GetDirectoryName(targetPath);
        shortcut.Description = "MetaForge metadata editor";
        shortcut.Save();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}