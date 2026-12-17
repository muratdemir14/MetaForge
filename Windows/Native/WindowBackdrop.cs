using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace MetaForge.Windows.Native;

/// <summary>
/// Applies the native Windows 11 Mica system backdrop when the OS supports it.
/// Windows 10 and unsupported Windows 11 builds intentionally retain the app's
/// regular theme instead of relying on undocumented blur behavior.
/// </summary>
public static class WindowBackdrop
{
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaSystemBackdropType = 38;
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaUseImmersiveDarkModeLegacy = 19;
    private const int DwmSystemBackdropMainWindow = 2;
    private const int DwmWindowCornerRound = 2;

    public static void Apply(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.SourceInitialized += (_, _) => ApplyToHandle(new WindowInteropHelper(window).Handle, window);
    }

    private static void ApplyToHandle(IntPtr hwnd, Window window)
    {
        if (hwnd == IntPtr.Zero || !OperatingSystem.IsWindows())
            return;

        var version = new OsVersionInfo { Size = Marshal.SizeOf<OsVersionInfo>() };
        if (RtlGetVersion(ref version) != 0)
            return;

        // Native Mica system backdrop is supported on Windows 11 22H2 (22621)+.
        if (version.Major < 10 || (version.Major == 10 && version.Build < 22621))
            return;

        try
        {
            var dark = IsAppsUseDarkMode();
            var darkValue = dark ? 1 : 0;
            _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode,
                ref darkValue, sizeof(int));
            _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkModeLegacy,
                ref darkValue, sizeof(int));

            var corner = DwmWindowCornerRound;
            _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference,
                ref corner, sizeof(int));

            var backdrop = DwmSystemBackdropMainWindow;
            var result = DwmSetWindowAttribute(hwnd, DwmwaSystemBackdropType,
                ref backdrop, sizeof(int));
            if (result == 0)
                window.Background = Brushes.Transparent;
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }

    private static bool IsAppsUseDarkMode()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return Convert.ToInt32(key?.GetValue("AppsUseLightTheme", 1)) == 0;
        }
        catch { return false; }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct OsVersionInfo
    {
        public int Size;
        public int Major;
        public int Minor;
        public int Build;
        public int PlatformId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string ServicePack;
    }

    [DllImport("ntdll.dll")]
    private static extern int RtlGetVersion(ref OsVersionInfo version);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd, int attribute, ref int value, int valueSize);
}
