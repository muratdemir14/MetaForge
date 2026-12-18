using System.Threading.Tasks;
using System.Threading;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System;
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

    public static Task<BatchResult> ApplyFieldAsync(
        IReadOnlyList<string> files, string key, string value,
        IProgress<BatchProgress> progress, CancellationToken cancellationToken) =>
        ApplyFieldsAsync(files, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) { [key] = value }, progress, cancellationToken);

    public static Task<BatchResult> ApplyTemplateAsync(
        IReadOnlyList<string> files, MetadataTemplate template,
        IProgress<BatchProgress> progress, CancellationToken cancellationToken) =>
        ApplyFieldsAsync(files, template.Fields, progress, cancellationToken);

    public static async Task<BatchResult> ApplyFieldsAsync(
        IReadOnlyList<string> files, IReadOnlyDictionary<string, string> fields,
        IProgress<BatchProgress> progress, CancellationToken cancellationToken)
    {
        if (files.Count == 0) return new BatchResult(0, 0, false);
        if (fields.Count == 0) throw new ArgumentException("At least one metadata field is required.", nameof(fields));
        if (fields.Keys.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Metadata field names cannot be empty.", nameof(fields));

        return await Task.Run(() =>
        {
            var completed = 0;
            var failed = 0;
            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string? temporary = null;
                try
                {
                    if (!File.Exists(file)) throw new FileNotFoundException("The selected file no longer exists.", file);
                    var path = Sidecar(file);
                    var values = File.Exists(path)
                        ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? new(StringComparer.OrdinalIgnoreCase)
                        : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var pair in fields) values[pair.Key.Trim()] = pair.Value ?? "";

                    MetadataHistoryService.CreateSnapshot(file);
                    temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    File.WriteAllText(temporary, JsonSerializer.Serialize(values, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
                    File.Move(temporary, path, true);
                    temporary = null;
                    completed++;
                }
                catch (OperationCanceledException) { throw; }
                catch { failed++; }
                finally
                {
                    if (temporary is not null)
                    {
                        try { File.Delete(temporary); } catch { }
                    }
                }
                progress.Report(new(completed + failed, files.Count, failed));
            }
            return new BatchResult(completed, failed, false);
        }, cancellationToken);
    }
}