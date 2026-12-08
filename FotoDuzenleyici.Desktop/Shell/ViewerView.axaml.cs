using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>
/// Görüntüleyici: büyük resim (tekerlekle yakınlaştırma, yakınken sürükleyerek kaydırma), sola / sağa sürükleyerek
/// atılsın / kalsın, bilgi paneli, seri şeridi, tuşlar, tam ekran. Mantık <see cref="ViewerViewModel"/>'de.
/// </summary>
public partial class ViewerView : UserControl
{
    const double DragThreshold = 0.25;
    const double WheelStep = 1.25;
    const double MaxScale = 8;

    public static readonly StyledProperty<string> BackTextProperty =
        AvaloniaProperty.Register<ViewerView, string>(nameof(BackText), "← Geri (Esc)");

    /// <summary>Üst çubuktaki geri düğmesi: "← Galeri (Esc)" ya da "← Ay görünümü (Esc)".</summary>
    public string BackText
    {
        get => GetValue(BackTextProperty);
        set => SetValue(BackTextProperty, value);
    }

    readonly LargeImage _large = new();
    readonly DispatcherTimer _sharpen = new() { Interval = TimeSpan.FromMilliseconds(250) };
    readonly ScaleTransform _zoom = new();
    readonly TranslateTransform _pan = new();
    readonly RotateTransform _cardRotate = new();
    readonly TranslateTransform _cardMove = new();
    ViewerViewModel? _vm;
    double _scale = 1;
    int _decodedWidth;
    WindowState? _beforeFullscreen;
    Window? _fullscreenWindow;

    public ViewerView()
    {
        InitializeComponent();
        Big.RenderTransform = new TransformGroup { Children = { _zoom, _pan } };
        Card.RenderTransform = new TransformGroup { Children = { _cardRotate, _cardMove } };
        DataContextChanged += (_, _) => Attach(DataContext as ViewerViewModel);
        PropertyChanged += (_, e) =>
        {
            if (e.Property == IsVisibleProperty)
            {
                if (IsVisible) Dispatcher.UIThread.Post(() => Focus());
                else { ExitFullscreen(); _player?.Stop(); }
            }
            else if (e.Property == BackTextProperty) BackButton.Content = BackText;
        };
        Unloaded += (_, _) => _player?.Stop();
        _sharpen.Tick += (_, _) => { _sharpen.Stop(); Sharpen(); };
        AddHandler(KeyDownEvent, (_, e) => { if (!e.Handled && HandleKey(e)) e.Handled = true; }, RoutingStrategies.Tunnel);
        Stage.PointerPressed += Stage_PointerPressed;
        Stage.PointerMoved += Stage_PointerMoved;
        Stage.PointerReleased += Stage_PointerReleased;
        Stage.PointerCaptureLost += Stage_PointerCaptureLost;
        Stage.PointerWheelChanged += Stage_PointerWheelChanged;
        Stage.SizeChanged += Stage_SizeChanged;
    }

    public const string VideoPreparingText = "Video oynatıcı hazırlanıyor… (ilk seferde bir dakika sürebilir)";

    /// <summary>VLC'yi veren iş; testler geciktirir.</summary>
    public Func<Task<LibVLCSharp.Shared.LibVLC?>> VideoRuntime { get; set; } = Desktop.Video.VlcRuntime.LoadAsync;

    VideoPlayer? _player;

    /// <summary>İlk videoda kurulur: ağaçta boş bir oynatıcı durmasın.</summary>
    VideoPlayer Video
    {
        get
        {
            if (_player is not null) return _player;
            _player = new VideoPlayer { Runtime = VideoRuntime };
            _player.Prepared += () => BigMissing.IsVisible = false;
            _player.Failed += () => { if (_vm is not null) _vm.VideoFailed = true; };
            VideoHost.Content = _player.Surface;
            VideoBarHost.Content = _player;
            return _player;
        }
    }

