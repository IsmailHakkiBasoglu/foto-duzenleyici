using Avalonia.Controls;
using Avalonia.Interactivity;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>Düzen seçenekleri; Kaydet ile ayarlara yazılır, pencere true döner.</summary>
public partial class OptionsDialog : Window
{
    readonly AppSettings _s = new();

    public OptionsDialog() => InitializeComponent();

    /// <param name="kind">Temizle: yalnız tarama seçenekleri (tarih düzeni yok).</param>
    public OptionsDialog(AppSettings s, FlowKind kind = FlowKind.Organize)
    {
        InitializeComponent();
        SubFolder.Content = "Kaynağa göre alt klasör (2026-01-Foto" + Path.DirectorySeparatorChar + "2026-01-Fuji)";
        if (kind == FlowKind.Clean)
            foreach (var c in new Control[] { LayoutNote, SubFolder, RenameWithDate, AppendSource, RawSeparate })
                c.IsVisible = false;
        _s = s;
        SubFolder.IsChecked = s.SourceFolder == SourceFolderMode.SubFolder;
        RenameWithDate.IsChecked = s.RenameWithDate;
        AppendSource.IsChecked = s.AppendSourceToName;
        RawSeparate.IsChecked = s.SeparateRawFolder;
        FindSimilar.IsChecked = s.FindSimilar;
        MarkFlawed.IsChecked = s.MarkFlawed;
    }

    void Cancel_Click(object? sender, RoutedEventArgs e) => Close(false);

    void Save_Click(object? sender, RoutedEventArgs e)
    {
        _s.SourceFolder = SubFolder.IsChecked == true ? SourceFolderMode.SubFolder : SourceFolderMode.None;
        _s.RenameWithDate = RenameWithDate.IsChecked == true;
        _s.AppendSourceToName = AppendSource.IsChecked == true;
        _s.SeparateRawFolder = RawSeparate.IsChecked == true;
        _s.FindSimilar = FindSimilar.IsChecked == true;
        _s.MarkFlawed = MarkFlawed.IsChecked == true;
        Close(true);
    }
}
