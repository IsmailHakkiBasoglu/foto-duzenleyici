using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>Izgarada bir gün başlığı.</summary>
public sealed record MonthHeaderRow(string Header, DateOnly? Day);

/// <summary>Izgarada bir sıra karo (pencere genişliğine göre kaç karo sığıyorsa).</summary>
public sealed record MonthTileRow(IReadOnlyList<MonthPhoto> Photos);

/// <summary>
/// Ay görünümü: Izgara, Takvim, Ayıkla (görüntüleyici) ve Gözden geçir. Mantık <see cref="MonthViewModel"/>'de;
/// burada yalnız görünüm işleri: ızgarayı genişliğe göre sıralara bölmek (yalnız görünen sıralar kurulur), tuşlar.
/// </summary>
public partial class MonthView : UserControl
{
    const double TileStride = GalleryView.TileWidth + 4;
    MonthViewModel? _vm;
    int _columns;
    List<object> _rows = new();
    MonthPhoto? _selected;
    TopLevel? _top;

    public MonthView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as MonthViewModel);
        GridList.SizeChanged += (_, e) => { if (e.WidthChanged && Columns() != _columns) BuildRows(); };
        AddHandler(KeyDownEvent, Root_KeyDown, RoutingStrategies.Tunnel);
        Loaded += (_, _) =>
        {
            Focus();
            _top = TopLevel.GetTopLevel(this);
            _top?.AddHandler(KeyDownEvent, Window_KeyDown, RoutingStrategies.Tunnel);
        };
        Unloaded += (_, _) =>
        {
            _top?.RemoveHandler(KeyDownEvent, Window_KeyDown);
            _top = null;
        };
        PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty && IsVisible) Dispatcher.UIThread.Post(() => Focus());
        };
    }

    /// <summary>Ayıkla görüntüleyicisi (Görev 8): tuşları ona iletilir; yoksa tuş işlenmez.</summary>
    internal Func<KeyEventArgs, bool>? TriageKeys { get; set; }

    void Attach(MonthViewModel? vm)
    {
        if (_vm is not null) _vm.PropertyChanged -= Vm_PropertyChanged;
        _vm = vm;
        _selected = null;
        if (vm is not null) vm.PropertyChanged += Vm_PropertyChanged;
        BuildRows();
    }

    void Vm_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(MonthViewModel.Days):
                if (_selected is not null && !_vm!.Photos.Contains(_selected)) Select(null);
                BuildRows();
                break;
            case nameof(MonthViewModel.ScrollTarget):
                Dispatcher.UIThread.Post(ScrollToTarget, DispatcherPriority.Loaded);
                break;
            case nameof(MonthViewModel.IsTriage):
                if (!_vm!.IsTriage)
                {
                    if (_vm.Current is { } last) { Select(last); ScrollToPhoto(last); }
                    Focus();
                }
                break;
            case nameof(MonthViewModel.IsReview):
                Focus();
                break;
        }
    }

    // ── Izgara ───────────────────────────────────────────────────

    int Columns() => Math.Max(1, (int)((GridList.Bounds.Width - 24) / TileStride));

    void BuildRows()
    {
        _columns = Columns();
        var rows = new List<object>();
        foreach (var d in _vm?.Days ?? Array.Empty<DayGroup>())
        {
            rows.Add(new MonthHeaderRow(d.Header, d.Day));
            for (int i = 0; i < d.Photos.Count; i += _columns)
                rows.Add(new MonthTileRow(d.Photos.Skip(i).Take(_columns).ToList()));
        }
        _rows = rows;
        GridList.ItemsSource = rows;
    }

    void ScrollToTarget()
    {
        if (_vm?.ScrollTarget is not { } day) return;
        int i = _rows.FindIndex(r => r is MonthHeaderRow h && h.Day == day);
        if (i < 0) return;
        GridList.ScrollIntoView(_rows[^1]);
        GridList.ScrollIntoView(i); // önce sona: başlık görünümün tepesine gelsin
    }

    void ScrollToPhoto(MonthPhoto p)
    {
        int i = _rows.FindIndex(r => r is MonthTileRow t && t.Photos.Contains(p));
        if (i >= 0) GridList.ScrollIntoView(i);
    }

    void Select(MonthPhoto? p)
    {
        if (_selected is not null) _selected.IsSelected = false;
        _selected = p;
        if (p is not null) p.IsSelected = true;
    }

    void Tile_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if ((sender as Control)?.DataContext is not MonthPhoto p || _vm is null || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        Select(p);
        Focus();
        if (e.ClickCount == 2) _vm.StartTriageCommand.Execute(p);
        e.Handled = true;
    }

    static MonthPhoto? MenuPhoto(object? sender) => (sender as MenuItem)?.DataContext as MonthPhoto;

    void MarkMenu_Click(object? sender, RoutedEventArgs e) { if (MenuPhoto(sender) is { } p) _vm?.ToggleMarkCommand.Execute(p); }
    void TriageMenu_Click(object? sender, RoutedEventArgs e) { if (MenuPhoto(sender) is { } p) _vm?.StartTriageCommand.Execute(p); }
    void OpenMenu_Click(object? sender, RoutedEventArgs e) { if (MenuPhoto(sender) is { } p) _vm?.OpenFileCommand.Execute(p); }

    void Thumb_Loaded(object? sender, RoutedEventArgs e) => ThumbTracker.Attach((Control)sender!);

    /// <summary>⋯ menüsü: "Gezgin'de aç" (Mac'te Finder); ay birden çok klasördeyse alt menüde klasörler.</summary>
    void More_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm is null || sender is not Control target) return;
        var open = new MenuItem { Header = Words.OpenInFileManager };
        if (_vm.Folders.Count == 1)
        {
            var only = _vm.Folders[0];
            open.Click += (_, _) => _vm.OpenFolderCommand.Execute(only);
        }
        else
            foreach (var f in _vm.Folders)
            {
                var item = new MenuItem { Header = ShortPath(f) };
                ToolTip.SetTip(item, f);
                item.Click += (_, _) => _vm.OpenFolderCommand.Execute(f);
                open.Items.Add(item);
            }
        var menu = new ContextMenu { Placement = Avalonia.Controls.PlacementMode.Bottom };
        menu.Items.Add(open);
        menu.Open(target);
    }

    string ShortPath(string f)
    {
        var rel = Path.GetRelativePath(_vm!.Root, f);
        return rel.StartsWith("..", StringComparison.Ordinal) ? f : rel;
    }

    // ── Tuşlar ───────────────────────────────────────────────────

    /// <summary>
    /// Odak ay görünümünün dışındaysa (ör. üst çubuktaki Ana ekran'a basılıp "Hayır" denince) tuşlar yine buraya gelsin:
    /// yoksa Ayıkla'da ← → Delete Esc çalışmaz.
    /// </summary>
    void Window_KeyDown(object? sender, KeyEventArgs e)
    {
        if (!IsEffectivelyVisible || e.Handled || e.Source is TextBox) return;
        if (e.Source is Visual v && (v == this || this.IsVisualAncestorOf(v))) return; // kendi tünel işleyicisi görür
        Root_KeyDown(this, e);
    }

    void Root_KeyDown(object? sender, KeyEventArgs e)
    {
        if (_vm is null || _vm.IsDiscarding || e.Handled) return;
        if (_vm.IsReview)
        {
            if (e.Key == Key.Escape) { _vm.CancelReviewCommand.Execute(null); e.Handled = true; }
            return;
        }
        if (_vm.IsTriage)
        {
            if (TriageKeys?.Invoke(e) == true) e.Handled = true;
            return;
        }
        if (KeyMap.IsDelete(e) && _selected is not null) { _vm.ToggleMarkCommand.Execute(_selected); e.Handled = true; }
        else if (e.Key == Key.Enter && _selected is not null) { _vm.StartTriageCommand.Execute(_selected); e.Handled = true; }
        else if (e.Key == Key.Escape) { _vm.BackCommand.Execute(null); e.Handled = true; }
    }
}
