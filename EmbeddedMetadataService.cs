using Aspose.Pdf;
using ImageMagick;
using System.IO;
using System.Text;

namespace MetaForge;

public static class EmbeddedMetadataService
{
    public static bool IsImage(string path) =>
        new[] { ".jpg", ".jpeg", ".tif", ".tiff", ".png" }
            .Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);

    public static bool IsPdf(string path) =>
        Path.GetExtension(path).Equals(".pdf", StringComparison.OrdinalIgnoreCase);

    public static Dictionary<string, string> ReadImage(string path)
    {
        using var image = new MagickImage(path);
        var result = new Dictionary<string, string>();

        var exif = image.GetExifProfile();
        if (exif is not null)
        {
            Add(result, "Title / Description (EXIF)", exif.GetValue(ExifTag.ImageDescription)?.Value);
            Add(result, "Artist (EXIF)", exif.GetValue(ExifTag.Artist)?.Value);
            Add(result, "Copyright (EXIF)", exif.GetValue(ExifTag.Copyright)?.Value);
            Add(result, "DateTime (EXIF)", exif.GetValue(ExifTag.DateTime)?.Value);
        }

        var xmp = image.GetXmpProfile();
        if (xmp is not null)
            result["XMP packet"] = Encoding.UTF8.GetString(xmp.ToByteArray());

        return result;
    }

    public static void WriteImage(string path, IReadOnlyDictionary<string, string> values)
    {
        var temp = path + ".metaforge-tmp" + Path.GetExtension(path);
        try
        {
            using var image = new MagickImage(path);
            IExifProfile profile = image.GetExifProfile() ?? new ExifProfile();

            SetExif<string>(profile, ExifTag.ImageDescription, Get(values, "Title / Description (EXIF)"));
            SetExif<string>(profile, ExifTag.Artist, Get(values, "Artist (EXIF)"));
            SetExif<string>(profile, ExifTag.Copyright, Get(values, "Copyright (EXIF)"));
            SetExif<string>(profile, ExifTag.DateTime, Get(values, "DateTime (EXIF)"));
            image.SetProfile(profile);

            var xmp = Get(values, "XMP packet");
            if (!string.IsNullOrWhiteSpace(xmp))
                image.SetProfile(new XmpProfile(Encoding.UTF8.GetBytes(xmp)));

            image.Write(temp);

            var backup = path + ".metaforge-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            File.Copy(path, backup, false);
            File.Move(temp, path, true);
        }
        finally
        {
            if (File.Exists(temp))
                File.Delete(temp);
        }
    }

    public static Dictionary<string, string> ReadPdf(string path)
    {
        using var pdf = Document.Open(path);
        var info = pdf.Info;

        return new Dictionary<string, string>
        {
            ["Title"] = info.Title ?? "",
            ["Author"] = info.Author ?? "",
            ["Subject"] = info.Subject ?? "",
            ["Keywords"] = info.Keywords ?? "",
            ["Creator"] = info.Creator ?? "",
            ["Producer"] = info.Producer ?? ""
        };
    }

    public static void WritePdf(string path, IReadOnlyDictionary<string, string> values)
    {
        var temp = path + ".metaforge-tmp.pdf";
        try
        {
            using (var pdf = Document.Open(path))
            {
                var info = pdf.Info;
                info.Title = Get(values, "Title");
                info.Author = Get(values, "Author");
                info.Subject = Get(values, "Subject");
                info.Keywords = Get(values, "Keywords");
                info.Creator = Get(values, "Creator");

                // Update the fields MetaForge previously wrote while preserving
                // unrelated XMP properties already present in the document.
                var metadata = pdf.GetOrCreateMetadata();
                SetXmp(metadata, "dc:title", Get(values, "Title"));
                SetXmp(metadata, "dc:creator", Get(values, "Author"));
                SetXmp(metadata, "dc:description", Get(values, "Subject"));
                SetXmp(metadata, "pdf:Keywords", Get(values, "Keywords"));
                SetXmp(metadata, "pdf:Producer", Get(values, "Producer"));

                pdf.Save(temp);
            }

            var backup = path + ".metaforge-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
            File.Copy(path, backup, false);
            File.Move(temp, path, true);
        }
        finally
        {
            if (File.Exists(temp))
                File.Delete(temp);
        }
    }

    private static void SetXmp(Metadata metadata, string key, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            metadata.Remove(key);
        else
            metadata.Add(key, new XmpValue(value));
    }

    private static void Add(Dictionary<string, string> dict, string key, string? value)
    {
        if (!string.IsNullOrEmpty(value))
            dict[key] = value;
    }

    private static string Get(IReadOnlyDictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var value) ? value : "";

    private static void SetExif<T>(IExifProfile profile, ExifTag<T> tag, T value)
    {
        if (value is string text && !string.IsNullOrWhiteSpace(text))
            profile.SetValue(tag, value);
    }
}
