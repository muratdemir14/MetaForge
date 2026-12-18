using System.Linq;
using System.IO;
using System.Collections.Generic;
using System;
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
        if (string.IsNullOrWhiteSpace(entry.OriginalPath))
            throw new InvalidOperationException("The recovery entry does not contain an original file path.");
        if (!File.Exists(entry.SnapshotPath))
            throw new FileNotFoundException("The selected snapshot is no longer available.", entry.SnapshotPath);

        var directory = Path.GetDirectoryName(Path.GetFullPath(entry.OriginalPath))
            ?? throw new InvalidOperationException("The original file folder could not be resolved.");
        Directory.CreateDirectory(directory);

        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        var currentCopy = entry.OriginalPath + ".metaforge-restore-current-" + stamp;
        var fileTemp = entry.OriginalPath + ".restore-" + Guid.NewGuid().ToString("N") + ".tmp";
        var sidecar = Sidecar(entry.OriginalPath);
        var sidecarTemp = sidecar + ".restore-" + Guid.NewGuid().ToString("N") + ".tmp";
        var hadOriginal = File.Exists(entry.OriginalPath);
        var hadSidecar = File.Exists(sidecar);
        var sidecarCurrentCopy = hadSidecar ? sidecar + ".metaforge-restore-current-" + stamp : null;

        try
        {
            if (hadOriginal) File.Copy(entry.OriginalPath, currentCopy, false);
            if (hadSidecar) File.Copy(sidecar, sidecarCurrentCopy!, false);
            File.Copy(entry.SnapshotPath, fileTemp, false);

            var hasSidecarSnapshot = entry.SidecarSnapshotPath is not null && File.Exists(entry.SidecarSnapshotPath);
            if (hasSidecarSnapshot) File.Copy(entry.SidecarSnapshotPath!, sidecarTemp, false);

            File.Move(fileTemp, entry.OriginalPath, true);
            if (hasSidecarSnapshot)
                File.Move(sidecarTemp, sidecar, true);
            else if (File.Exists(sidecar))
                File.Delete(sidecar);
        }
        catch
        {
            if (hadOriginal && File.Exists(currentCopy))
            {
                var rollback = entry.OriginalPath + ".rollback-" + Guid.NewGuid().ToString("N") + ".tmp";
                File.Copy(currentCopy, rollback, true);
                File.Move(rollback, entry.OriginalPath, true);
            }
            if (hadSidecar && sidecarCurrentCopy is not null && File.Exists(sidecarCurrentCopy))
            {
                var sidecarRollback = sidecar + ".rollback-" + Guid.NewGuid().ToString("N") + ".tmp";
                File.Copy(sidecarCurrentCopy, sidecarRollback, true);
                File.Move(sidecarRollback, sidecar, true);
            }
            else if (!hadSidecar && File.Exists(sidecar)) File.Delete(sidecar);
            throw;
        }
        finally
        {
            if (File.Exists(fileTemp)) File.Delete(fileTemp);
            if (File.Exists(sidecarTemp)) File.Delete(sidecarTemp);
        }
    }
}