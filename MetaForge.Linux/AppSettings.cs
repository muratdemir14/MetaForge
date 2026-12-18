using System.Text.Json;
namespace MetaForge.Linux;
public sealed class AppSettings
{
    public string Language { get; set; } = "en";
    public string Theme { get; set; } = "system";
    public bool HighContrast { get; set; }
    public bool LargeText { get; set; }
    private static string PathName => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MetaForge", "settings.json");
    public static AppSettings Load() { try { if (File.Exists(PathName)) return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(PathName)) ?? new(); } catch { } return new(); }
    public void Save() { Directory.CreateDirectory(Path.GetDirectoryName(PathName)!); File.WriteAllText(PathName, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true })); }
}