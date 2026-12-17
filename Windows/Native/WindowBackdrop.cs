using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace MetaForge.Windows.Native;

/// <summary>
/// Uses the documented DWM system backdrop on supported Windows 11 builds.
/// Windows 10 and unsupported systems retain the normal themed surface.
/// </summary>
public static class WindowBackdrop
{
    private const int DwmwaWindowCornerPreference = 33;
    private const int DwmwaSystemBackdropType = 38;
    private const int DwmwaUseImmersiveDarkMode = 20;
    private const int DwmwaUseImmersiveDarkModeLegacy = 19;
    private const int DwmSystemBackdropMainWindow = 2;
    private const int DwmWindowCornerRound = 2;

    public static void Apply(Window window, Func<bool> isDarkMode, Func<bool> highContrast)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.SourceInitialized += (_, _) => UpdateTheme(window, isDarkMode(), highContrast());
    }

    public static void UpdateTheme(Window window, bool dark, bool highContrast)
    {
        if (!OperatingSystem.IsWindows()) return;
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;

        var version = new OsVersionInfo { Size = Marshal.SizeOf<OsVersionInfo>() };
        if (RtlGetVersion(ref version) != 0) return;

        try
        {
            var darkValue = dark ? 1 : 0;
            if (version.Build >= 17763)
            {
                _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkMode, ref darkValue, sizeof(int));
                _ = DwmSetWindowAttribute(hwnd, DwmwaUseImmersiveDarkModeLegacy, ref darkValue, sizeof(int));
            }

            if (version.Major == 10 && version.Build >= 22621 && !highContrast)
            {
                var corner = DwmWindowCornerRound;
                _ = DwmSetWindowAttribute(hwnd, DwmwaWindowCornerPreference, ref corner, sizeof(int));
                var backdrop = DwmSystemBackdropMainWindow;
                var result = DwmSetWindowAttribute(hwnd, DwmwaSystemBackdropType, ref backdrop, sizeof(int));
                if (result == 0)
                {
                    window.Background = Brushes.Transparent;
                    return;
                }
            }

            window.SetResourceReference(Window.BackgroundProperty, "PageBackgroundBrush");
        }
        catch (DllNotFoundException)
        {
            window.SetResourceReference(Window.BackgroundProperty, "PageBackgroundBrush");
        }
        catch (EntryPointNotFoundException)
        {
            window.SetResourceReference(Window.BackgroundProperty, "PageBackgroundBrush");
        }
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
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);
}