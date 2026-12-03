using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>
/// Sürekli galeri. Mantık <see cref="GalleryViewModel"/> ve <see cref="GalleryLayout"/>'ta; burada yalnız görünüm
/// işleri: genişliğe göre satırlara bölmek, zaman çubuğunu kaydırmayla eşlemek, seçim ve tuşlar. Galeri yeniden
/// kurulunca (süzgeç, Yeniden tara, ay görünümünde atma) görünen ay korunur.
/// </summary>
public partial class GalleryView : UserControl
{
    public const double TileWidth = 132;
    public const double TileHeight = 100;
    public const double HeaderHeight = 40;
    public const double RowHeight = TileHeight + 4;
    const double TileStride = TileWidth + 4;

    GalleryViewModel? _vm;
    GalleryLayout? _layout;
    ScrollViewer? _sv;
    int _columns;
    MonthPhoto? _selected;
    /// <summary>Yeniden kurulumda geri dönülecek yer: ay ve ayın başlığından uzaklık.</summary>
    (int Year, int Month, double Delta)? _anchor;

    public GalleryView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => Attach(DataContext as GalleryViewModel);
        Scrubber.Scrubbed += o => { if (_sv is not null) _sv.Offset = new Vector(_sv.Offset.X, o); };
        Scrubber.DragStarted += () => ThumbTracker.Pause(true);
        Scrubber.DragEnded += () => ThumbTracker.Pause(false);
        List.SizeChanged += List_SizeChanged;
        List.TemplateApplied += (_, _) => Dispatcher.UIThread.Post(FindScroller, DispatcherPriority.Loaded);
        AddHandler(KeyDownEvent, Root_KeyDown, RoutingStrategies.Tunnel);
        PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty && IsVisible) Dispatcher.UIThread.Post(() => Focus());
        };
    }

    void FindScroller()
    {
        if (_sv is not null) return;
        _sv = List.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
        if (_sv is null) return;
        _sv.ScrollChanged += Sv_ScrollChanged;
        SyncScrubber();
    }

    void Attach(GalleryViewModel? vm)
    {
        _anchor ??= CurrentAnchor();
        _vm = vm;
        Select(null);
        Rebuild();
    }

    int Columns() => Math.Max(1, (int)((List.Bounds.Width - 12) / TileStride));

    void Rebuild()
    {
        _columns = Columns();
        _layout = _vm is null ? null : GalleryLayout.Build(_vm.Months, _columns, HeaderHeight, RowHeight);
        List.ItemsSource = _layout?.Rows;
        var anchor = _anchor;
        _anchor = null;
        Dispatcher.UIThread.Post(() =>
        {
            FindScroller();
            if (anchor is { } a && _layout is not null && _sv is not null)
            {
                int row = -1;
                for (int i = 0; i < _layout.Rows.Count; i++)
                    if (_layout.Rows[i] is GalleryHeaderRow h && h.Month.Year == a.Year && h.Month.Month == a.Month) { row = i; break; }
                if (row >= 0) _sv.Offset = new Vector(0, _layout.OffsetOfRow(row) + a.Delta);
            }
            SyncScrubber();
        }, DispatcherPriority.Loaded);
    }

    (int, int, double)? CurrentAnchor()
    {
        if (_layout is null || _sv is null || _layout.MonthAtOffset(_sv.Offset.Y) is not { } m) return null;
        for (int i = 0; i < _layout.Rows.Count; i++)
            if (_layout.Rows[i] is GalleryHeaderRow h && h.Month == m) return (m.Year, m.Month, _sv.Offset.Y - _layout.OffsetOfRow(i));
        return null;
    }

    void SyncScrubber() => Scrubber.SetLayout(_layout, _sv?.Viewport.Height ?? List.Bounds.Height, _sv?.Offset.Y ?? 0);

    void List_SizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (e.WidthChanged && Columns() != _columns)
        {
            _anchor = CurrentAnchor();
            Rebuild();
        }
        else SyncScrubber();
    }

    void Sv_ScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (e.ViewportDelta.Y != 0 || e.ExtentDelta.Y != 0) SyncScrubber();
        else if (!Scrubber.IsDragging && _sv is not null) Scrubber.SetOffset(_sv.Offset.Y);
    }

    // ── Seçim, açma ─────────────────────────────────────────────

    void Select(MonthPhoto? p)
    {
        if (_selected is not null) _selected.IsSelected = false;
        _selected = p;
        if (p is not null) p.IsSelected = true;
    }

    void Tile_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if ((sender as Control)?.DataContext is not MonthPhoto p || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        Select(p);
        Focus();
        if (e.ClickCount == 2) _vm?.OpenFileCommand.Execute(p);
        e.Handled = true;
    }

    static MonthPhoto? PhotoOf(object? sender) => (sender as MenuItem)?.DataContext as MonthPhoto;

    void ViewMenu_Click(object? sender, RoutedEventArgs e) => _vm?.OpenFileCommand.Execute(PhotoOf(sender));
    void OpenMenu_Click(object? sender, RoutedEventArgs e) => _vm?.OpenDefaultCommand.Execute(PhotoOf(sender));

    void MonthMenu_Click(object? sender, RoutedEventArgs e)
    {
        if (PhotoOf(sender) is not { } p || _vm is null) return;
        _vm.OpenMonthCommand.Execute(_vm.Months.FirstOrDefault(m => m.Photos.Contains(p)));
    }

    /// <summary>Görüntüleyiciden dönünce: son bakılan kare (ya da onun yığını) seçilir ve görünür yapılır.</summary>
    public void Reveal(MonthPhoto? p)
    {
        if (p is null || _layout is null) return;
        for (int i = 0; i < _layout.Rows.Count; i++)
        {
            if (_layout.Rows[i] is not GalleryTileRow row) continue;
            var tile = row.Photos.FirstOrDefault(t => ReferenceEquals(t, p) || (t.IsStack && t.Burst.Contains(p)));
            if (tile is null) continue;
            Select(tile);
            List.ScrollIntoView(i);
            Dispatcher.UIThread.Post(() => Focus(), DispatcherPriority.Loaded);
            return;
        }
    }

    void Thumb_Loaded(object? sender, RoutedEventArgs e) => ThumbTracker.Attach((Control)sender!);

    void Root_KeyDown(object? sender, KeyEventArgs e)
    {
        if (_sv is null) return;
        switch (e.Key)
        {
            case Key.Home: _sv.ScrollToHome(); break;
            case Key.End: _sv.ScrollToEnd(); break;
            case Key.PageDown: _sv.PageDown(); break;
            case Key.PageUp: _sv.PageUp(); break;
            case Key.Enter when _selected is not null: _vm?.OpenFileCommand.Execute(_selected); break;
            default: return;
        }
        e.Handled = true;
    }
}