    void Attach(ViewerViewModel? vm)
    {
        if (_vm is not null)
        {
            _vm.PropertyChanged -= Vm_PropertyChanged;
            _vm.FileRotated -= Vm_FileRotated;
        }
        _vm = vm;
        _large.Clear();
        if (vm is not null)
        {
            vm.PropertyChanged += Vm_PropertyChanged;
            vm.FileRotated += Vm_FileRotated;
        }
        else ExitFullscreen();
        Show();
    }

    void Vm_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(ViewerViewModel.Current):
                ResetCard();
                Show();
                if (_vm?.Current is { InBurst: true } c) Dispatcher.UIThread.Post(() => Strip.ScrollIntoView(c), DispatcherPriority.Loaded);
                break;
            case nameof(ViewerViewModel.ShowingRaw):
                Show();
                break;
            case nameof(ViewerViewModel.CanRotate):
            case nameof(ViewerViewModel.RotateReason):
                UpdateRotateTips();
                break;
        }
    }

    void Vm_FileRotated(MediaFile f)
    {
        _large.Forget(f.Path);
        if (_vm?.Current is { } c && ReferenceEquals(c.File, f)) ThumbTracker.Refresh(c);
        Show();
    }

    void UpdateRotateTips()
    {
        bool can = _vm?.CanRotate == true;
        string? why = _vm?.RotateReason;
        ToolTip.SetTip(RotLeft, can ? "Sola döndür (Shift+R)" : why);
        ToolTip.SetTip(RotRight, can ? "Sağa döndür (R)" : why);
        ToolTip.SetTip(MirrorBtn, can ? "Aynala (M)" : why);
    }

    // ── Gösterme ─────────────────────────────────────────────────

    int StageWidth(double scale = 1)
    {
        double dpi = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1;
        return (int)Math.Min(4000, Math.Max(Stage.Bounds.Width, 800) * dpi * scale);
    }

    async void Show()
    {
        Fit();
        UpdateRotateTips();
        if (_vm is not { Current: { } c, DisplayFile: { } file })
        {
            _player?.Stop();
            Big.Source = null;
            BigMissing.IsVisible = false;
            return;
        }
        if (c.IsVideo)
        {
            Big.Source = null;
            Video.Load(file.Path);
            BigMissing.Text = VideoPreparingText;
            BigMissing.IsVisible = Video.IsPreparing;
            return;
        }
        _player?.Stop();
        Big.Source = AvaloniaImages.ToBitmap(c.Thumb); // önce küçük resim: anında bir şey görünsün
        BigMissing.IsVisible = false;
        int w = StageWidth();
        _decodedWidth = w;
        var img = await _large.Get(file, w);
        if (_vm is null || !ReferenceEquals(_vm.Current, c) || !ReferenceEquals(_vm.DisplayFile, file)) return;
        Big.Source = img ?? AvaloniaImages.ToBitmap(c.Thumb);
        BigMissing.IsVisible = img is null && c.Thumb is null;
        BigMissing.Text = _vm.ShowingRaw ? "RAW önizlemesi yok" : "Önizleme yok";
        if (_vm.Next1 is { IsVideo: false } next) _ = _large.Get(next.File, w); // sıradakini önceden çöz
    }

    /// <summary>Yakınlaşınca tam boy çözülür (en çok 4000 piksel).</summary>
    async void Sharpen()
    {
        if (_vm is not { Current: { IsVideo: false } c, DisplayFile: { } file } || _scale <= 1) return;
        int w = StageWidth(_scale);
        if (w <= _decodedWidth) return;
        _decodedWidth = w;
        var img = await _large.Get(file, w);
        if (img is not null && ReferenceEquals(_vm?.Current, c) && ReferenceEquals(_vm?.DisplayFile, file)) Big.Source = img;
    }

    // ── Yakınlaştırma ────────────────────────────────────────────

    void Fit()
    {
        _scale = 1;
        _zoom.ScaleX = _zoom.ScaleY = 1;
        _pan.X = _pan.Y = 0;
        ZoomBadge.IsVisible = false;
    }

    void Stage_PointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if (_vm?.Current is null or { IsVideo: true }) return;
        // Resmin dönüşüm öncesi koordinatı: ekran = p·s + t.
        var screen = e.GetPosition(Card);
        var p = new Point((screen.X - _pan.X) / _scale, (screen.Y - _pan.Y) / _scale);
        double s = Math.Clamp(e.Delta.Y > 0 ? _scale * WheelStep : _scale / WheelStep, 1, MaxScale);
        if (s <= 1.0001) { Fit(); e.Handled = true; return; }
        _pan.X += p.X * (_scale - s);
        _pan.Y += p.Y * (_scale - s);
        _scale = s;
        _zoom.ScaleX = _zoom.ScaleY = s;
        ZoomText.Text = $"%{s * 100:0}";
        ZoomBadge.IsVisible = true;
        _sharpen.Stop();
        _sharpen.Start();
        e.Handled = true;
    }

    void Stage_SizeChanged(object? sender, SizeChangedEventArgs e)
    {
        if (e.WidthChanged && _scale <= 1 && _vm?.Current is { IsVideo: false } && StageWidth() > _decodedWidth * 1.2) Show();
    }

    // ── Sürükleme: yakınken kaydırma, değilse atılsın / kalsın ──

    Point? _dragStart;
    Point _panStart;

    void Stage_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_vm?.Current is null || !e.GetCurrentPoint(Stage).Properties.IsLeftButtonPressed) return;
        if (e.Source is Visual v && v.FindAncestorOfType<Button>(includeSelf: true) is not null) return;
        Focus();
        if (e.ClickCount == 2) { Fit(); e.Handled = true; return; }
        _dragStart = e.GetPosition(Stage);
        _panStart = new Point(_pan.X, _pan.Y);
        e.Pointer.Capture(Stage);
        e.Handled = true;
    }

    void Stage_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (_dragStart is not { } start) return;
        var now = e.GetPosition(Stage);
        if (_scale > 1)
        {
            _pan.X = _panStart.X + (now.X - start.X);
            _pan.Y = _panStart.Y + (now.Y - start.Y);
            return;
        }
        double dx = now.X - start.X;
        _cardMove.X = dx;
        _cardRotate.Angle = dx / Math.Max(Stage.Bounds.Width, 1) * 8;
        double t = Math.Min(1, Math.Abs(dx) / Math.Max(Stage.Bounds.Width * DragThreshold, 1));
        HintLeft.Opacity = dx < 0 ? t : 0;
        HintRight.Opacity = dx > 0 ? t : 0;
    }

    void Stage_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_dragStart is not { } start || _vm is null) return;
        double dx = e.GetPosition(Stage).X - start.X;
        _dragStart = null; // önce: yakalamanın bırakılması PointerCaptureLost'u çağırır
        e.Pointer.Capture(null);
        if (_scale > 1) return;
        ResetCard();
        if (Math.Abs(dx) >= Stage.Bounds.Width * DragThreshold)
        {
            if (dx < 0) _vm.DiscardAndNextCommand.Execute(null);
            else _vm.KeepAndNextCommand.Execute(null);
        }
    }

    void Stage_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (_dragStart is null) return;
        _dragStart = null;
        if (_scale <= 1) ResetCard();
    }

    void ResetCard()
    {
        _cardMove.X = 0;
        _cardRotate.Angle = 0;
        HintLeft.Opacity = 0;
        HintRight.Opacity = 0;
    }

    void StripItem_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if ((sender as Control)?.DataContext is MonthPhoto p) _vm?.ShowFrameCommand.Execute(p);
        e.Handled = true;
    }

    void Thumb_Loaded(object? sender, RoutedEventArgs e) => ThumbTracker.Attach((Control)sender!);

    // ── Tuşlar, menü, tam ekran ──────────────────────────────────

    /// <summary>Görüntüleyicinin tuşları; sahibi (ay görünümü, zaman çizelgesi) pencere tuşlarını buraya yollar.</summary>
    public bool HandleKey(KeyEventArgs e)
    {
        if (_vm is null || _vm.Marks.IsDiscarding || e.Source is TextBox) return false;
        if (KeyMap.IsDelete(e)) { _vm.MarkAndNextCommand.Execute(null); return true; }
        if (KeyMap.IsFullscreen(e)) { ToggleFullscreen(); return true; }
        bool shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        if ((e.KeyModifiers & ~KeyModifiers.Shift) != KeyModifiers.None) return false; // ⌘R gibi kısayollar bizim değil
        switch (e.Key)
        {
            case Key.Left: _vm.PreviousCommand.Execute(null); break;
            case Key.Right: _vm.NextCommand.Execute(null); break;
            case Key.Home: _vm.FirstCommand.Execute(null); break;
            case Key.End: _vm.LastCommand.Execute(null); break;
            case Key.Up: _vm.BurstPreviousCommand.Execute(null); break;
            case Key.Down: _vm.BurstNextCommand.Execute(null); break;
            case Key.Space:
                if (_vm.IsVideo) _player?.TogglePlay(); else _vm.ToggleRawCommand.Execute(null);
                break;
            case Key.R when shift: _vm.RotateLeftCommand.Execute(null); break;
            case Key.R: _vm.RotateRightCommand.Execute(null); break;
            case Key.M: _vm.MirrorCommand.Execute(null); break;
            case Key.I: if (_beforeFullscreen is null) _vm.ToggleInfoCommand.Execute(null); break;
            case Key.D0 or Key.NumPad0: Fit(); break;
            case Key.Escape:
                if (_beforeFullscreen is not null) ExitFullscreen();
                else _vm.CloseCommand.Execute(null);
                break;
            default: return false;
        }
        return true;
    }

    void Fullscreen_Click(object? sender, RoutedEventArgs e) => ToggleFullscreen();

    /// <summary>Pencere tam ekrana geçer; üst çubuk ve bilgi paneli gizlenir. Esc ya da kısayol geri alır.</summary>
    void ToggleFullscreen()
    {
        if (_beforeFullscreen is not null) { ExitFullscreen(); return; }
        if (_vm is null || TopLevel.GetTopLevel(this) is not Window w) return;
        _beforeFullscreen = w.WindowState;
        _fullscreenWindow = w;
        w.WindowState = WindowState.FullScreen;
        w.PropertyChanged += Window_PropertyChanged;
        TopBar.IsVisible = false;
        InfoHost.IsVisible = false;
        Focus();
    }

    /// <summary>Tam ekrandan sistemin yoluyla çıkıldı (Mac'te yeşil düğme): çubuklar geri gelir.</summary>
    void Window_PropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == Window.WindowStateProperty && sender is Window { WindowState: not WindowState.FullScreen })
            EndFullscreen(restoreState: false);
    }

    void ExitFullscreen() => EndFullscreen(restoreState: true);

    void EndFullscreen(bool restoreState)
    {
        if (_beforeFullscreen is not { } before) return;
        _beforeFullscreen = null;
        if (_fullscreenWindow is { } w)
        {
            w.PropertyChanged -= Window_PropertyChanged;
            if (restoreState) w.WindowState = before;
        }
        _fullscreenWindow = null;
        TopBar.IsVisible = true;
        InfoHost.IsVisible = true;
    }

    void More_Click(object? sender, RoutedEventArgs e)
    {
        if (_vm is null || sender is not Control target) return;
        var menu = new ContextMenu { Placement = PlacementMode.Bottom };
        var open = new MenuItem { Header = "Varsayılan uygulamayla aç" };
        open.Click += (_, _) => _vm.OpenDefaultCommand.Execute(null);
        var reveal = new MenuItem { Header = Words.RevealInFileManager };
        reveal.Click += (_, _) => _vm.RevealFileCommand.Execute(null);
        var mark = new MenuItem
        {
            Header = _vm.Current?.Marked == true ? $"İşareti kaldır ({Words.DeleteKey})" : $"Atılsın diye işaretle ({Words.DeleteKey})",
        };
        mark.Click += (_, _) => { if (_vm.Current is { } c) c.Marked = !c.Marked; };
        menu.Items.Add(open);
        menu.Items.Add(reveal);
        menu.Items.Add(new Separator());
        menu.Items.Add(mark);
        menu.Open(target);
    }
}
