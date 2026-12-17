using System.Windows.Controls;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace MetaForge.Windows.Preferences;

public static class ThemeService
{
    private sealed class FontSizeHolder
    {
        public double Value { get; }
        public FontSizeHolder(double value) => Value = value;
    }

    private static readonly ConditionalWeakTable<FrameworkElement, FontSizeHolder> BaseFontSizes = new();

    public static void Apply(Window window, string mode, bool highContrast, bool largeText)
    {
        var dark = IsDarkMode(mode);
        var palette = highContrast
            ? new[] { Colors.Black, Colors.Black, Colors.White, Colors.White, Colors.Yellow, Colors.Yellow, Colors.Black, Colors.Black, Colors.Black, Colors.White, Colors.Black, Colors.Yellow, Colors.Black, Colors.Yellow }
            : dark
                ? new[] { Color.FromRgb(25,29,37), Color.FromRgb(34,40,51), Color.FromRgb(238,242,248), Color.FromRgb(172,183,199), Color.FromRgb(57,66,82), Color.FromRgb(43,50,63), Color.FromRgb(38,46,59), Color.FromRgb(42,51,65), Color.FromRgb(20,29,43), Color.FromRgb(220,229,244), Color.FromRgb(45,67,95), Color.FromRgb(139,203,255), Color.FromRgb(36,65,51), Color.FromRgb(115,225,164) }
                : new[] { Color.FromRgb(244,246,250), Colors.White, Color.FromRgb(23,32,51), Color.FromRgb(101,112,135), Color.FromRgb(227,232,240), Color.FromRgb(247,249,252), Color.FromRgb(234,240,248), Color.FromRgb(247,249,252), Color.FromRgb(20,34,56), Color.FromRgb(220,229,244), Color.FromRgb(26,115,232), Color.FromRgb(26,115,232), Color.FromRgb(226,245,234), Color.FromRgb(24,117,69) };

        var keys = new[] { "PageBackgroundBrush","SurfaceBrush","PrimaryTextBrush","SecondaryTextBrush","BorderBrushSoft","InputBrush","HeaderBrush","DropZoneBrush","NavBackgroundBrush","NavForegroundBrush","AccentBrush","AccentBrush","StatusBrush","StatusTextBrush" };
        for (var i = 0; i < keys.Length; i++)
            window.Resources[keys[i]] = new SolidColorBrush(palette[i]);

        ScaleText(window, largeText ? 1.15 : 1.0);
    }

    public static bool IsDarkMode(string mode) => mode == "dark" || (mode == "system" && IsSystemDark());

    private static bool IsSystemDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return Convert.ToInt32(key?.GetValue("AppsUseLightTheme", 1)) == 0;
        }
        catch { return false; }
    }

    private static void ScaleText(DependencyObject root, double scale)
    {
        if (root is FrameworkElement element)
        {
            if (element is Control control && control.FontSize > 0)
            {
                var baseline = BaseFontSizes.GetValue(element, _ => new FontSizeHolder(control.FontSize)).Value;
                control.FontSize = Math.Min(baseline * scale, 28);
            }
            else if (element is TextBlock text && text.FontSize > 0)
            {
                var baseline = BaseFontSizes.GetValue(element, _ => new FontSizeHolder(text.FontSize)).Value;
                text.FontSize = Math.Min(baseline * scale, 34);
            }
        }

        if (root is Panel panel)
            foreach (UIElement child in panel.Children) ScaleText(child, scale);
        else if (root is ContentControl content && content.Content is DependencyObject contentChild)
            ScaleText(contentChild, scale);
        else if (root is Decorator decorator && decorator.Child is not null)
            ScaleText(decorator.Child, scale);
        else if (root is ItemsControl items)
            foreach (var item in items.Items)
                if (item is DependencyObject itemChild) ScaleText(itemChild, scale);
    }
}