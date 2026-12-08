using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using FotoDuzenleyici.Desktop.Video;
using LibVLCSharp.Shared;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>
/// Görüntüleyicinin video oynatıcısı (LibVLC). Kareler <see cref="Surface"/>'e çizilir; bu denetim alt çubuktaki
/// düğmelerdir. Açılınca ilk kare görünür, kendiliğinden oynamaz. Dosya açılamazsa <see cref="Failed"/>.
/// </summary>
public partial class VideoPlayer : UserControl
{
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    MediaPlayer? _mp;
    Media? _media;
    VlcFrames? _frames;
    WriteableBitmap? _bmp;
    int _gen, _shown;
    bool _seeking, _primed, _wantPlay, _ended, _muted;

    public VideoPlayer()
    {
        InitializeComponent();
        _timer.Tick += (_, _) => UpdateTime();
        Seek.ValueChanged += Seek_ValueChanged;
        Volume.ValueChanged += Volume_ValueChanged;
    }

    /// <summary>Videonun çizildiği resim: görüntüleyici sahnesine konur.</summary>
    public Image Surface { get; } = new() { Stretch = Stretch.Uniform, IsVisible = false };

    public bool IsPlaying { get; private set; }

    /// <summary>Ekrana alınan kare sayısı.</summary>
    public int FrameCount => _shown;

    /// <summary>VLC'yi veren iş; testler geciktirir.</summary>
    public Func<Task<LibVLC?>> Runtime { get; set; } = VlcRuntime.LoadAsync;

    /// <summary>VLC henüz yükleniyor; bitince video kendiliğinden açılır.</summary>
    public bool IsPreparing { get; private set; }

    /// <summary>Bekleme bitti (video açılıyor ya da <see cref="Failed"/> gelecek).</summary>
    public event Action? Prepared;

    public event Action? Failed;

    public void Load(string path)
    {
        Stop();
        int gen = ++_gen;
        _primed = _wantPlay = _ended = false;
        ElapsedText.Text = TotalText.Text = "0:00";
        SetSeek(0);
        var runtime = Runtime();
        if (runtime.IsCompleted) { Open(runtime, path, gen); return; }
        IsPreparing = true;
        runtime.ContinueWith(t => Dispatcher.UIThread.Post(() =>
        {
            if (gen != _gen) return; // bu arada başka dosyaya geçildi
            IsPreparing = false;
            Prepared?.Invoke();
            Open(t, path, gen);
        }), TaskScheduler.Default);
    }

    void Open(Task<LibVLC?> runtime, string path, int gen)
    {
        if (!runtime.IsCompletedSuccessfully || runtime.Result is not { } lib) { OnFailed(gen); return; }
        try
        {
            _media = new Media(lib, path, FromType.FromPath);
            _mp = new MediaPlayer(_media) { Volume = (int)(Volume.Value * 100) };
            _frames = new VlcFrames();
            _frames.Attach(_mp);
            _frames.Displayed += () => Dispatcher.UIThread.Post(() => OnFrame(gen));
            _mp.EncounteredError += (_, _) => Dispatcher.UIThread.Post(() => OnFailed(gen));
            _mp.EndReached += (_, _) => Dispatcher.UIThread.Post(() => OnEnded(gen));
            _mp.LengthChanged += (_, e) =>
            {
                long ms = e.Length;
                Dispatcher.UIThread.Post(() =>
                {
                    if (gen != _gen) return;
                    Seek.Maximum = Math.Max(0.1, ms / 1000.0);
                    TotalText.Text = Time(TimeSpan.FromMilliseconds(ms));
                });
            };
            Surface.IsVisible = true;
            _mp.Mute = true; // ilk kare sessiz alınır
            if (!_mp.Play()) OnFailed(gen);
        }
        catch (Exception)
        {
            OnFailed(gen);
        }
    }

    void OnFrame(int gen)
    {
        if (gen != _gen || _frames is null || _mp is null) return;
        _bmp = _frames.CopyTo(_bmp);
        if (!ReferenceEquals(Surface.Source, _bmp)) Surface.Source = _bmp;
        Surface.InvalidateVisual();
        _shown++;
        if (_primed) return;
        _primed = true;
        if (!_wantPlay) _mp.SetPause(true); // ilk kare görünsün, kendiliğinden oynamasın
        _mp.Mute = _muted;
    }

    void OnFailed(int gen)
    {
        if (gen != _gen) return;
        Stop();
        Failed?.Invoke();
    }

    void OnEnded(int gen)
    {
        if (gen != _gen) return;
        if (_shown == 0) { OnFailed(gen); return; }
        _ended = true;
        _timer.Stop();
        SetPlaying(false);
        SetSeek(0);
        ElapsedText.Text = "0:00";
    }

    public void TogglePlay()
    {
        if (_mp is null && !IsPreparing) return;
        if (IsPlaying)
        {
            _wantPlay = false;
            if (_primed) _mp?.SetPause(true);
            _timer.Stop();
            SetPlaying(false);
            return;
        }
        _wantPlay = true;
        if (_ended)
        {
            _ended = false;
            _mp?.Stop();
            _mp?.Play();
        }
        else if (_primed) _mp?.SetPause(false);
        _timer.Start();
        SetPlaying(true);
    }

    /// <summary>Oynatma durur, dosya bırakılır.</summary>
    public void Stop()
    {
        _gen++;
        IsPreparing = false;
        _timer.Stop();
        SetPlaying(false);
        var (mp, media, frames) = (_mp, _media, _frames);
        _mp = null; _media = null; _frames = null;
        if (mp is not null)
        {
            try { mp.Stop(); } catch (Exception) { }
            mp.Dispose();
        }
        media?.Dispose();
        frames?.Dispose();
        _shown = 0;
        Surface.Source = null;
        Surface.IsVisible = false;
    }

    void SetPlaying(bool on)
    {
        IsPlaying = on;
        PlayButton.Content = on ? "❚❚" : "▶";
    }

    void Play_Click(object? sender, RoutedEventArgs e) => TogglePlay();

    void UpdateTime()
    {
        if (_mp is null) return;
        var t = TimeSpan.FromMilliseconds(Math.Max(0, _mp.Time));
        ElapsedText.Text = Time(t);
        SetSeek(t.TotalSeconds);
    }

    void SetSeek(double v)
    {
        _seeking = true;
        Seek.Value = v;
        _seeking = false;
    }

    void Seek_ValueChanged(object? sender, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (_seeking || _mp is null) return;
        _mp.Time = (long)(e.NewValue * 1000);
        ElapsedText.Text = Time(TimeSpan.FromSeconds(e.NewValue));
    }

    void Volume_ValueChanged(object? sender, Avalonia.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        _muted = false;
        MuteButton.Content = "🔊";
        if (_mp is null) return;
        _mp.Volume = (int)(e.NewValue * 100);
        if (_primed) _mp.Mute = false;
    }

    void Mute_Click(object? sender, RoutedEventArgs e)
    {
        _muted = !_muted;
        MuteButton.Content = _muted ? "🔇" : "🔊";
        if (_mp is not null && _primed) _mp.Mute = _muted;
    }

    static string Time(TimeSpan t) =>
        t.TotalHours >= 1 ? $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}" : $"{(int)t.TotalMinutes}:{t.Seconds:00}";
}
