using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using TagLib;
using MetaForge.Windows.Native;

namespace MetaForge;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<FileEntry> _files = new();
    private readonly ObservableCollection<MetadataField> _standard = new();
    private readonly ObservableCollection<MetadataField> _custom = new();
    private FileEntry? CurrentFile;
    private bool _loading;

    public MainWindow()
    {
        InitializeComponent();
        WindowBackdrop.Apply(this);
        FilesList.ItemsSource = _files;
        StandardGrid.ItemsSource = _standard;
        CustomGrid.ItemsSource = _custom;
    }

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Select files", Multiselect = true, Filter = "All files (*.*)|*.*" };
        if (dialog.ShowDialog() == true) AddFiles(dialog.FileNames);
    }

    private void AddFiles(IEnumerable<string> paths)
    {
        foreach (var path in paths.Where(System.IO.File.Exists))
            if (!_files.Any(f => string.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase)))
                _files.Add(new FileEntry(path));
        if (FilesList.SelectedIndex < 0 && _files.Count > 0) FilesList.SelectedIndex = 0;
        StatusText.Text = $"{_files.Count} file(s)";
    }

    private void FilesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (FilesList.SelectedItem is not FileEntry entry) return;
        CurrentFile = entry;
        LoadSelectedFile();
    }

    private void LoadSelectedFile()
    {
        if (CurrentFile is null) return;
        _loading = true;
        try
        {
            _standard.Clear();
            _custom.Clear();
            var info = new FileInfo(CurrentFile.Path);
            FileInfoText.Text = $"{info.Name} · {FormatSize(info.Length)} · {info.Extension.ToUpperInvariant()}";
            if (EmbeddedMetadataService.IsImage(CurrentFile.Path))
            {
                foreach (var pair in EmbeddedMetadataService.ReadImage(CurrentFile.Path)) _standard.Add(new(pair.Key, pair.Value));
                StandardSupportText.Text = "Embedded EXIF / XMP";
                StandardGrid.IsReadOnly = false;
            }
            else if (EmbeddedMetadataService.IsPdf(CurrentFile.Path))
            {
                foreach (var pair in EmbeddedMetadataService.ReadPdf(CurrentFile.Path)) _standard.Add(new(pair.Key, pair.Value));
                _standard.Add(new("XMP packet", ""));
                StandardSupportText.Text = "Embedded PDF Info / XMP";
                StandardGrid.IsReadOnly = false;
            }
            else if (IsTagSupported(info.Extension))
            {
                try
                {
                    using var tagFile = TagLib.File.Create(CurrentFile.Path);
                    var tag = tagFile.Tag;
                    _standard.Add(new("Title", tag.Title ?? ""));
                    _standard.Add(new("Artist", tag.FirstPerformer ?? ""));
                    _standard.Add(new("Album", tag.Album ?? ""));
                    _standard.Add(new("Comment", tag.Comment ?? ""));
                    _standard.Add(new("Year", tag.Year == 0 ? "" : tag.Year.ToString()));
                    _standard.Add(new("Genre", tag.FirstGenre ?? ""));
                    _standard.Add(new("Track", tag.Track == 0 ? "" : tag.Track.ToString()));
                    StandardSupportText.Text = "Editable audio tags";
                }
                catch (Exception ex)
                {
                    StandardSupportText.Text = "Could not read audio tags";
                    StatusText.Text = ex.Message;
                }
            }
            else
            {
                StandardSupportText.Text = "Read-only: no standard tag writer";
                foreach (var name in new[] { "Title", "Artist", "Album", "Comment", "Year", "Genre", "Track" })
                    _standard.Add(new(name, ""));
                StandardGrid.IsReadOnly = true;
            }
            if (IsTagSupported(info.Extension)) StandardGrid.IsReadOnly = false;
            var sidecar = SidecarPath(CurrentFile.Path);
            if (System.IO.File.Exists(sidecar))
            {
                var values = JsonSerializer.Deserialize<Dictionary<string, string>>(System.IO.File.ReadAllText(sidecar)) ?? new();
                foreach (var pair in values.OrderBy(p => p.Key)) _custom.Add(new(pair.Key, pair.Value));
            }
            StatusText.Text = "Loaded";
        }
        catch (Exception ex) { ShowError("Could not load metadata", ex); }
        finally { _loading = false; }
    }

    private static bool IsTagSupported(string extension) =>
        new[] { ".mp3", ".flac", ".ogg", ".oga", ".opus", ".wma", ".m4a", ".mp4", ".wav", ".aiff", ".aif" }
            .Contains(extension, StringComparer.OrdinalIgnoreCase);

    private void SaveStandard_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentFile is null) { MessageBox.Show("Select a file first."); return; }
        if (EmbeddedMetadataService.IsImage(CurrentFile.Path) || EmbeddedMetadataService.IsPdf(CurrentFile.Path))
        {
            try
            {
                StandardGrid.CommitEdit(DataGridEditingUnit.Cell, true);
                StandardGrid.CommitEdit(DataGridEditingUnit.Row, true);
                var values = _standard.ToDictionary(x => x.Name, x => x.Value ?? "", StringComparer.OrdinalIgnoreCase);
                if (EmbeddedMetadataService.IsImage(CurrentFile.Path)) EmbeddedMetadataService.WriteImage(CurrentFile.Path, values);
                else EmbeddedMetadataService.WritePdf(CurrentFile.Path, values);
                StatusText.Text = "Embedded metadata saved";
                MessageBox.Show("Embedded metadata saved. A timestamped backup was created.", "MetaForge");
            }
            catch (Exception ex) { ShowError("Could not save embedded metadata", ex); }
            return;
        }
        if (!IsTagSupported(System.IO.Path.GetExtension(CurrentFile.Path)))
        {
            MessageBox.Show("Standard metadata editing is not supported for this file format. Custom fields remain available.", "Unsupported format");
            return;
        }
        try
        {
            StandardGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            StandardGrid.CommitEdit(DataGridEditingUnit.Row, true);
            CreateBackup(CurrentFile.Path);
            using var tagFile = TagLib.File.Create(CurrentFile.Path);
            foreach (var field in _standard)
            {
                var value = field.Value?.Trim() ?? "";
                switch (field.Name)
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
            StatusText.Text = "Standard metadata saved";
            MessageBox.Show("Metadata saved. A backup of the original file was created in the same folder.", "MetaForge");
        }
        catch (Exception ex) { ShowError("Could not save standard metadata", ex); }
    }

    private static string[] SplitValues(string value) => string.IsNullOrWhiteSpace(value)
        ? Array.Empty<string>() : value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private void AddCustom_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentFile is null) { MessageBox.Show("Select a file first."); return; }
        _custom.Add(new("NewField", ""));
        CustomGrid.SelectedIndex = _custom.Count - 1;
        CustomGrid.ScrollIntoView(CustomGrid.SelectedItem);
        CustomGrid.BeginEdit();
    }

    private void DeleteCustom_Click(object sender, RoutedEventArgs e)
    {
        if (CustomGrid.SelectedItem is MetadataField field) _custom.Remove(field);
    }

    private void SaveCustom_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentFile is null) { MessageBox.Show("Select a file first."); return; }
        try
        {
            CustomGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            CustomGrid.CommitEdit(DataGridEditingUnit.Row, true);
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var field in _custom)
            {
                var key = field.Name.Trim();
                if (key.Length == 0) throw new InvalidOperationException("Custom field keys cannot be empty.");
                if (!dict.TryAdd(key, field.Value ?? "")) throw new InvalidOperationException($"Duplicate key: {key}");
            }
            var json = JsonSerializer.Serialize(dict, new JsonSerializerOptions { WriteIndented = true });
            System.IO.File.WriteAllText(SidecarPath(CurrentFile.Path), json, new UTF8Encoding(false));
            StatusText.Text = "Custom fields saved";
            MessageBox.Show("Custom fields saved to the companion JSON file.", "MetaForge");
        }
        catch (Exception ex) { ShowError("Could not save custom fields", ex); }
    }

    private void Batch_Click(object sender, RoutedEventArgs e)
    {
        if (_files.Count == 0) { MessageBox.Show("Add files first."); return; }
        var dialog = new BatchFieldWindow { Owner = this };
        if (dialog.ShowDialog() != true) return;
        int saved = 0;
        foreach (var entry in _files)
        {
            try
            {
                var path = SidecarPath(entry.Path);
                var dict = System.IO.File.Exists(path)
                    ? JsonSerializer.Deserialize<Dictionary<string, string>>(System.IO.File.ReadAllText(path)) ?? new()
                    : new Dictionary<string, string>();
                dict[dialog.FieldKey] = dialog.FieldValue;
                System.IO.File.WriteAllText(path, JsonSerializer.Serialize(dict, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
                saved++;
            }
            catch { }
        }
        StatusText.Text = $"Batch fields saved: {saved}/{_files.Count}";
        MessageBox.Show($"The custom field was saved for {saved} of {_files.Count} files. Existing custom fields were preserved.", "Batch operation");
        LoadSelectedFile();
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentFile is null) { MessageBox.Show("Select a file first."); return; }
        var dialog = new SaveFileDialog { Filter = "Text report (*.txt)|*.txt", FileName = System.IO.Path.GetFileName(CurrentFile.Path) + ".metadata.txt" };
        if (dialog.ShowDialog() != true) return;
        try
        {
            var lines = new List<string> { "MetaForge metadata report", $"File: {CurrentFile.Path}", $"Generated: {DateTimeOffset.Now:O}", "", "Standard metadata:" };
            lines.AddRange(_standard.Select(x => $"{x.Name}: {x.Value}"));
            lines.Add("");
            lines.Add("Custom metadata:");
            lines.AddRange(_custom.Select(x => $"{x.Name}: {x.Value}"));
            System.IO.File.WriteAllLines(dialog.FileName, lines, new UTF8Encoding(true));
            StatusText.Text = "Report exported";
        }
        catch (Exception ex) { ShowError("Could not export report", ex); }
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (FilesList.SelectedItem is not FileEntry selected) return;
        var index = FilesList.SelectedIndex;
        _files.Remove(selected);
        if (_files.Count == 0) ClearEditor();
        else FilesList.SelectedIndex = Math.Min(index, _files.Count - 1);
    }

    private void Clear_Click(object sender, RoutedEventArgs e) { _files.Clear(); ClearEditor(); }
    private void ClearEditor()
    {
        CurrentFile = null; _standard.Clear(); _custom.Clear();
        FileInfoText.Text = "No file selected."; StandardSupportText.Text = "Select a file";
        StandardGrid.IsReadOnly = false;
    }

    private void Window_DragOver(object sender, DragEventArgs e) =>
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths) AddFiles(paths);
    }

    private void Appearance_Click(object sender, RoutedEventArgs e) =>
        MessageBox.Show("The current preview uses the Windows 11-inspired light theme. Dark and system theme switching are not implemented yet.", "Appearance");

    private void About_Click(object sender, RoutedEventArgs e) =>
        MessageBox.Show("MetaForge\nA Windows desktop tool for supported audio tags and companion custom metadata.\n\nCustom fields are stored separately and do not alter the original file.", "About MetaForge");

    private static string SidecarPath(string filePath) => filePath + ".metaforge.json";

    private static void CreateBackup(string path)
    {
        var backup = path + ".metaforge-backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
        System.IO.File.Copy(path, backup, false);
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024d:0.0} KB",
        < 1024L * 1024 * 1024 => $"{bytes / (1024d * 1024):0.0} MB",
        _ => $"{bytes / (1024d * 1024 * 1024):0.0} GB"
    };

    private static void ShowError(string title, Exception ex) =>
        MessageBox.Show($"{ex.Message}", title, MessageBoxButton.OK, MessageBoxImage.Error);

    public sealed class FileEntry
    {
        public string Path { get; }
        public string DisplayName => System.IO.Path.GetFileName(Path);
        public FileEntry(string path) => Path = path;
    }

    public sealed class MetadataField
    {
        public string Name { get; set; }
        public string Value { get; set; }
        public MetadataField(string name, string value) { Name = name; Value = value; }
    }
}

public sealed class BatchFieldWindow : Window
{
    private readonly System.Windows.Controls.TextBox _key = new() { Margin = new Thickness(0, 5, 0, 12) };
    private readonly System.Windows.Controls.TextBox _value = new() { Margin = new Thickness(0, 5, 0, 14) };
    public string FieldKey => _key.Text.Trim();
    public string FieldValue => _value.Text;
    public BatchFieldWindow()
    {
        Title = "Add custom field to all files"; Width = 430; Height = 250;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; ResizeMode = ResizeMode.NoResize;
        var panel = new StackPanel { Margin = new Thickness(22) };
        panel.Children.Add(new TextBlock { Text = "Field name" }); panel.Children.Add(_key);
        panel.Children.Add(new TextBlock { Text = "Field value" }); panel.Children.Add(_value);
        var save = new Button { Content = "Apply to all files", Background = System.Windows.Media.Brushes.DodgerBlue, Foreground = System.Windows.Media.Brushes.White, HorizontalAlignment = HorizontalAlignment.Right };
        save.Click += (_, _) => { if (string.IsNullOrWhiteSpace(_key.Text)) { MessageBox.Show("Enter a field name."); return; } DialogResult = true; };
        panel.Children.Add(save); Content = panel;
    }
}
