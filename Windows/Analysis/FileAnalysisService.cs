using System.Threading.Tasks;
using System.Threading;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System;
using System.Security.Cryptography;
using System.Text.Json;

namespace MetaForge.Windows.Analysis;

public sealed record FileAnalysis(string Path, string Type, long Size, DateTime Created, DateTime Modified, int CustomFieldCount, int BackupCount);

public static class FileAnalysisService
{
    public static FileAnalysis Inspect(string path)
    {
        var info = new FileInfo(path);
        var sidecar = path + ".metaforge.json";
        var fields = 0;
        if (File.Exists(sidecar))
        {
            try { fields = (JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(sidecar)) ?? new()).Count; } catch { }
        }
        var backups = Directory.EnumerateFiles(info.DirectoryName!, info.Name + ".metaforge-backup-*").Count()
            + MetaForge.Windows.History.MetadataHistoryService.GetHistory(path).Count;
        return new(path, string.IsNullOrWhiteSpace(info.Extension) ? "Unknown" : info.Extension.TrimStart('.').ToUpperInvariant(), info.Length, info.CreationTime, info.LastWriteTime, fields, backups);
    }

    public static async Task<string> CalculateSha256Async(string path, CancellationToken cancellationToken = default)
    {
        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, FileOptions.Asynchronous | FileOptions.SequentialScan);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexString(hash);
    }
}