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
}
