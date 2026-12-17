using System.Text;
using System.Text.Json;
using MetaForge.Windows.History;
using MetaForge.Windows.Templates;

namespace MetaForge.Windows.Batch;

public sealed record BatchProgress(int Completed, int Total, int Failed);
public sealed record BatchResult(int Completed, int Failed, bool Cancelled);

public static class BatchOperationService
{
    private static string Sidecar(string path) => path + ".metaforge.json";

    public static async Task<BatchResult> ApplyFieldAsync(
        IReadOnlyList<string> files, string key, string value,
        IProgress<BatchProgress> progress, CancellationToken cancellationToken)
    {
        return await Task.Run(() =>
        {
            var completed = 0; var failed = 0;
            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    MetadataHistoryService.CreateSnapshot(file);
                    var path = Sidecar(file);
                    var values = File.Exists(path)
                        ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? new(StringComparer.OrdinalIgnoreCase)
                        : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    values[key] = value;
                    var temp = path + ".tmp";
                    File.WriteAllText(temp, JsonSerializer.Serialize(values, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
                    File.Move(temp, path, true);
                    completed++;
                }
                catch { failed++; }
                progress.Report(new(completed + failed, files.Count, failed));
            }
            return new BatchResult(completed, failed, false);
        }, cancellationToken);
    }

    public static async Task<BatchResult> ApplyTemplateAsync(
        IReadOnlyList<string> files, MetadataTemplate template,
        IProgress<BatchProgress> progress, CancellationToken cancellationToken)
    {
        return await Task.Run(() =>
        {
            var completed = 0; var failed = 0;
            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    MetadataHistoryService.CreateSnapshot(file);
                    var path = Sidecar(file);
                    var values = File.Exists(path)
                        ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? new(StringComparer.OrdinalIgnoreCase)
                        : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var pair in template.Fields) values[pair.Key] = pair.Value;
                    var temp = path + ".tmp";
                    File.WriteAllText(temp, JsonSerializer.Serialize(values, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
                    File.Move(temp, path, true);
                    completed++;
                }
                catch { failed++; }
                progress.Report(new(completed + failed, files.Count, failed));
            }
            return new BatchResult(completed, failed, false);
        }, cancellationToken);
    }
}