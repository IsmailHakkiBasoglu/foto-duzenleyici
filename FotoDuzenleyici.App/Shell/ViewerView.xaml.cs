using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.App.Shell;

/// <summary>
/// Görüntüleyici: büyük resim (tekerlekle yakınlaştırma, yakınken sürükleyerek kaydırma), sola / sağa sürükleyerek
/// atılsın / kalsın, video, bilgi paneli, seri şeridi, tuşlar, tam ekran. Mantık <see cref="ViewerViewModel"/>'de.
/// </summary>
public partial class ViewerView : UserControl
{
    const double DragThreshold = 0.25;
    const double WheelStep = 1.25;
    const double MaxScale = 8;

    public static readonly DependencyProperty BackTextProperty =
        DependencyProperty.Register(nameof(BackText), typeof(string), typeof(ViewerView), new PropertyMetadata("← Geri (Esc)"));

    /// <summary>Üst çubuktaki geri düğmesi: "← Galeri (Esc)" ya da "← Ay görünümü (Esc)".</summary>
    public string BackText
    {
        get => (string)GetValue(BackTextProperty);
        set => SetValue(BackTextProperty, value);
    }

    /// <summary>Tam ekran penceresindeki kopya: üst çubuk ve panel gizli, Esc / F11 pencereyi kapatır.</summary>
    public bool IsFullscreen { get; init; }

    readonly LargeImage _large = new();
    readonly DispatcherTimer _videoTimer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    readonly DispatcherTimer _sharpen = new() { Interval = TimeSpan.FromMilliseconds(250) };
    ViewerViewModel? _vm;
    Window? _fullscreen;
    double _scale = 1;
    bool _playing, _seeking;
    int _decodedWidth;
    MediaElement? _video;

    /// <summary>İlk videoda kurulur: ağaçta boş bir MediaElement durmasın.</summary>
    MediaElement Video
    {
        get
        {
            if (_video is not null) return _video;
            _video = new MediaElement
            {
                LoadedBehavior = MediaState.Manual,
                UnloadedBehavior = MediaState.Stop,
                ScrubbingEnabled = true,
                Stretch = Stretch.Uniform,
            };
            _video.MediaOpened += Video_MediaOpened;
            _video.MediaFailed += Video_MediaFailed;
            _video.MediaEnded += Video_MediaEnded;
            VideoHost.Content = _video;
            return _video;
        }
    }

