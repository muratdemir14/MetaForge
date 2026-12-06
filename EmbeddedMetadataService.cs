using ImageMagick;
using iText.Kernel.Pdf;
using iText.Kernel.XMP;
using System.IO;
using System.Text;
using System.Xml.Linq;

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
        using var pdf = new PdfDocument(new PdfReader(path));
        var info = pdf.GetDocumentInfo();

        return new Dictionary<string, string>
        {
            ["Title"] = info.GetTitle() ?? "",
            ["Author"] = info.GetAuthor() ?? "",
            ["Subject"] = info.GetSubject() ?? "",
            ["Keywords"] = info.GetKeywords() ?? "",
            ["Creator"] = info.GetCreator() ?? "",
            ["Producer"] = info.GetProducer() ?? ""
        };
    }

    public static void WritePdf(string path, IReadOnlyDictionary<string, string> values)
    {
        var temp = path + ".metaforge-tmp.pdf";
        try
        {
            using (var pdf = new PdfDocument(new PdfReader(path), new PdfWriter(temp)))
            {
                var info = pdf.GetDocumentInfo();
                info.SetTitle(Get(values, "Title"));
                info.SetAuthor(Get(values, "Author"));
                info.SetSubject(Get(values, "Subject"));
                info.SetKeywords(Get(values, "Keywords"));
                info.SetCreator(Get(values, "Creator"));

                var xmp = BuildXmp(values);
                pdf.SetXmpMetadata(XMPMetaFactory.ParseFromBuffer(Encoding.UTF8.GetBytes(xmp)));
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

    private static string BuildXmp(IReadOnlyDictionary<string, string> values)
    {
        XNamespace x = "adobe:ns:meta/";
        XNamespace rdf = "http://www.w3.org/1999/02/22-rdf-syntax-ns#";
        XNamespace dc = "http://purl.org/dc/elements/1.1/";
        XNamespace pdf = "http://ns.adobe.com/pdf/3.0/";

        var desc = new XElement(rdf + "Description",
            new XAttribute(XNamespace.Xmlns + "dc", dc),
            new XAttribute(XNamespace.Xmlns + "pdf", pdf));

        AddText(desc, dc + "title", Get(values, "Title"));
        AddText(desc, dc + "creator", Get(values, "Author"));
        AddText(desc, dc + "description", Get(values, "Subject"));
        AddText(desc, pdf + "Keywords", Get(values, "Keywords"));
        AddText(desc, pdf + "Producer", Get(values, "Producer"));

        return new XDocument(
            new XElement(x + "xmpmeta",
                new XAttribute(XNamespace.Xmlns + "x", x),
                new XElement(rdf + "RDF", desc)))
            .ToString(SaveOptions.DisableFormatting);
    }

    private static void AddText(XElement parent, XName name, string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            parent.Add(new XElement(name, value));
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
