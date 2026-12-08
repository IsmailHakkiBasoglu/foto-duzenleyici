using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.Desktop.Shell;
using FotoDuzenleyici.Desktop.Video;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Tests;

/// <summary>LibVLC ile video: küçük resim, oynatma, oynatılamayan dosya, Space.</summary>
public class VideoTests : IDisposable
{
    readonly string _root = Path.Combine(Path.GetTempPath(), "fd_avvid_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();
    static string Sample => Path.Combine(AppContext.BaseDirectory, "Data", "kisa.mp4");

    public VideoTests() => Directory.CreateDirectory(_root);
    public void Dispose() { try { Directory.Delete(_root, true); } catch { } }

    static void Key(Window w, Key k) => w.KeyPress(k, RawInputModifiers.None, PhysicalKey.None, null);

    [Fact]
    public void VlcThumbnail_TestMp4_RedFrame()
    {
        Assert.True(VlcRuntime.Lib is not null, VlcRuntime.Error);
        var img = VlcThumbnails.Get(Sample, 256);
        Assert.NotNull(img);
        int i = (img.Height / 2 * img.Width + img.Width / 2) * 4; // BGRA
        Assert.True(img.Bgra[i + 2] > 200 && img.Bgra[i + 1] < 60, $"orta piksel B{img.Bgra[i]} G{img.Bgra[i + 1]} R{img.Bgra[i + 2]}");
    }

    /// <summary>
    /// VLC'ye verilen tampon: satır genişliği ve satır sayısı 32'nin katı (VLC'nin dönüştürücüsü hizalı yazar; Windows'ta
    /// hizasız tampon taşıp süreci çökertiyordu). Görünen boyut en çok azami genişlik, oran korunur.
    /// </summary>
    [Theory]
    [InlineData(64, 48, 1920, 64, 48)]
    [InlineData(1920, 1080, 1920, 1920, 1080)]
    [InlineData(3840, 2160, 1920, 1920, 1080)]
    [InlineData(1080, 1920, 256, 256, 455)]
    [InlineData(101, 77, 1920, 101, 77)]
    public void VlcFrames_Layout_AlignedBuffer(int w, int h, int max, int ew, int eh)
    {
        var l = VlcFrames.Layout(w, h, max);
        Assert.Equal((ew, eh), (l.Width, l.Height));
        Assert.Equal(0, l.Pitch % 32);
        Assert.Equal(0, l.Lines % 32);
        Assert.True(l.Pitch >= l.Width * 4 && l.Lines >= l.Height);
    }

    [Fact]
    public void VlcThumbnail_Broken_Null()
    {
        var bad = Path.Combine(_root, "bozuk.mp4");
        File.WriteAllBytes(bad, Enumerable.Range(0, 4096).Select(i => (byte)(i * 7)).ToArray());
        Assert.Null(VlcThumbnails.Get(bad, 256));
    }

    [AvaloniaFact]
    public void VideoPlayer_Plays_FirstFrameArrives()
    {
        var player = new VideoPlayer();
        var w = Ui.Show(new Window { Width = 400, Height = 300, Content = new Panel { Children = { player.Surface, player } } });
        player.Load(Sample);
        player.TogglePlay();
        Assert.True(player.IsPlaying);
        Ui.WaitUntil(() => player.FrameCount > 0 && player.Surface.Source is WriteableBitmap, 3);
        player.Stop();
        Assert.False(player.IsPlaying);
        w.Close();
    }

    /// <summary>
    /// VLC'nin ilk yüklenmesi Mac'te 40 sn sürebilir (sistem her kitaplığı denetler): arayüz beklemez, video hazır olunca
    /// açılır; beklerken basılan oynat geçerli kalır.
    /// </summary>
    [AvaloniaFact]
    public void VideoPlayer_SlowRuntime_DoesNotBlockUi()
    {
        var player = new VideoPlayer { Runtime = async () => { await Task.Delay(2000).ConfigureAwait(false); return await VlcRuntime.LoadAsync().ConfigureAwait(false); } };
        var w = Ui.Show(new Window { Width = 400, Height = 300, Content = new Panel { Children = { player.Surface, player } } });
        var sw = System.Diagnostics.Stopwatch.StartNew();
        player.Load(Sample);
        Assert.True(sw.ElapsedMilliseconds < 1000, $"arayüz {sw.ElapsedMilliseconds} ms bekledi");
        Assert.True(player.IsPreparing);
        player.TogglePlay();
        Assert.True(player.IsPlaying);
        Ui.WaitUntil(() => player.FrameCount > 1, 60);
        Assert.False(player.IsPreparing);
        player.Stop();
        w.Close();
    }

    /// <summary>VLC yüklenirken başka dosyaya geçilirse bekleyen video sonradan açılmaz.</summary>
    [AvaloniaFact]
    public void VideoPlayer_StoppedWhilePreparing_DoesNotStart()
    {
        var gate = new TaskCompletionSource<LibVLCSharp.Shared.LibVLC?>();
        var player = new VideoPlayer { Runtime = () => gate.Task };
        bool failed = false, prepared = false;
        player.Failed += () => failed = true;
        player.Prepared += () => prepared = true;
        player.Load(Sample);
        player.Stop();
        Assert.False(player.IsPreparing);
        gate.SetResult(null);
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Assert.False(failed || prepared);
        Assert.False(player.Surface.IsVisible);
    }

    /// <summary>Beklerken görüntüleyicide nedeni yazar; hazır olunca kalkar.</summary>
    [AvaloniaFact]
    public void Video_Preparing_ShowsMessage()
    {
        var gate = new TaskCompletionSource<LibVLCSharp.Shared.LibVLC?>();
        var path = Path.Combine(_root, "kisa.mp4");
        File.Copy(Sample, path);
        var vm = Viewer(path);
        var w = Ui.Show(new Window { Width = 900, Height = 600, Content = new ViewerView { VideoRuntime = () => gate.Task, DataContext = vm } });
        Assert.Contains(ViewerView.VideoPreparingText, Ui.Texts(w));
        gate.SetResult(null); // yüklenemedi
        Ui.WaitUntil(() => vm.VideoFailed);
        Assert.DoesNotContain(ViewerView.VideoPreparingText, Ui.Texts(w));
        w.Close();
    }

    ViewerViewModel Viewer(string path)
    {
        var f = new MediaFile
        {
            Path = path, Size = new FileInfo(path).Length, Kind = FileKind.Video,
            Taken = new DateTime(2026, 8, 14, 10, 0, 0), DateSource = DateSource.Exif,
        };
        var items = new List<MonthPhoto> { new(f, Array.Empty<MediaFile>(), false) };
        var marks = new MarkSession(_f.Services, _root, _root + "_log", () => items);
        marks.Refresh();
        return new ViewerViewModel(_f.Services, _f.Settings.Stored, items, items[0], marks, _root, _ => MediaDetails.Empty);
    }

    [AvaloniaFact]
    public void Video_Unplayable_ShowsOpenDefault()
    {
        var bad = Path.Combine(_root, "bozuk.mp4");
        File.WriteAllBytes(bad, Enumerable.Range(0, 4096).Select(i => (byte)(i * 7)).ToArray());
        var vm = Viewer(bad);
        var w = Ui.Show(new Window { Width = 900, Height = 600, Content = new ViewerView { DataContext = vm } });
        Ui.WaitUntil(() => vm.VideoFailed, 10);
        Assert.Contains("Varsayılan uygulamayla aç", Ui.All<Button>(w).Where(b => b.IsEffectivelyVisible).Select(Ui.Text));
        Snap.Save(w, "video-failed");
        w.Close();
    }

    [AvaloniaFact]
    public void Video_SpaceTogglesPlay()
    {
        var path = Path.Combine(_root, "kisa.mp4");
        File.Copy(Sample, path);
        var vm = Viewer(path);
        var view = new ViewerView { DataContext = vm };
        var w = Ui.Show(new Window { Width = 900, Height = 600, Content = view });
        var player = Ui.All<VideoPlayer>(w).Single();
        Assert.True(player.IsEffectivelyVisible);
        view.Focus();
        Key(w, Avalonia.Input.Key.Space);
        Assert.True(player.IsPlaying);
        Key(w, Avalonia.Input.Key.Space);
        Assert.False(player.IsPlaying);
        Assert.False(vm.VideoFailed);
        w.Close();
    }

    /// <summary>Tek dosyalı Windows paketinde LibVLCSharp kendi yerini bulamaz: klasör uygulamanın yanından verilir.</summary>
    [Fact]
    public void VlcDirectory_FoundNextToApp_OnlyWhenPresent()
    {
        var dir = Directory.CreateTempSubdirectory("fd-vlc-").FullName;
        try
        {
            Assert.Null(VlcRuntime.WindowsDirectory(dir, Architecture.X64));
            var vlc = Directory.CreateDirectory(Path.Combine(dir, "libvlc", "win-x64")).FullName;
            Assert.Equal(vlc, VlcRuntime.WindowsDirectory(dir, Architecture.X64));
            Assert.Null(VlcRuntime.WindowsDirectory(dir, Architecture.Arm64));
        }
        finally { Directory.Delete(dir, true); }
    }
}
