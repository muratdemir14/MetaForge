using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using MetaForge.Windows.Native;
using MetaForge.Windows.Localization;
using MetaForge.Windows.Preferences;
using MetaForge.Windows.History;
using MetaForge.Windows.Templates;
using MetaForge.Windows.Batch;
using MetaForge.Windows.Analysis;

namespace MetaForge;

public partial class MainWindow : Window
{
    private readonly ObservableCollection<FileEntry> _files = new();
    private readonly ObservableCollection<MetadataField> _standard = new();
    private readonly ObservableCollection<MetadataField> _custom = new();
    private readonly AppSettings _settings;
    private CancellationTokenSource? _batchCancellation;
    private FileEntry? CurrentFile;
    private bool _loading;

    public MainWindow()
    {
        InitializeComponent();
        _settings = AppSettings.Load();
        WindowBackdrop.Apply(this, () => ThemeService.IsDarkMode(_settings.Theme), () => _settings.HighContrast);
        FilesList.ItemsSource = _files;
        StandardGrid.ItemsSource = _standard;
        CustomGrid.ItemsSource = _custom;
        LanguageSelector.SelectedIndex = LanguageIndex(_settings.Language);
        ThemeSelector.SelectedIndex = ThemeIndex(_settings.Theme);
        HighContrastToggle.IsChecked = _settings.HighContrast;
        LargeTextToggle.IsChecked = _settings.LargeText;
        ApplyPreferences();
        RefreshTemplates();
    }

    private string L(string key) => LocalizationService.Get(_settings.Language, key);
    private static int LanguageIndex(string code) => code switch { "tr" => 1, "de" => 2, "fr" => 3, "es" => 4, _ => 0 };
    private static int ThemeIndex(string mode) => mode switch { "light" => 1, "dark" => 2, _ => 0 };

    private void ApplyPreferences()
    {
        LocalizationService.Apply(this, _settings.Language);
        if (ThemeSelector.Items.Count >= 3)
        {
            ((ComboBoxItem)ThemeSelector.Items[0]).Content = L("settings.system");
            ((ComboBoxItem)ThemeSelector.Items[1]).Content = L("settings.light");
            ((ComboBoxItem)ThemeSelector.Items[2]).Content = L("settings.dark");
        }
        if (ThemeSelector.Items.Count >= 3)
        {
            ((ComboBoxItem)ThemeSelector.Items[0]).Content = L("settings.system");
            ((ComboBoxItem)ThemeSelector.Items[1]).Content = L("settings.light");
            ((ComboBoxItem)ThemeSelector.Items[2]).Content = L("settings.dark");
        }
        if (StandardGrid.Columns.Count >= 2) { StandardGrid.Columns[0].Header = L("grid.field"); StandardGrid.Columns[1].Header = L("grid.value"); }
        if (CustomGrid.Columns.Count >= 2) { CustomGrid.Columns[0].Header = L("grid.key"); CustomGrid.Columns[1].Header = L("grid.value"); }
        PageHeading.Text = L(MainTabs.SelectedIndex switch { 1 => "page.batch", 2 => "page.templates", 3 => "page.history", 4 => "page.analysis", 5 => "page.settings", _ => "page.editor" });
        ThemeService.Apply(this, _settings.Theme, _settings.HighContrast, _settings.LargeText);
        WindowBackdrop.UpdateTheme(this, ThemeService.IsDarkMode(_settings.Theme), _settings.HighContrast);
        UpdateBatchCount();
    }

