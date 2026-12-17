using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace MetaForge.Windows.History;

public sealed class HistoryEntry
{
    public string OriginalPath { get; set; } = "";
    public string SnapshotPath { get; set; } = "";
    public string? SidecarSnapshotPath { get; set; }
    public DateTime CreatedAt { get; set; }
    public string DisplayLabel => $"{CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm:ss}  ·  {Path.GetFileName(OriginalPath)}";
}

public static class MetadataHistoryService
{
    private static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MetaForge", "History");
    private static string Sidecar(string path) => path + ".metaforge.json";
    private static string FolderFor(string path)
    {
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Path.GetFullPath(path)))).ToLowerInvariant();
        return Path.Combine(Root, hash);
    }

    public static HistoryEntry CreateSnapshot(string originalPath)
    {
        if (!File.Exists(originalPath)) throw new FileNotFoundException("The original file was not found.", originalPath);
        var folder = FolderFor(originalPath);
        Directory.CreateDirectory(folder);
        var stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff");
        var snapshot = Path.Combine(folder, stamp + Path.GetExtension(originalPath) + ".snapshot");
        File.Copy(originalPath, snapshot, false);
        string? sidecarSnapshot = null;
        var sidecar = Sidecar(originalPath);
        if (File.Exists(sidecar))
        {
            sidecarSnapshot = Path.Combine(folder, stamp + ".metaforge.json.snapshot");
            File.Copy(sidecar, sidecarSnapshot, false);
        }
        var entry = new HistoryEntry { OriginalPath = Path.GetFullPath(originalPath), SnapshotPath = snapshot, SidecarSnapshotPath = sidecarSnapshot, CreatedAt = DateTime.UtcNow };
        File.WriteAllText(Path.Combine(folder, stamp + ".json"), JsonSerializer.Serialize(entry, new JsonSerializerOptions { WriteIndented = true }));
        return entry;
    }

    public static IReadOnlyList<HistoryEntry> GetHistory(string originalPath)
    {
        var folder = FolderFor(originalPath);
        if (!Directory.Exists(folder)) return Array.Empty<HistoryEntry>();
        var entries = new List<HistoryEntry>();
        foreach (var file in Directory.EnumerateFiles(folder, "*.json"))
        {
            try
            {
                var item = JsonSerializer.Deserialize<HistoryEntry>(File.ReadAllText(file));
                if (item is not null && File.Exists(item.SnapshotPath)) entries.Add(item);
            }
            catch { }
        }
        return entries.OrderByDescending(x => x.CreatedAt).ToArray();
    }

    public static void Restore(HistoryEntry entry)
    {
        if (!File.Exists(entry.SnapshotPath)) throw new FileNotFoundException("The selected snapshot is no longer available.");
        var current = entry.OriginalPath + ".metaforge-restore-current-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        File.Copy(entry.OriginalPath, current, false);
        var temp = entry.OriginalPath + ".metaforge-restore.tmp";
        File.Copy(entry.SnapshotPath, temp, true);
        File.Move(temp, entry.OriginalPath, true);
        var sidecar = Sidecar(entry.OriginalPath);
        if (entry.SidecarSnapshotPath is not null && File.Exists(entry.SidecarSnapshotPath))
        {
            var sidecarTemp = sidecar + ".restore.tmp";
            File.Copy(entry.SidecarSnapshotPath, sidecarTemp, true);
            File.Move(sidecarTemp, sidecar, true);
        }
        else if (File.Exists(sidecar)) File.Delete(sidecar);
    }
}