using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using MetaForge;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace MetaForge.Linux;

public partial class MainWindow : Window
{
    private readonly Dictionary<string, TextBox> _editors = new(StringComparer.Ordinal);
    private string? _currentPath;

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void OpenFile_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open a file",
            AllowMultiple = false,
            FileTypeFilter =
            [
                new FilePickerFileType("Supported files")
                {
                    Patterns = ["*.jpg", "*.jpeg", "*.png", "*.tif", "*.tiff", "*.pdf"]
                }
            ]
        });

        var path = files.FirstOrDefault()?.TryGetLocalPath();
        if (string.IsNullOrWhiteSpace(path))
            return;

        try
        {
            Dictionary<string, string> metadata;
            if (EmbeddedMetadataService.IsImage(path))
            {
                metadata = EmbeddedMetadataService.ReadImage(path);
                FormatText.Text = "IMAGE";
            }
            else if (EmbeddedMetadataService.IsPdf(path))
            {
                metadata = EmbeddedMetadataService.ReadPdf(path);
                FormatText.Text = "PDF";
            }
            else
            {
                SetStatus("This file format is not supported.", true);
                return;
            }

            _currentPath = path;
            FileNameText.Text = Path.GetFileName(path);
            BuildEditors(metadata);
            SaveButton.IsEnabled = true;
            SetStatus($"Loaded {metadata.Count} metadata fields.", false);
        }
        catch (Exception ex)
        {
            SetStatus($"Could not read metadata: {ex.Message}", true);
        }
    }

    private void BuildEditors(IReadOnlyDictionary<string, string> metadata)
    {
        MetadataFields.Children.Clear();
        _editors.Clear();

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
                Text = "No supported embedded metadata was found in this file.",
                Foreground = new SolidColorBrush(Color.Parse("#9AA8C2")),
                TextWrapping = TextWrapping.Wrap
            });
        }
    }

    private void Save_Click(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_currentPath))
            return;

        try
        {
            var values = _editors.ToDictionary(
                item => item.Key,
                item => item.Value.Text ?? string.Empty,
                StringComparer.Ordinal);

            if (EmbeddedMetadataService.IsImage(_currentPath))
                EmbeddedMetadataService.WriteImage(_currentPath, values);
            else if (EmbeddedMetadataService.IsPdf(_currentPath))
                EmbeddedMetadataService.WritePdf(_currentPath, values);

            SetStatus("Metadata saved. A timestamped backup was created beside the original file.", false);
        }
        catch (Exception ex)
        {
            SetStatus($"Could not save metadata: {ex.Message}", true);
        }
    }

    private void SetStatus(string message, bool isError)
    {
        StatusText.Text = message;
        StatusText.Foreground = new SolidColorBrush(
            Color.Parse(isError ? "#FF9A9A" : "#9AA8C2"));
    }
}