    private void SavePreferences()
    {
        _settings.Language = (LanguageSelector.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "en";
        _settings.Theme = (ThemeSelector.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "system";
        _settings.HighContrast = HighContrastToggle.IsChecked == true;
        _settings.LargeText = LargeTextToggle.IsChecked == true;
        _settings.Save();
        ApplyPreferences();
    }

    private void LanguageSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || LanguageSelector.SelectedItem is not ComboBoxItem) return;
        SavePreferences();
    }
    private void ThemeSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!IsLoaded || ThemeSelector.SelectedItem is not ComboBoxItem) return;
        SavePreferences();
    }
    private void Accessibility_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        SavePreferences();
    }

    private void MainTabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.Source == MainTabs) UpdatePageHeading();
    }

    private void ShowEditor_Click(object sender, RoutedEventArgs e) => SelectTab(0);
    private void ShowBatch_Click(object sender, RoutedEventArgs e) => SelectTab(1);
    private void ShowTemplates_Click(object sender, RoutedEventArgs e) => SelectTab(2);
    private void ShowHistory_Click(object sender, RoutedEventArgs e) => SelectTab(3);
    private void ShowAnalysis_Click(object sender, RoutedEventArgs e) => SelectTab(4);
    private void ShowSettings_Click(object sender, RoutedEventArgs e) => SelectTab(5);
    private void SelectTab(int index) { MainTabs.SelectedIndex = index; UpdatePageHeading(); }
    private void UpdatePageHeading() => PageHeading.Text = L(MainTabs.SelectedIndex switch { 1 => "page.batch", 2 => "page.templates", 3 => "page.history", 4 => "page.analysis", 5 => "page.settings", _ => "page.editor" });

    private void Browse_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = L("files.add"), Multiselect = true, Filter = "All files (*.*)|*.*" };
        if (dialog.ShowDialog() == true) AddFiles(dialog.FileNames);
    }

    private void AddFiles(IEnumerable<string> paths)
    {
        foreach (var path in paths.Where(File.Exists))
            if (!_files.Any(f => string.Equals(f.Path, path, StringComparison.OrdinalIgnoreCase)))
                _files.Add(new FileEntry(path));
        if (FilesList.SelectedIndex < 0 && _files.Count > 0) FilesList.SelectedIndex = 0;
        StatusText.Text = string.Format(L("files.loaded"), _files.Count);
        UpdateBatchCount();
    }

    private void FilesList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (FilesList.SelectedItem is not FileEntry entry) return;
        CurrentFile = entry;
        LoadSelectedFile();
        RefreshHistory();
        RefreshAnalysis();
    }

    private void LoadSelectedFile()
    {
        if (CurrentFile is null) return;
        _loading = true;
        try
        {
            _standard.Clear(); _custom.Clear();
            var info = new FileInfo(CurrentFile.Path);
            FileInfoText.Text = $"{info.Name} · {FormatSize(info.Length)} · {info.Extension.ToUpperInvariant()}";
            StandardGrid.IsReadOnly = false;
            if (EmbeddedMetadataService.IsImage(CurrentFile.Path))
            {
                foreach (var pair in EmbeddedMetadataService.ReadImage(CurrentFile.Path)) _standard.Add(new(pair.Key, pair.Value));
                StandardSupportText.Text = L("metadata.image");
            }
            else if (EmbeddedMetadataService.IsPdf(CurrentFile.Path))
            {
                foreach (var pair in EmbeddedMetadataService.ReadPdf(CurrentFile.Path)) _standard.Add(new(pair.Key, pair.Value));
                StandardSupportText.Text = L("metadata.pdf");
            }
            else if (IsTagSupported(info.Extension))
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
                StandardSupportText.Text = L("metadata.audio");
            }
            else
            {
                StandardSupportText.Text = L("metadata.readonly");
                foreach (var name in new[] { "Title", "Artist", "Album", "Comment", "Year", "Genre", "Track" }) _standard.Add(new(name, ""));
                StandardGrid.IsReadOnly = true;
            }
            var sidecar = SidecarPath(CurrentFile.Path);
            if (File.Exists(sidecar))
            {
                var values = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(sidecar)) ?? new();
                foreach (var pair in values.OrderBy(p => p.Key)) _custom.Add(new(pair.Key, pair.Value));
            }
            StatusText.Text = L("status.ready");
        }
        catch (Exception ex) { ShowError(L("dialog.loadfail"), ex); }
        finally { _loading = false; }
    }

    private static bool IsTagSupported(string extension) =>
        new[] { ".mp3", ".flac", ".ogg", ".oga", ".opus", ".wma", ".m4a", ".mp4", ".wav", ".aiff", ".aif" }
            .Contains(extension, StringComparer.OrdinalIgnoreCase);

    private void SaveStandard_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentFile is null) { MessageBox.Show(L("files.select")); return; }
        try
        {
            StandardGrid.CommitEdit(DataGridEditingUnit.Cell, true);
            StandardGrid.CommitEdit(DataGridEditingUnit.Row, true);
            MetadataHistoryService.CreateSnapshot(CurrentFile.Path);
            if (EmbeddedMetadataService.IsImage(CurrentFile.Path))
            {
                var values = _standard.ToDictionary(x => x.Name, x => x.Value ?? "", StringComparer.OrdinalIgnoreCase);
                EmbeddedMetadataService.WriteImage(CurrentFile.Path, values);
            }
            else if (EmbeddedMetadataService.IsPdf(CurrentFile.Path))
            {
                var values = _standard.ToDictionary(x => x.Name, x => x.Value ?? "", StringComparer.OrdinalIgnoreCase);
                EmbeddedMetadataService.WritePdf(CurrentFile.Path, values);
            }
            else if (IsTagSupported(Path.GetExtension(CurrentFile.Path)))
            {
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
            }
            else { MessageBox.Show(L("dialog.unsupported")); return; }
            StatusText.Text = L("status.saved");
            LoadSelectedFile(); RefreshHistory(); RefreshAnalysis();
            MessageBox.Show(L("dialog.saved"), L("dialog.abouttitle"));
        }
        catch (Exception ex) { ShowError(L("dialog.savefail"), ex); }
    }

    private static string[] SplitValues(string value) => string.IsNullOrWhiteSpace(value)
        ? Array.Empty<string>() : value.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    private void AddCustom_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentFile is null) { MessageBox.Show(L("files.select")); return; }
        _custom.Add(new("NewField", ""));
        CustomGrid.SelectedIndex = _custom.Count - 1; CustomGrid.ScrollIntoView(CustomGrid.SelectedItem); CustomGrid.BeginEdit();
    }
    private void DeleteCustom_Click(object sender, RoutedEventArgs e)
    {
        if (CustomGrid.SelectedItem is MetadataField field) _custom.Remove(field);
    }
    private void SaveCustom_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentFile is null) { MessageBox.Show(L("files.select")); return; }
        try
        {
            CustomGrid.CommitEdit(DataGridEditingUnit.Cell, true); CustomGrid.CommitEdit(DataGridEditingUnit.Row, true);
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var field in _custom)
            {
                var key = field.Name.Trim();
                if (key.Length == 0) throw new InvalidOperationException("Custom field keys cannot be empty.");
                if (!dict.TryAdd(key, field.Value ?? "")) throw new InvalidOperationException($"Duplicate key: {key}");
            }
            MetadataHistoryService.CreateSnapshot(CurrentFile.Path);
            AtomicWrite(SidecarPath(CurrentFile.Path), JsonSerializer.Serialize(dict, new JsonSerializerOptions { WriteIndented = true }));
            StatusText.Text = L("status.customsaved"); RefreshHistory(); RefreshAnalysis();
        }
        catch (Exception ex) { ShowError(L("dialog.customsavefail"), ex); }
    }

    private async void BatchApply_Click(object sender, RoutedEventArgs e)
    {
        if (_files.Count == 0) { MessageBox.Show(L("files.select")); return; }
        if (_batchCancellation is not null) return;
        Dictionary<string, string> fields;
        try { fields = ParseBatchFields(); }
        catch (Exception ex) { ShowError(L("batch.title"), ex); return; }
        if (fields.Count == 0) { MessageBox.Show(L("batch.key")); return; }

        _batchCancellation = new CancellationTokenSource();
        BatchApplyButton.IsEnabled = false; BatchCancelButton.IsEnabled = true; BatchProgress.Value = 0;
        BatchStatusText.Text = L("batch.working");
        var progress = new Progress<BatchProgress>(p =>
        {
            BatchProgress.Value = p.Total == 0 ? 0 : p.Completed * 100d / p.Total;
            BatchStatusText.Text = string.Format(L("batch.progress"), p.Completed, p.Total, p.Failed);
        });
        try
        {
            var paths = _files.Select(x => x.Path).ToArray();
            var result = await BatchOperationService.ApplyFieldsAsync(paths, fields, progress, _batchCancellation.Token);
            BatchStatusText.Text = string.Format(L("batch.completed"), result.Completed, result.Failed);
            if (CurrentFile is not null) { LoadSelectedFile(); RefreshHistory(); RefreshAnalysis(); }
        }
        catch (OperationCanceledException) { BatchStatusText.Text = L("batch.cancelled"); }
        finally { _batchCancellation.Dispose(); _batchCancellation = null; BatchApplyButton.IsEnabled = true; BatchCancelButton.IsEnabled = false; }
    }
    private Dictionary<string, string> ParseBatchFields()
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(BatchFieldsText.Text))
        {
            var lineNumber = 0;
            foreach (var rawLine in BatchFieldsText.Text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None))
            {
                lineNumber++;
                var line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal)) continue;
                var separator = line.IndexOf('=');
                if (separator <= 0)
                    throw new FormatException(string.Format(L("batch.invalidline"), lineNumber));
                var key = line[..separator].Trim();
                var value = line[(separator + 1)..].Trim();
                if (key.Length == 0)
                    throw new FormatException(string.Format(L("batch.invalidline"), lineNumber));
                fields[key] = value;
            }
        }
        else if (!string.IsNullOrWhiteSpace(BatchKey.Text))
        {
            fields[BatchKey.Text.Trim()] = BatchValue.Text ?? "";
        }
        return fields;
    }

    private void BatchCancel_Click(object sender, RoutedEventArgs e) => _batchCancellation?.Cancel();

    private void RefreshTemplates()
    {
        var selectedName = (TemplatesList.SelectedItem as MetadataTemplate)?.Name;
        var templates = MetadataTemplateService.LoadAll();
        TemplatesList.ItemsSource = templates;
        if (selectedName is not null) TemplatesList.SelectedItem = templates.FirstOrDefault(x => x.Name == selectedName);
        if (TemplatesList.Items.Count > 0 && TemplatesList.SelectedIndex < 0) TemplatesList.SelectedIndex = 0;
    }
    private void SaveTemplate_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentFile is null) { MessageBox.Show(L("files.select")); return; }
        try
        {
            CustomGrid.CommitEdit(DataGridEditingUnit.Cell, true); CustomGrid.CommitEdit(DataGridEditingUnit.Row, true);
            var name = TemplateName.Text.Trim();
            if (name.Length == 0) throw new InvalidOperationException(L("templates.name"));
            var fields = _custom.ToDictionary(x => x.Name.Trim(), x => x.Value ?? "", StringComparer.OrdinalIgnoreCase);
            MetadataTemplateService.Save(new MetadataTemplate { Name = name, Fields = fields });
            RefreshTemplates();
        }
        catch (Exception ex) { ShowError(L("dialog.templatesavefail"), ex); }
    }
    private MetadataTemplate? SelectedTemplate() => TemplatesList.SelectedItem as MetadataTemplate;
    private void ApplyTemplate_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentFile is null || SelectedTemplate() is not { } template) { MessageBox.Show(L("files.select")); return; }
        try
        {
            MetadataHistoryService.CreateSnapshot(CurrentFile.Path);
            var dict = ReadSidecar(CurrentFile.Path);
            foreach (var pair in template.Fields) dict[pair.Key] = pair.Value;
            AtomicWrite(SidecarPath(CurrentFile.Path), JsonSerializer.Serialize(dict, new JsonSerializerOptions { WriteIndented = true }));
            LoadSelectedFile(); RefreshHistory(); RefreshAnalysis();
        }
        catch (Exception ex) { ShowError(L("dialog.templateapplyfail"), ex); }
    }
    private async void ApplyTemplateBatch_Click(object sender, RoutedEventArgs e)
    {
        if (_files.Count == 0 || SelectedTemplate() is not { } template) { MessageBox.Show(L("files.select")); return; }
        if (_batchCancellation is not null) return;
        _batchCancellation = new CancellationTokenSource();
        BatchApplyButton.IsEnabled = false; BatchCancelButton.IsEnabled = true;
        SelectTab(1); BatchStatusText.Text = L("batch.working"); BatchProgress.Value = 0;
        var progress = new Progress<BatchProgress>(p => { BatchProgress.Value = p.Total == 0 ? 0 : p.Completed * 100d / p.Total; BatchStatusText.Text = string.Format(L("batch.progress"), p.Completed, p.Total, p.Failed); });
        try
        {
            var result = await BatchOperationService.ApplyTemplateAsync(_files.Select(x => x.Path).ToArray(), template, progress, _batchCancellation.Token);
            BatchStatusText.Text = string.Format(L("batch.completed"), result.Completed, result.Failed);
            if (CurrentFile is not null) { LoadSelectedFile(); RefreshHistory(); RefreshAnalysis(); }
        }
        catch (OperationCanceledException) { BatchStatusText.Text = L("batch.cancelled"); }
        finally { _batchCancellation.Dispose(); _batchCancellation = null; BatchApplyButton.IsEnabled = true; BatchCancelButton.IsEnabled = false; }
    }
    private void DeleteTemplate_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedTemplate() is not { } template) return;
        if (MessageBox.Show($"Delete template '{template.Name}'?", "MetaForge", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        MetadataTemplateService.Delete(template); RefreshTemplates();
    }

    private void RefreshHistory_Click(object sender, RoutedEventArgs e) => RefreshHistory();
    private void RefreshHistory()
    {
        if (CurrentFile is null) { HistoryFileText.Text = L("history.nofile"); HistoryList.ItemsSource = null; return; }
        HistoryFileText.Text = CurrentFile.Path;
        HistoryList.ItemsSource = MetadataHistoryService.GetHistory(CurrentFile.Path);
    }
    private void RestoreHistory_Click(object sender, RoutedEventArgs e)
    {
        if (HistoryList.SelectedItem is not HistoryEntry entry) return;
        if (MessageBox.Show(L("dialog.restoreconfirm"), L("dialog.abouttitle"), MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
        try
        {
            MetadataHistoryService.CreateSnapshot(entry.OriginalPath);
            MetadataHistoryService.Restore(entry);
            LoadSelectedFile(); RefreshHistory(); RefreshAnalysis();
            MessageBox.Show(L("dialog.restored"), L("dialog.abouttitle"));
        }
        catch (Exception ex) { ShowError(L("dialog.restorefail"), ex); }
    }

    private void RefreshAnalysis_Click(object sender, RoutedEventArgs e) => RefreshAnalysis();
    private void RefreshAnalysis()
    {
        if (CurrentFile is null) { AnalysisName.Text = L("analysis.nofile"); return; }
        try
        {
            var item = FileAnalysisService.Inspect(CurrentFile.Path);
            AnalysisName.Text = Path.GetFileName(item.Path); AnalysisPath.Text = item.Path; AnalysisType.Text = item.Type;
            AnalysisSize.Text = FormatSize(item.Size); AnalysisCreated.Text = item.Created.ToString("g"); AnalysisModified.Text = item.Modified.ToString("g");
            AnalysisMetadata.Text = string.Format(L("analysis.metadataformat"), _standard.Count + item.CustomFieldCount, _standard.Count, item.CustomFieldCount, item.BackupCount);
            AnalysisHash.Text = L("analysis.hashnone");
        }
        catch (Exception ex) { ShowError(L("dialog.analysisfail"), ex); }
    }
    private async void CalculateHash_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentFile is null) { MessageBox.Show(L("files.select")); return; }
        HashButton.IsEnabled = false; AnalysisHash.Text = L("analysis.hashpending");
        try { AnalysisHash.Text = await FileAnalysisService.CalculateSha256Async(CurrentFile.Path); }
        catch (Exception ex) { AnalysisHash.Text = ex.Message; }
        finally { HashButton.IsEnabled = true; }
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        if (CurrentFile is null) { MessageBox.Show(L("files.select")); return; }
        var dialog = new SaveFileDialog { Filter = "Text report (*.txt)|*.txt", FileName = Path.GetFileName(CurrentFile.Path) + ".metadata.txt" };
        if (dialog.ShowDialog() != true) return;
        try
        {
            var lines = new List<string> { "MetaForge metadata report", $"File: {CurrentFile.Path}", $"Generated: {DateTimeOffset.Now:O}", "", "Standard metadata:" };
            lines.AddRange(_standard.Select(x => $"{x.Name}: {x.Value}")); lines.Add(""); lines.Add("Custom metadata:");
            lines.AddRange(_custom.Select(x => $"{x.Name}: {x.Value}"));
            File.WriteAllLines(dialog.FileName, lines, new UTF8Encoding(true)); StatusText.Text = L("status.exported");
        }
        catch (Exception ex) { ShowError(L("dialog.exportfail"), ex); }
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (FilesList.SelectedItem is not FileEntry selected) return;
        var index = FilesList.SelectedIndex; _files.Remove(selected);
        if (_files.Count == 0) ClearEditor(); else FilesList.SelectedIndex = Math.Min(index, _files.Count - 1);
        UpdateBatchCount();
    }
    private void Clear_Click(object sender, RoutedEventArgs e) { _files.Clear(); ClearEditor(); UpdateBatchCount(); }
    private void UpdateBatchCount() => BatchCountText.Text = string.Format(L("batch.count"), _files.Count);

    private void ClearEditor()
    {
        CurrentFile = null; _standard.Clear(); _custom.Clear();
        FileInfoText.Text = L("files.none"); StandardSupportText.Text = L("files.select");
        AnalysisName.Text = L("analysis.nofile"); HistoryList.ItemsSource = null;
    }
    private void Window_DragOver(object sender, DragEventArgs e) =>
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths) AddFiles(paths);
    }
    private void About_Click(object sender, RoutedEventArgs e) =>
        MessageBox.Show(L("dialog.aboutbody"), L("dialog.abouttitle"));

    private static Dictionary<string, string> ReadSidecar(string file)
    {
        var path = SidecarPath(file);
        return File.Exists(path)
            ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? new(StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    }
    private static string SidecarPath(string filePath) => filePath + ".metaforge.json";
    private static void AtomicWrite(string path, string content)
    {
        var temp = path + ".tmp";
        File.WriteAllText(temp, content, new UTF8Encoding(false));
        File.Move(temp, path, true);
    }
    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B", < 1024 * 1024 => $"{bytes / 1024d:0.0} KB",
        < 1024L * 1024 * 1024 => $"{bytes / (1024d * 1024):0.0} MB", _ => $"{bytes / (1024d * 1024 * 1024):0.0} GB"
    };
    private static void ShowError(string title, Exception ex) => MessageBox.Show(ex.Message, title, MessageBoxButton.OK, MessageBoxImage.Error);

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