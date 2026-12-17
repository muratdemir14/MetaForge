using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace MetaForgeSetup;

internal static class UninstallService
{
    private const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\MetaForge";

    public static void Run(bool quiet)
    {
        try
        {
            string installPath;
            using (var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
            using (var key = root.OpenSubKey(UninstallKey))
                installPath = key?.GetValue("InstallLocation") as string ?? "";

            installPath = Path.GetFullPath(installPath);
            if (installPath.Length < 8 || !File.Exists(Path.Combine(installPath, "MetaForge.exe")))
                throw new InvalidOperationException("The registered MetaForge installation folder could not be verified. No files were removed.");

            bool keepData = true;
            if (!quiet)
            {
                var answer = MessageBox.Show(
                    "Remove MetaForge?\n\nYes: remove the application and keep local settings/data.\nNo: remove the application and local settings/data.\nCancel: stop uninstalling.",
                    "Uninstall MetaForge", MessageBoxButton.YesNoCancel, MessageBoxImage.Question, MessageBoxResult.Yes);
                if (answer == MessageBoxResult.Cancel) return;
                keepData = answer == MessageBoxResult.Yes;
            }

            using (var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                root.DeleteSubKeyTree(UninstallKey, false);

            var desktop = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "MetaForge.lnk");
            TryDeleteFile(desktop);
            var menu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "MetaForge");
            if (Directory.Exists(menu)) Directory.Delete(menu, true);

            if (!keepData)
            {
                var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MetaForge");
                if (Directory.Exists(data)) Directory.Delete(data, true);
            }

            ScheduleInstallFolderRemoval(installPath);
            if (!quiet)
                MessageBox.Show("MetaForge has been uninstalled. Original documents and media files were not touched.", "MetaForge", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            if (!quiet) MessageBox.Show(ex.Message, "MetaForge Uninstaller", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static void ScheduleInstallFolderRemoval(string installPath)
    {
        var script = Path.Combine(Path.GetTempPath(), "metaforge-uninstall-" + Guid.NewGuid().ToString("N") + ".cmd");
        var escaped = installPath.Replace("%", "%%").Replace("\"", "\"\"");
        File.WriteAllText(script,
            "@echo off\r\n" +
            "for /l %%i in (1,1,25) do (\r\n" +
            $"  rmdir /s /q \"{escaped}\" 2>nul\r\n" +
            $"  if not exist \"{escaped}\" goto done\r\n" +
            "  timeout /t 1 /nobreak >nul\r\n" +
            ")\r\n" +
            ":done\r\n" +
            "del \"%~f0\"\r\n");
        Process.Start(new ProcessStartInfo("cmd.exe", $"/c \"\"{script}\"\"")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        });
    }

    private static void TryDeleteFile(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { }
    }
}