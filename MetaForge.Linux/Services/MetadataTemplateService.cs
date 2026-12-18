using System.Linq;
using System.IO;
using System.Collections.Generic;
using System;
using System.Text.Json;
namespace MetaForge.Windows.Templates;

public sealed class MetadataTemplate
{
    public string Name { get; set; } = "";
    public Dictionary<string, string> Fields { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public static class MetadataTemplateService
{
    private static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MetaForge", "Templates");
    public static IReadOnlyList<MetadataTemplate> LoadAll()
    {
        Directory.CreateDirectory(Root);
        var list = new List<MetadataTemplate>();
        foreach (var file in Directory.EnumerateFiles(Root, "*.json"))
        {
            try { var item = JsonSerializer.Deserialize<MetadataTemplate>(File.ReadAllText(file)); if (item is not null) list.Add(item); } catch { }
        }
        return list.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }
    public static void Save(MetadataTemplate template)
    {
        if (string.IsNullOrWhiteSpace(template.Name)) throw new InvalidOperationException("Enter a template name.");
        Directory.CreateDirectory(Root);
        var safe = string.Concat(template.Name.Trim().Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        File.WriteAllText(Path.Combine(Root, safe + ".json"), JsonSerializer.Serialize(template, new JsonSerializerOptions { WriteIndented = true }));
    }
    public static void Delete(MetadataTemplate template)
    {
        var safe = string.Concat(template.Name.Trim().Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        var path = Path.Combine(Root, safe + ".json");
        if (File.Exists(path)) File.Delete(path);
    }
}