    public ViewerView()
    {
        InitializeComponent();
        DataContextChanged += (_, e) => Attach(e.NewValue as ViewerViewModel);
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible) Dispatcher.BeginInvoke(() => Focus());
            else StopVideo();
        };
        Loaded += (_, _) =>
        {
            if (IsFullscreen) { TopBar.Visibility = Visibility.Collapsed; InfoPanel.Visibility = Visibility.Collapsed; }
        };
        Unloaded += (_, _) => StopVideo();
        _videoTimer.Tick += (_, _) => UpdateVideoTime();
        _sharpen.Tick += (_, _) => { _sharpen.Stop(); Sharpen(); };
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
        Show();
    }

    void Vm_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(ViewerViewModel.Current):
                ResetCard();
                Show();
                if (_vm?.Current is { } c && c.InBurst) Strip.ScrollIntoView(c);
                break;
            case nameof(ViewerViewModel.ShowingRaw):
                Show();
                break;
            case nameof(ViewerViewModel.CanRotate):
            case nameof(ViewerViewModel.RotateReason):
                UpdateRotateTips();
                break;
            case nameof(ViewerViewModel.IsInfoOpen):
                if (IsFullscreen) InfoPanel.Visibility = Visibility.Collapsed;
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
        RotLeft.ToolTip = can ? "Sola döndür (Shift+R)" : why;
        RotRight.ToolTip = can ? "Sağa döndür (R)" : why;
        MirrorBtn.ToolTip = can ? "Aynala (M)" : why;
    }

    // ── Gösterme ─────────────────────────────────────────────────

    int StageWidth(double scale = 1)
    {
        var dpi = VisualTreeHelper.GetDpi(this).DpiScaleX;
        return (int)Math.Min(4000, Math.Max(Stage.ActualWidth, 800) * dpi * scale);
    }

    async void Show()
    {
        Fit();
        UpdateRotateTips();
        if (_vm is not { Current: { } c, DisplayFile: { } file })
        {
            StopVideo();
            Big.Source = null;
            return;
        }
        if (c.IsVideo)
        {
            Big.Source = null;
            BigMissing.Visibility = Visibility.Collapsed;
            LoadVideo(file.Path);
            return;
        }
        StopVideo();
        var shown = (c, file);
        Big.Source = WpfImages.ToBitmap(c.Thumb); // önce küçük resim: anında bir şey görünsün
        BigMissing.Visibility = Visibility.Collapsed;
        int w = StageWidth();
        _decodedWidth = w;
        var img = await _large.Get(file, w);
        if (_vm is null || !ReferenceEquals(_vm.Current, shown.c) || !ReferenceEquals(_vm.DisplayFile, shown.file)) return;
        Big.Source = img ?? WpfImages.ToBitmap(c.Thumb);
        BigMissing.Visibility = img is null && c.Thumb is null
            ? Visibility.Visible : Visibility.Collapsed;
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
        Zoom.ScaleX = Zoom.ScaleY = 1;
        Pan.X = Pan.Y = 0;
        ZoomText.Visibility = Visibility.Collapsed;
    }

    void Stage_MouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (_vm?.Current is null or { IsVideo: true }) return;
        var p = e.GetPosition(Big); // dönüşüm öncesi (resmin kendi) koordinatı
        double s = Math.Clamp(e.Delta > 0 ? _scale * WheelStep : _scale / WheelStep, 1, MaxScale);
        if (s <= 1.0001) { Fit(); e.Handled = true; return; }
        // Fare altındaki nokta yerinde kalsın: ekran = p·s + t.
        Pan.X += p.X * (_scale - s);
        Pan.Y += p.Y * (_scale - s);
        _scale = s;
        Zoom.ScaleX = Zoom.ScaleY = s;
        ZoomText.Text = $"%{s * 100:0}";
        ZoomText.Visibility = Visibility.Visible;
        _sharpen.Stop();
        _sharpen.Start();
        e.Handled = true;
    }

    void Stage_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.WidthChanged && _scale <= 1 && _vm?.Current is { IsVideo: false } && StageWidth() > _decodedWidth * 1.2) Show();
    }

    // ── Sürükleme: yakınken kaydırma, değilse atılsın / kalsın ──

    Point? _dragStart;
    Point _panStart;

    void Stage_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_vm?.Current is null) return;
        Focus();
        if (e.ClickCount == 2) { Fit(); e.Handled = true; return; }
        _dragStart = e.GetPosition(Stage);
        _panStart = new Point(Pan.X, Pan.Y);
        Stage.CaptureMouse();
        e.Handled = true;
    }

    void Stage_MouseMove(object sender, MouseEventArgs e)
    {
        if (_dragStart is not { } start) return;
        var now = e.GetPosition(Stage);
        if (_scale > 1)
        {
            Pan.X = _panStart.X + (now.X - start.X);
            Pan.Y = _panStart.Y + (now.Y - start.Y);
            return;
        }
        double dx = now.X - start.X;
        CardMove.X = dx;
        CardRotate.Angle = dx / Math.Max(Stage.ActualWidth, 1) * 8;
        double t = Math.Min(1, Math.Abs(dx) / Math.Max(Stage.ActualWidth * DragThreshold, 1));
        HintLeft.Opacity = dx < 0 ? t : 0;
        HintRight.Opacity = dx > 0 ? t : 0;
    }

    void Stage_MouseUp(object sender, MouseButtonEventArgs e)
    {
        if (_dragStart is not { } start || _vm is null) return;
        double dx = e.GetPosition(Stage).X - start.X;
        _dragStart = null;
        Stage.ReleaseMouseCapture();
        if (_scale > 1) return;
        if (Math.Abs(dx) >= Stage.ActualWidth * DragThreshold)
        {
            ResetCard();
            if (dx < 0) _vm.DiscardAndNextCommand.Execute(null);
            else _vm.KeepAndNextCommand.Execute(null);
        }
        else SnapBack();
    }

    void Stage_LostMouseCapture(object sender, MouseEventArgs e)
    {
        if (_dragStart is null) return;
        _dragStart = null;
        if (_scale <= 1) SnapBack();
    }

    void SnapBack()
    {
        var d = new Duration(TimeSpan.FromMilliseconds(160));
        CardMove.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, d) { FillBehavior = FillBehavior.Stop });
        CardRotate.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, d) { FillBehavior = FillBehavior.Stop });
        CardMove.X = 0; CardRotate.Angle = 0;
        HintLeft.Opacity = 0; HintRight.Opacity = 0;
    }

    void ResetCard()
    {
        CardMove.BeginAnimation(TranslateTransform.XProperty, null);
        CardRotate.BeginAnimation(RotateTransform.AngleProperty, null);
        CardMove.X = 0; CardRotate.Angle = 0;
        HintLeft.Opacity = 0; HintRight.Opacity = 0;
    }

    void StripItem_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: MonthPhoto p }) _vm?.ShowFrameCommand.Execute(p);
        e.Handled = true;
    }

    void Thumb_Loaded(object sender, RoutedEventArgs e) => ThumbTracker.Attach((FrameworkElement)sender);

    // ── Video ────────────────────────────────────────────────────

    void LoadVideo(string path)
    {
        StopVideo();
        Video.Visibility = Visibility.Visible;
        Video.Volume = Volume.Value;
        Video.Source = new Uri(path);
        Video.Pause(); // ilk kare görünsün, kendiliğinden oynamasın
        ElapsedText.Text = "0:00";
        TotalText.Text = "0:00";
        SetSeek(0);
    }

    void StopVideo()
    {
        _videoTimer.Stop();
        _playing = false;
        PlayButton.Content = "▶";
        if (_video is null) return;
        if (_video.Source is not null)
        {
            _video.Stop();
            _video.Source = null; // dosya bırakılsın
        }
        _video.Visibility = Visibility.Collapsed;
    }

    void TogglePlay()
    {
        if (_vm is not { IsVideo: true, VideoFailed: false }) return;
        if (_playing) { Video.Pause(); _videoTimer.Stop(); }
        else { Video.Play(); _videoTimer.Start(); }
        _playing = !_playing;
        PlayButton.Content = _playing ? "❚❚" : "▶";
    }

    void Play_Click(object sender, RoutedEventArgs e) => TogglePlay();

    void Video_MediaOpened(object sender, RoutedEventArgs e)
    {
        if (Video.NaturalDuration.HasTimeSpan)
        {
            Seek.Maximum = Math.Max(0.1, Video.NaturalDuration.TimeSpan.TotalSeconds);
            TotalText.Text = Time(Video.NaturalDuration.TimeSpan);
        }
    }

    void Video_MediaFailed(object? sender, ExceptionRoutedEventArgs e)
    {
        StopVideo();
        if (_vm is not null) _vm.VideoFailed = true;
    }

    void Video_MediaEnded(object sender, RoutedEventArgs e)
    {
        Video.Pause();
        Video.Position = TimeSpan.Zero;
        _playing = false;
        _videoTimer.Stop();
        PlayButton.Content = "▶";
        UpdateVideoTime();
    }

    void UpdateVideoTime()
    {
        ElapsedText.Text = Time(Video.Position);
        SetSeek(Video.Position.TotalSeconds);
    }

    void SetSeek(double v)
    {
        _seeking = true;
        Seek.Value = v;
        _seeking = false;
    }

    void Seek_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_seeking || _video?.Source is null) return;
        Video.Position = TimeSpan.FromSeconds(e.NewValue);
        ElapsedText.Text = Time(Video.Position);
    }

    void Volume_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_video is null) return;
        _video.Volume = e.NewValue;
        _video.IsMuted = false;
        if (MuteButton is not null) MuteButton.Content = "🔊";
    }

    void Mute_Click(object sender, RoutedEventArgs e)
    {
        Video.IsMuted = !Video.IsMuted;
        MuteButton.Content = Video.IsMuted ? "🔇" : "🔊";
    }

    static string Time(TimeSpan t) =>
        t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{(int)t.TotalMinutes}:{t.Seconds:00}";

    // ── Tuşlar, menü, tam ekran ──────────────────────────────────

    void Root_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (HandleKey(e)) e.Handled = true;
    }

    /// <summary>Görüntüleyicinin tuşları; sahibi (ay görünümü, zaman çizelgesi) pencere tuşlarını buraya yollar.</summary>
    public bool HandleKey(KeyEventArgs e)
    {
        if (_vm is null || _vm.Marks.IsDiscarding || Keyboard.FocusedElement is TextBox) return false;
        bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
        switch (e.Key)
        {
            case Key.Left: _vm.PreviousCommand.Execute(null); break;
            case Key.Right: _vm.NextCommand.Execute(null); break;
            case Key.Home: _vm.FirstCommand.Execute(null); break;
            case Key.End: _vm.LastCommand.Execute(null); break;
            case Key.Up: _vm.BurstPreviousCommand.Execute(null); break;
            case Key.Down: _vm.BurstNextCommand.Execute(null); break;
            case Key.Space:
                if (_vm.IsVideo) TogglePlay(); else _vm.ToggleRawCommand.Execute(null);
                break;
            case Key.Delete: _vm.MarkAndNextCommand.Execute(null); break;
            case Key.R when shift: _vm.RotateLeftCommand.Execute(null); break;
            case Key.R: _vm.RotateRightCommand.Execute(null); break;
            case Key.M: _vm.MirrorCommand.Execute(null); break;
            case Key.I: if (!IsFullscreen) _vm.ToggleInfoCommand.Execute(null); break;
            case Key.F11: ToggleFullscreen(); break;
            case Key.D0 or Key.NumPad0: Fit(); break;
            case Key.Escape:
                if (IsFullscreen) Window.GetWindow(this)?.Close();
                else if (_fullscreen is not null) _fullscreen.Close();
                else _vm.CloseCommand.Execute(null);
                break;
            default: return false;
        }
        return true;
    }

    void Fullscreen_Click(object sender, RoutedEventArgs e) => ToggleFullscreen();

    /// <summary>Kenarlıksız, ekranı kaplayan ayrı pencere; aynı görüntüleyiciye bağlı.</summary>
    void ToggleFullscreen()
    {
        if (IsFullscreen) { Window.GetWindow(this)?.Close(); return; }
        if (_vm is null) return;
        if (_fullscreen is not null) { _fullscreen.Close(); return; }
        StopVideo();
        var view = new ViewerView { IsFullscreen = true, DataContext = _vm };
        var w = new Window
        {
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            WindowState = WindowState.Maximized,
            Background = Brushes.Black,
            Owner = Window.GetWindow(this),
            ShowInTaskbar = false,
            Content = view,
            Title = "Foto Düzenleyici",
        };
        void CloseOnRequest() => w.Close();
        _vm.CloseRequested += CloseOnRequest;
        w.Closed += (_, _) =>
        {
            _vm.CloseRequested -= CloseOnRequest;
            view.DataContext = null;
            _fullscreen = null;
            Show();
            Focus();
        };
        _fullscreen = w;
        w.Show();
        view.Focus();
    }

    void More_Click(object sender, RoutedEventArgs e)
    {
        if (_vm is null) return;
        var menu = new ContextMenu { PlacementTarget = (UIElement)sender, Placement = PlacementMode.Bottom };
        var open = new MenuItem { Header = "Varsayılan uygulamayla aç" };
        open.Click += (_, _) => _vm.OpenDefaultCommand.Execute(null);
        var reveal = new MenuItem { Header = "Gezgin'de göster" };
        reveal.Click += (_, _) => _vm.RevealFileCommand.Execute(null);
        var mark = new MenuItem { Header = _vm.Current?.Marked == true ? "İşareti kaldır (Delete)" : "Atılsın diye işaretle (Delete)" };
        mark.Click += (_, _) => { if (_vm.Current is { } c) c.Marked = !c.Marked; };
        menu.Items.Add(open);
        menu.Items.Add(reveal);
        menu.Items.Add(new Separator());
        menu.Items.Add(mark);
        menu.IsOpen = true;
    }
}
