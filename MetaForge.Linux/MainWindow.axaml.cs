using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Interactivity;
using MetaForge;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace MetaForge.Linux;

public partial class MainWindow : Window
{
    private readonly Dictionary<string, TextBox> _editors = new(StringComparer.Ordinal);
    private readonly List<(TextBox Key, TextBox Value)> _customEditors = new();
    private string? _currentPath;
    private bool _standardEditable;

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void OpenFile_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            Console.WriteLine("FILE_PICKER_OPEN");
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Open a file",
                AllowMultiple = false
            });

            Console.WriteLine($"FILE_PICKER_RESULT count={files.Count}");
            var selectedFile = files.FirstOrDefault();
            if (selectedFile is null)
            {
                Console.WriteLine("FILE_PICKER_CANCELLED");
                SetStatus("No file selected.", false);
                return;
            }

            // Portal-backed GTK selections should normally expose a local file URI.
            // Keep the URI fallback explicit so failures are visible in CI logs.
            var path = selectedFile.TryGetLocalPath();
            if (string.IsNullOrWhiteSpace(path) && selectedFile.Path.IsFile)
                path = selectedFile.Path.LocalPath;

            Console.WriteLine($"FILE_PICKER_SELECTED uri={selectedFile.Path} localPath={path ?? "<null>"}");
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                SetStatus("The selected item is not an accessible local file.", true);
                Console.Error.WriteLine($"FILE_LOAD_ERROR invalid-local-path path={path ?? "<null>"}");
                return;
            }

            LoadSelectedFile(path);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"FILE_LOAD_ERROR {ex}");
            SetStatus($"Could not open file: {ex.Message}", true);
        }
    }

    private void LoadSelectedFile(string path)
    {
        try
        {
            var fullPath = Path.GetFullPath(path);
            if (!File.Exists(fullPath))
                throw new FileNotFoundException("Selected file does not exist.", fullPath);

            // Load metadata before publishing the selected-file state to the UI.
            LoadStandardMetadata(fullPath);
            LoadCustomMetadata(fullPath);
            _currentPath = fullPath;
            FileNameText.Text = Path.GetFileName(fullPath);
            FormatText.Text = Path.GetExtension(fullPath).TrimStart('.').ToUpperInvariant();
            SaveButton.IsEnabled = _standardEditable;
            SetStatus("File loaded.", false);
            Console.WriteLine($"FILE_LOAD_SUCCESS path={fullPath} size={new FileInfo(fullPath).Length} standardEditable={_standardEditable} customFields={_customEditors.Count}");
        }
        catch (Exception ex)
        {
            _currentPath = null;
            FileNameText.Text = "No file selected";
            FormatText.Text = "Waiting for a file";
            SaveButton.IsEnabled = false;
            Console.Error.WriteLine($"FILE_LOAD_ERROR path={path} exception={ex}");
            SetStatus($"Could not read metadata: {ex.Message}", true);
        }
    }

    private void LoadStandardMetadata(string path)
    {
        _editors.Clear();
        MetadataFields.Children.Clear();
        _standardEditable = false;
        Dictionary<string, string> metadata = new(StringComparer.Ordinal);

        if (EmbeddedMetadataService.IsImage(path))
        {
            metadata = EmbeddedMetadataService.ReadImage(path);
            _standardEditable = true;
        }
        else if (EmbeddedMetadataService.IsPdf(path))
        {
            metadata = EmbeddedMetadataService.ReadPdf(path);
            metadata["XMP packet"] = "";
            _standardEditable = true;
        }
        else if (IsTagSupported(Path.GetExtension(path)))
        {
            using var tagFile = TagLib.File.Create(path);
            var tag = tagFile.Tag;
            metadata["Title"] = tag.Title ?? "";
            metadata["Artist"] = tag.FirstPerformer ?? "";
            metadata["Album"] = tag.Album ?? "";
            metadata["Comment"] = tag.Comment ?? "";
            metadata["Year"] = tag.Year == 0 ? "" : tag.Year.ToString();
            metadata["Genre"] = tag.FirstGenre ?? "";
            metadata["Track"] = tag.Track == 0 ? "" : tag.Track.ToString();
            _standardEditable = true;
        }

        foreach (var item in metadata)
        {
            var field = new StackPanel { Spacing = 6 };
            field.Children.Add(new TextBlock
            {
                Text = item.Key,
                FontWeight = FontWeight.SemiBold,
                Foreground = new SolidColorBrush(Color.Parse("#DCE6F7"))
            });

            var isLongText = item.Key.Contains("XMP", StringComparison.OrdinalIgnoreCase);
            var editor = new TextBox
            {
                Text = item.Value,
                AcceptsReturn = isLongText,
                TextWrapping = TextWrapping.Wrap,
                MinHeight = isLongText ? 120 : 38,
                Watermark = $"Enter {item.Key}"
            };

            field.Children.Add(editor);
            MetadataFields.Children.Add(field);
            _editors[item.Key] = editor;
        }

        if (_editors.Count == 0)
        {
            MetadataFields.Children.Add(new TextBlock
            {
                Text = "No standard metadata editor is available for this format. You can still save companion custom fields in the Custom metadata tab.",
                Foreground = new SolidColorBrush(Color.Parse("#9AA8C2")),
                TextWrapping = TextWrapping.Wrap
            });
        }
    }

    private static bool IsTagSupported(string extension) =>
        new[] { ".mp3", ".flac", ".ogg", ".oga", ".opus", ".wma", ".m4a", ".mp4", ".wav", ".aiff", ".aif" }
            .Contains(extension, StringComparer.OrdinalIgnoreCase);

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_currentPath) || !_standardEditable)
            return;

        try
        {
            var values = _editors.ToDictionary(
                item => item.Key,
                item => item.Value.Text ?? string.Empty,
                StringComparer.OrdinalIgnoreCase);

            if (EmbeddedMetadataService.IsImage(_currentPath))
            {
                EmbeddedMetadataService.WriteImage(_currentPath, values);
            }
            else if (EmbeddedMetadataService.IsPdf(_currentPath))
            {
                EmbeddedMetadataService.WritePdf(_currentPath, values);
            }
            else if (IsTagSupported(Path.GetExtension(_currentPath)))
            {
                CreateBackup(_currentPath);
                using var tagFile = TagLib.File.Create(_currentPath);
                foreach (var field in values)
                {
                    var value = field.Value.Trim();
                    switch (field.Key)
                    {
                        case "Title": tagFile.Tag.Title = value; break;
                        case "Artist": tagFile.Tag.Performers = SplitValues(value); break;
                        case "Album": tagFile.Tag.Album = value; break;
                        case "Comment": tagFile.Tag.Comment = value; break;
                        case "Year": tagFile.Tag.Year = uint.TryParse(value, out var year) ? year : 0; break;
                        case "Genre": tagFile.Tag.Genres = SplitValues(value); break;
                        case "Track": tagFile.Tag.Track = uint.TryParse(value, out var track) ? track : 0; break;
                    }
                }
                tagFile.Save();
            }

            SetStatus("Standard metadata saved. A timestamped backup was created beside the original file.", false);
        }
        catch (Exception ex)
        {
            SetStatus($"Could not save metadata: {ex.Message}", true);
        }
    }

    private static string[] SplitValues(string value) => string.IsNullOrWhiteSpace(value)
        ? Array.Empty<string>()
        : value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private void LoadCustomMetadata(string path)
    {
        CustomFields.Children.Clear();
        _customEditors.Clear();
        var sidecar = SidecarPath(path);
        if (!File.Exists(sidecar))
            return;

        var values = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(sidecar))
                     ?? new Dictionary<string, string>();

        foreach (var pair in values.OrderBy(item => item.Key, StringComparer.OrdinalIgnoreCase))
            AddCustomEditor(pair.Key, pair.Value);
    }

    private void AddCustom_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_currentPath))
        {
            SetStatus("Select a file first.", true);
            return;
        }

        AddCustomEditor("NewField", "");
        SetStatus("New custom field added.", false);
    }

    private void AddCustomEditor(string key, string value)
    {
        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitions("2*,3*,Auto"),
            ColumnSpacing = 8
        };
        var keyEditor = new TextBox { Text = key, Watermark = "Field name" };
        var valueEditor = new TextBox { Text = value, Watermark = "Field value" };
        var remove = new Button { Content = "Remove", Padding = new Avalonia.Thickness(10, 6) };
        var editor = (Key: keyEditor, Value: valueEditor);
        remove.Click += (_, _) =>
        {
            CustomFields.Children.Remove(row);
            _customEditors.Remove(editor);
        };
        Grid.SetColumn(valueEditor, 1);
        Grid.SetColumn(remove, 2);
        row.Children.Add(keyEditor);
        row.Children.Add(valueEditor);
        row.Children.Add(remove);
        CustomFields.Children.Add(row);
        _customEditors.Add(editor);
    }

    private void SaveCustom_Click(object? sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_currentPath))
        {
            SetStatus("Select a file first.", true);
            return;
        }

        try
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var editor in _customEditors)
            {
                var key = editor.Key.Text?.Trim() ?? "";
                if (key.Length == 0)
                    throw new InvalidOperationException("Custom field names cannot be empty.");
                if (!values.TryAdd(key, editor.Value.Text ?? ""))
                    throw new InvalidOperationException($"Duplicate custom field: {key}");
            }

            var json = JsonSerializer.Serialize(values, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SidecarPath(_currentPath), json, new UTF8Encoding(false));
            SetStatus("Custom metadata saved to the companion JSON file.", false);
        }
        catch (Exception ex)
        {
            SetStatus($"Could not save custom metadata: {ex.Message}", true);
        }
    }

    private static string SidecarPath(string filePath) => filePath + ".metaforge.json";

    private static void CreateBackup(string path)
    {
        var backup = path + ".metaforge-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        File.Copy(path, backup, false);
    }

    private void SetStatus(string message, bool isError)
    {
        StatusText.Text = message;
        StatusText.Foreground = new SolidColorBrush(
            Color.Parse(isError ? "#FF9A9A" : "#9AA8C2"));
        Console.WriteLine($"APP_STATUS {(isError ? "ERROR" : "INFO")}: {message}");
    }
}
