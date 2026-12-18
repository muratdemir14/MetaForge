using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.Styling;
using MetaForge;
using MetaForge.Windows.Analysis;
using MetaForge.Windows.History;
using MetaForge.Windows.Templates;
using MetaForge.Windows.Batch;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;

namespace MetaForge.Linux;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings = AppSettings.Load();
    private readonly ObservableCollection<string> _files = new();
    private readonly Dictionary<string,TextBox> _standard = new();
    private readonly List<(TextBox Key,TextBox Value)> _custom = new();
    private ListBox _fileList = null!;
    private StackPanel _standardPanel = null!, _customPanel = null!;
    private TextBlock _status = null!, _fileInfo = null!;
    private Button _saveStandard = null!;
    private string? _currentPath;
    private bool _editable;
    private TextBox _batchFields = null!;
    private ProgressBar _progress = null!;
    private Button _cancelBatch = null!;
    private CancellationTokenSource? _batchCts;
    private ComboBox _language = null!, _theme = null!;
    private CheckBox _contrast = null!, _large = null!;
    private readonly List<Control> _editorControls = new();

    public MainWindow()
    {
        InitializeComponent();
        BuildInterface();
        ApplyPreferences();
    }

    private string T(int i) => Localization.Get(_settings.Language,i);
    private static TextBlock Label(string text,double size=14) => new(){Text=text,FontSize=size,FontWeight=FontWeight.SemiBold,TextWrapping=TextWrapping.Wrap};
    private static Button Btn(string text,EventHandler<RoutedEventArgs> action) { var b=new Button{Content=text,Padding=new Thickness(14,8),MinHeight=36}; b.Click+=action; return b; }
    private static StackPanel Panel(double spacing=10) => new(){Spacing=spacing};
    private static Border Card(Control child) => new(){Child=child,Padding=new Thickness(18),CornerRadius=new CornerRadius(12),BorderThickness=new Thickness(1),BorderBrush=Brushes.Gray,Margin=new Thickness(0,0,0,12)};
    private void BuildInterface()
    {
        var page=Panel(14); page.Margin=new Thickness(24);
        var heading=new StackPanel{Spacing=3};
        heading.Children.Add(Label("MetaForge",28));
        heading.Children.Add(new TextBlock{Text="Metadata workspace · Linux",Foreground=Brushes.Gray});
        page.Children.Add(heading);
        var tabs=new TabControl();
        tabs.Items.Add(new TabItem{Header=T(1),Content=BuildEditor()});
        tabs.Items.Add(new TabItem{Header=T(2),Content=BuildBatch()});
        tabs.Items.Add(new TabItem{Header=T(3),Content=BuildTemplates()});
        tabs.Items.Add(new TabItem{Header=T(4),Content=BuildHistory()});
        tabs.Items.Add(new TabItem{Header=T(5),Content=BuildAnalysis()});
        tabs.Items.Add(new TabItem{Header=T(6),Content=BuildSettings()});
        page.Children.Add(tabs);
        _status=new TextBlock{Text=T(16),Margin=new Thickness(2,4),TextWrapping=TextWrapping.Wrap};
        page.Children.Add(_status);
        RootGrid.Children.Add(new ScrollViewer{Content=page,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
    }
    private Control BuildEditor()
    {
        var root=new Grid{ColumnDefinitions=new ColumnDefinitions("280,*"),ColumnSpacing=16,Margin=new Thickness(0,16)};
        var left=Panel(10);
        left.Children.Add(Label(T(7)));
        _fileList=new ListBox{ItemsSource=_files,MinHeight=320};
        _fileList.SelectionChanged+=(_,_)=>{if(_fileList.SelectedItem is string p){_currentPath=p;LoadFile(p);}};
        left.Children.Add(_fileList);
        var actions=new WrapPanel{Orientation=Orientation.Horizontal};
        actions.Children.Add(Btn(T(8),OpenFiles));
        actions.Children.Add(Btn(T(9),(_,_)=>{if(_fileList.SelectedItem is string p){_files.Remove(p);_currentPath=null;ClearEditor();}}));
        actions.Children.Add(Btn(T(10),(_,_)=>{_files.Clear();_currentPath=null;ClearEditor();}));
        left.Children.Add(actions);
        Grid.SetColumn(left,0);root.Children.Add(left);
        var right=Panel(10);
        _fileInfo=new TextBlock{Text=T(47),Foreground=Brushes.Gray,TextWrapping=TextWrapping.Wrap};
        right.Children.Add(_fileInfo);
        right.Children.Add(Label(T(11),18));
        _standardPanel=Panel(8);right.Children.Add(_standardPanel);
        _saveStandard=Btn(T(15),SaveStandard);_saveStandard.IsEnabled=false;right.Children.Add(_saveStandard);
        right.Children.Add(Label(T(12),18));
        var customActions=new WrapPanel();
        customActions.Children.Add(Btn(T(13),(_,_)=>AddCustom("NewField","")));
        customActions.Children.Add(Btn(T(14),SaveCustom));
        right.Children.Add(customActions);
        _customPanel=Panel(8);right.Children.Add(_customPanel);
        Grid.SetColumn(right,1);root.Children.Add(new ScrollViewer{Content=right});
        return root;
    }
    private Control BuildBatch()
    {
        var p=Panel(12);p.Margin=new Thickness(0,18);
        p.Children.Add(Label("Batch metadata studio",22));
        p.Children.Add(new TextBlock{Text="Enter custom metadata fields, one per line, using key=value. Existing fields are preserved.",TextWrapping=TextWrapping.Wrap});
        _batchFields=new TextBox{AcceptsReturn=true,MinHeight=170,PlaceholderText="Author=Murat\nProject=MetaForge",TextWrapping=TextWrapping.Wrap};
        p.Children.Add(_batchFields);
        _progress=new ProgressBar{Minimum=0,Maximum=100,Height=8};
        p.Children.Add(_progress);
        var row=new WrapPanel();
        row.Children.Add(Btn(T(24),ApplyBatch));
        _cancelBatch=Btn(T(25),(_,_)=>_batchCts?.Cancel());_cancelBatch.IsEnabled=false;row.Children.Add(_cancelBatch);
        p.Children.Add(row);
        return new ScrollViewer{Content=p};
    }
    private Control BuildTemplates()
    {
        var p=Panel(12);p.Margin=new Thickness(0,18);p.Children.Add(Label("Metadata templates",22));
        var name=new TextBox{PlaceholderText=T(27)};p.Children.Add(name);
        var list=new ListBox{MinHeight=220};p.Children.Add(list);
        var row=new WrapPanel();
        row.Children.Add(Btn(T(28),(_,_)=>{try{MetadataTemplateService.Save(new MetadataTemplate{Name=name.Text?.Trim()??"",Fields=CurrentCustomValues()});Refresh();}catch(Exception ex){SetStatus(ex.Message,true);}}));
        row.Children.Add(Btn(T(29),(_,_)=>{if(list.SelectedItem is MetadataTemplate t)ApplyTemplate(t,new[]{_currentPath}.Where(x=>x is not null).Cast<string>().ToArray());}));
        row.Children.Add(Btn(T(30),(_,_)=>{var paths=_files.ToArray();if(list.SelectedItem is MetadataTemplate t)ApplyTemplate(t,paths);}));
        row.Children.Add(Btn(T(31),(_,_)=>{if(list.SelectedItem is MetadataTemplate t){MetadataTemplateService.Delete(t);Refresh();}}));
        p.Children.Add(row);
        void Refresh(){list.ItemsSource=null;list.ItemsSource=MetadataTemplateService.LoadAll();}
        Refresh();
        return new ScrollViewer{Content=p};
    }
    private Control BuildHistory()
    {
        var p=Panel(12);p.Margin=new Thickness(0,18);p.Children.Add(Label("Change history & recovery",22));
        p.Children.Add(new TextBlock{Text="Snapshots are stored locally before metadata changes. Select a snapshot to restore the file and its custom metadata sidecar.",TextWrapping=TextWrapping.Wrap});
        var list=new ListBox{MinHeight=260};p.Children.Add(list);
        var row=new WrapPanel();
        row.Children.Add(Btn(T(32),(_,_)=>{list.ItemsSource=_currentPath is null?Array.Empty<HistoryEntry>():MetadataHistoryService.GetHistory(_currentPath);}));
        row.Children.Add(Btn(T(33),(_,_)=>{if(list.SelectedItem is HistoryEntry h){try{MetadataHistoryService.CreateSnapshot(h.OriginalPath);MetadataHistoryService.Restore(h);LoadFile(h.OriginalPath);SetStatus("Snapshot restored.",false);}catch(Exception ex){SetStatus(ex.Message,true);}}}));
        p.Children.Add(row);
        return new ScrollViewer{Content=p};
    }
    private Control BuildAnalysis()
    {
        var p=Panel(10);p.Margin=new Thickness(0,18);p.Children.Add(Label("File analysis",22));
        var output=new TextBlock{TextWrapping=TextWrapping.Wrap,MinHeight=160};p.Children.Add(output);
        var row=new WrapPanel();
        row.Children.Add(Btn(T(34),(_,_)=>{if(_currentPath is null){SetStatus(T(42),true);return;}try{var a=FileAnalysisService.Inspect(_currentPath);output.Text=$"{T(35)}: {a.Path}\n{T(36)}: {a.Type}\n{T(37)}: {a.Size:N0} bytes\n{T(38)}: {a.Created}\n{T(39)}: {a.Modified}\nCustom fields: {a.CustomFieldCount}\nRecovery copies: {a.BackupCount}";}catch(Exception ex){SetStatus(ex.Message,true);}}));
        row.Children.Add(Btn(T(40),async (_,_)=>{if(_currentPath is null)return;try{output.Text=$"{T(41)}: "+await FileAnalysisService.CalculateSha256Async(_currentPath);}catch(Exception ex){SetStatus(ex.Message,true);}}));
        p.Children.Add(row);return p;
    }
    private Control BuildSettings()
    {
        var p=Panel(14);p.Margin=new Thickness(0,18);p.Children.Add(Label("Application settings",22));
        p.Children.Add(Label(T(17)));
        _language=new ComboBox{ItemsSource=new[]{"English","Türkçe","Deutsch","Français","Español"},SelectedIndex=Array.IndexOf(new[]{"en","tr","de","fr","es"},_settings.Language)};
        _language.SelectionChanged+=(_,_)=>{_settings.Language=new[]{"en","tr","de","fr","es"}[Math.Clamp(_language.SelectedIndex,0,4)];SaveSettings();};
        p.Children.Add(_language);p.Children.Add(Label(T(18)));
        _theme=new ComboBox{ItemsSource=new[]{T(19),T(20),T(21)},SelectedIndex=Array.IndexOf(new[]{"system","light","dark"},_settings.Theme)};
        _theme.SelectionChanged+=(_,_)=>{_settings.Theme=new[]{"system","light","dark"}[Math.Clamp(_theme.SelectedIndex,0,2)];SaveSettings();};
        p.Children.Add(_theme);
        _contrast=new CheckBox{Content=T(22),IsChecked=_settings.HighContrast};_contrast.IsCheckedChanged+=(_,_)=>{_settings.HighContrast=_contrast.IsChecked==true;SaveSettings();};p.Children.Add(_contrast);
        _large=new CheckBox{Content=T(23),IsChecked=_settings.LargeText};_large.IsCheckedChanged+=(_,_)=>{_settings.LargeText=_large.IsChecked==true;SaveSettings();};p.Children.Add(_large);
        p.Children.Add(new TextBlock{Text="Preferences are stored locally in your user profile.",Foreground=Brushes.Gray});
        return p;
    }
    private async void OpenFiles(object? sender,RoutedEventArgs e)
    {
        var picked=await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions{Title=T(7),AllowMultiple=true});
        foreach(var f in picked){var path=f.TryGetLocalPath();if(path is not null&&File.Exists(path)&&!_files.Contains(path))_files.Add(path);}
        if(_fileList.SelectedIndex<0&&_files.Count>0)_fileList.SelectedIndex=0;
        SetStatus(string.Format(T(48),_files.Count),false);
    }
    private void LoadFile(string path)
    {
        try{
            _standard.Clear();_standardPanel.Children.Clear();_custom.Clear();_customPanel.Children.Clear();
            var info=new FileInfo(path);_fileInfo.Text=$"{info.Name} · {info.Length:N0} bytes · {info.Extension}";
            Dictionary<string,string> values=new();_editable=false;
            if(EmbeddedMetadataService.IsImage(path)){values=EmbeddedMetadataService.ReadImage(path);_editable=true;}
            else if(EmbeddedMetadataService.IsPdf(path)){values=EmbeddedMetadataService.ReadPdf(path);_editable=true;}
            else if(IsTagSupported(info.Extension)){using var f=TagLib.File.Create(path);var t=f.Tag;values=new(){{"Title",t.Title??""},{"Artist",t.FirstPerformer??""},{"Album",t.Album??""},{"Comment",t.Comment??""},{"Year",t.Year==0?"":t.Year.ToString()},{"Genre",t.FirstGenre??""},{"Track",t.Track==0?"":t.Track.ToString()}};_editable=true;}
            foreach(var pair in values)AddStandard(pair.Key,pair.Value);
            _saveStandard.IsEnabled=_editable;
            var sidecar=path+".metaforge.json";
            if(File.Exists(sidecar)){var custom=JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(sidecar))??new();foreach(var pair in custom)AddCustom(pair.Key,pair.Value);}
            SetStatus(T(43),false);
        }catch(Exception ex){SetStatus(ex.Message,true);}
    }
    private void AddStandard(string key,string value){var p=Panel(3);p.Children.Add(Label(key));var box=new TextBox{Text=value,AcceptsReturn=key.Contains("XMP",StringComparison.OrdinalIgnoreCase),MinHeight=36,IsReadOnly=!_editable};p.Children.Add(box);_standard[key]=box;_standardPanel.Children.Add(p);}
    private void AddCustom(string key,string value){var row=new Grid{ColumnDefinitions=new ColumnDefinitions("2*,3*,Auto"),ColumnSpacing=8};var k=new TextBox{Text=key,PlaceholderText=T(26)};var v=new TextBox{Text=value,PlaceholderText=T(27)};var remove=Btn("×",(_,_)=>{_customPanel.Children.Remove(row);_custom.Remove((k,v));});Grid.SetColumn(v,1);Grid.SetColumn(remove,2);row.Children.Add(k);row.Children.Add(v);row.Children.Add(remove);_customPanel.Children.Add(row);_custom.Add((k,v));}
    private Dictionary<string,string> CurrentCustomValues(){var d=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);foreach(var x in _custom){var k=x.Key.Text?.Trim()??"";if(k.Length>0)d[k]=x.Value.Text??"";}return d;}
    private void SaveCustom(object? sender,RoutedEventArgs e){if(_currentPath is null){SetStatus(T(42),true);return;}try{var values=CurrentCustomValues();if(values.Count!=_custom.Count)throw new InvalidOperationException("Field names cannot be empty.");MetadataHistoryService.CreateSnapshot(_currentPath);var tmp=_currentPath+".metaforge.json.tmp";File.WriteAllText(tmp,JsonSerializer.Serialize(values,new JsonSerializerOptions{WriteIndented=true}),new UTF8Encoding(false));File.Move(tmp,_currentPath+".metaforge.json",true);SetStatus("Custom metadata saved.",false);}catch(Exception ex){SetStatus(ex.Message,true);}}
    private void SaveStandard(object? sender,RoutedEventArgs e){if(_currentPath is null||!_editable)return;try{MetadataHistoryService.CreateSnapshot(_currentPath);var values=_standard.ToDictionary(x=>x.Key,x=>x.Value.Text??"",StringComparer.OrdinalIgnoreCase);if(EmbeddedMetadataService.IsImage(_currentPath))EmbeddedMetadataService.WriteImage(_currentPath,values);else if(EmbeddedMetadataService.IsPdf(_currentPath))EmbeddedMetadataService.WritePdf(_currentPath,values);else if(IsTagSupported(Path.GetExtension(_currentPath))){using var f=TagLib.File.Create(_currentPath);foreach(var pair in values)switch(pair.Key){case "Title":f.Tag.Title=pair.Value;break;case "Artist":f.Tag.Performers=Split(pair.Value);break;case "Album":f.Tag.Album=pair.Value;break;case "Comment":f.Tag.Comment=pair.Value;break;case "Year":f.Tag.Year=uint.TryParse(pair.Value,out var y)?y:0;break;case "Genre":f.Tag.Genres=Split(pair.Value);break;case "Track":f.Tag.Track=uint.TryParse(pair.Value,out var n)?n:0;break;}f.Save();}SetStatus(T(44),false);}catch(Exception ex){SetStatus(ex.Message,true);}}
    private static string[] Split(string s)=>string.IsNullOrWhiteSpace(s)?Array.Empty<string>():s.Split(';',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries);
    private static bool IsTagSupported(string e)=>new[]{".mp3",".flac",".ogg",".oga",".opus",".wma",".m4a",".mp4",".wav",".aiff",".aif"}.Contains(e,StringComparer.OrdinalIgnoreCase);
    private async void ApplyBatch(object? sender,RoutedEventArgs e){if(_files.Count==0){SetStatus(T(42),true);return;}try{var fields=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);var lines=(_batchFields.Text??"").Split('\n');for(int i=0;i<lines.Length;i++){var line=lines[i].Trim();if(line.Length==0)continue;var ix=line.IndexOf('=');if(ix<=0)throw new InvalidOperationException($"Invalid field on line {i+1}; use key=value.");fields[line[..ix].Trim()]=line[(ix+1)..].Trim();}if(fields.Count==0)throw new InvalidOperationException("Enter at least one key=value field.");_batchCts=new();_cancelBatch.IsEnabled=true;var progress=new Progress<BatchProgress>(x=>_progress.Value=x.Total==0?0:100.0*x.Completed/x.Total);var result=await BatchOperationService.ApplyFieldsAsync(_files.ToArray(),fields,progress,_batchCts.Token);SetStatus($"Completed: {result.Completed}; failed: {result.Failed}",result.Failed>0);}catch(OperationCanceledException){SetStatus("Cancelled. Completed files were kept; remaining files were not changed.",false);}catch(Exception ex){SetStatus(ex.Message,true);}finally{_batchCts?.Dispose();_batchCts=null;_cancelBatch.IsEnabled=false;}}
    private async void ApplyTemplate(MetadataTemplate t,string[] paths){if(paths.Length==0){SetStatus(T(42),true);return;}try{_batchCts=new();_cancelBatch.IsEnabled=true;var progress=new Progress<BatchProgress>(x=>_progress.Value=x.Total==0?0:100.0*x.Completed/x.Total);var r=await BatchOperationService.ApplyTemplateAsync(paths,t,progress,_batchCts.Token);SetStatus($"Completed: {r.Completed}; failed: {r.Failed}",r.Failed>0);}catch(OperationCanceledException){SetStatus("Cancelled.",false);}catch(Exception ex){SetStatus(ex.Message,true);}finally{_batchCts?.Dispose();_batchCts=null;_cancelBatch.IsEnabled=false;}}
    private void SaveSettings(){_settings.Save();ApplyPreferences();}
    private void ApplyPreferences(){if(Application.Current is not null){Application.Current.RequestedThemeVariant=_settings.Theme switch{"light"=>ThemeVariant.Light,"dark"=>ThemeVariant.Dark,_=>ThemeVariant.Default};}FontSize=_settings.LargeText?15:13;if(_settings.HighContrast){Background=Brushes.Black;Foreground=Brushes.White;}else{Background=null;Foreground=null;}}
    private void SetStatus(string message, bool error)
    {
        _status.Text = message;
        _status.Foreground = new SolidColorBrush(
            Color.Parse(error
                ? "#FF9A9A"
                : (_settings.HighContrast ? "#FFFFFF" : "#9AA8C2")));
        Console.WriteLine($"APP_STATUS {(error ? "ERROR" : "INFO")}: {message}");
    }
    private void ClearEditor(){_standard.Clear();_standardPanel.Children.Clear();_custom.Clear();_customPanel.Children.Clear();_saveStandard.IsEnabled=false;_fileInfo.Text=T(47);}
}