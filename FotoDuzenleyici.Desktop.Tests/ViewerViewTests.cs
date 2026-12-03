using System.ComponentModel;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.Desktop.Shell;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Tests;

/// <summary>Görüntüleyici (galeriden açılan): gezinme, döndürme, işaretleme, tam ekran, salt okunur disk.</summary>
public class ViewerViewTests : IDisposable
{
    readonly string _root = Path.Combine(Path.GetTempPath(), "fd_avview_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();

    public ViewerViewTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        Directory.CreateDirectory(_root);
        for (int i = 0; i < 3; i++)
        {
            var t = new DateTime(2026, 8, 14, 10, 0, 0).AddHours(i);
            var p = Path.Combine(_root, $"{t:yyyy-MM}", $"p{i}.jpg");
            Directory.CreateDirectory(Path.GetDirectoryName(p)!);
            File.WriteAllBytes(p, TestMedia.Jpeg("FUJIFILM", t, model: "X-T5", orientation: 1));
        }
    }

    public void Dispose()
    {
        KeyMap.MacOverride = null;
        try { Directory.Delete(_root, true); } catch { }
    }

    static void Key(Window w, Key k, RawInputModifiers m = RawInputModifiers.None) => w.KeyPress(k, m, PhysicalKey.None, null);

    /// <summary>Zaman çizelgesi (galeri) → en yeni karenin görüntüleyicisi.</summary>
    (Window W, TimelineViewModel Vm, ViewerViewModel Viewer) Open(bool decodable = false)
    {
        _f.Settings.Stored.TimelineView = "Gallery";
        var vm = new TimelineViewModel(_f.Services, _f.Settings.Stored, _root) { Method = TimelineMethod.CaptureDate };
        _ = vm.CountAsync();
        var w = Ui.Show(new Window { Width = 1100, Height = 800, Content = new TimelinePage { DataContext = vm } });
        Ui.WaitUntil(() => !vm.IsCounting && vm.Gallery is { Months.Count: > 0 });
        if (decodable) // tarihler okunduktan sonra: içerik çözülebilir bir resim olsun
        {
            // Küçük resim yükleyicisi dosyaları okurken üzerine yazılmasın (Windows açık dosyaya yazdırmaz).
            Ui.WaitUntil(() => vm.Gallery.Months[0].Photos.All(p => p.Thumb is not null || p.ThumbFailed));
            foreach (var p in Directory.GetFiles(_root, "*.jpg", SearchOption.AllDirectories))
                File.WriteAllBytes(p, TestImages.PatternJpeg(320, 240, p.Length));
        }
        var first = vm.Gallery!.Months[0].Photos[0];
        vm.Gallery.OpenFileCommand.Execute(first);
        Ui.WaitUntil(() => vm.Viewer is not null && Ui.All<ViewerView>(w).Any(v => v.IsEffectivelyVisible));
        Assert.Contains("← Galeri (Esc)", Ui.Texts(w));
        return (w, vm, vm.Viewer!);
    }

    [AvaloniaFact]
    public void Viewer_RightKey_NextPhoto()
    {
        var (w, _, v) = Open();
        var before = v.Current;
        Snap.Save(w, "viewer");
        Key(w, Avalonia.Input.Key.Right);
        Assert.NotSame(before, v.Current);
        Assert.Equal("2 / 3", v.Position);
        Assert.Contains("2 / 3", Ui.Texts(w));
    }

    [AvaloniaFact]
    public void Viewer_ShowsLargeImage()
    {
        var (w, _, _) = Open(decodable: true);
        var view = Ui.All<ViewerView>(w).Single();
        var big = Ui.All<Image>(view).Single(i => i.Name == "Big");
        Ui.WaitUntil(() => big.Source is { Size.Width: >= 320 });
        Assert.DoesNotContain("Önizleme yok", Ui.Texts(view));
        Snap.Save(w, "viewer-image");
    }

    [AvaloniaFact]
    public void Viewer_R_RotatesAndRefreshesThumb()
    {
        var (w, _, v) = Open();
        var c = v.Current!;
        Ui.WaitUntil(() => c.Thumb is not null || c.ThumbFailed);
        var changed = new List<string?>();
        ((INotifyPropertyChanged)c).PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        Key(w, Avalonia.Input.Key.R);

        Assert.True(v.RotateError is null, v.RotateError);
        Assert.Equal(6, OrientationWriter.Check(c.File.Path).Current);
        Assert.True(changed.Contains(nameof(MonthPhoto.Thumb)) || changed.Contains(nameof(MonthPhoto.ThumbFailed)), "küçük resim yeniden istenmedi");
    }

    [AvaloniaFact]
    public void Viewer_Back_OnMac_MarksAndNext()
    {
        KeyMap.MacOverride = true;
        var (w, _, v) = Open();
        var c = v.Current!;
        Key(w, Avalonia.Input.Key.Back);
        Assert.True(c.Marked);
        Assert.NotSame(c, v.Current);
    }

    [AvaloniaFact]
    public void Viewer_CtrlMetaF_OnMac_Fullscreen()
    {
        KeyMap.MacOverride = true;
        var (w, vm, _) = Open();
        Key(w, Avalonia.Input.Key.F, RawInputModifiers.Control | RawInputModifiers.Meta);
        Assert.Equal(WindowState.FullScreen, w.WindowState);
        Key(w, Avalonia.Input.Key.Escape);
        Assert.NotEqual(WindowState.FullScreen, w.WindowState);
        Assert.NotNull(vm.Viewer); // Esc önce tam ekrandan çıkar, görüntüleyici açık kalır
        Key(w, Avalonia.Input.Key.Escape);
        Assert.Null(vm.Viewer);
    }

    /// <summary>Tam ekrandan sistemin yoluyla çıkılınca (Mac'te yeşil düğme) üst çubuk geri gelir, Esc görüntüleyiciyi kapatır.</summary>
    [AvaloniaFact]
    public void Viewer_FullscreenLeftBySystem_RestoresBars()
    {
        KeyMap.MacOverride = true;
        var (w, vm, _) = Open();
        var top = Ui.All<DockPanel>(w).Single(d => d.Name == "TopBar");
        Key(w, Avalonia.Input.Key.F, RawInputModifiers.Control | RawInputModifiers.Meta);
        Assert.False(top.IsVisible);
        w.WindowState = WindowState.Normal;
        Assert.True(top.IsVisible);
        Key(w, Avalonia.Input.Key.Escape);
        Assert.Null(vm.Viewer);
    }

    [AvaloniaFact]
    public void Viewer_ReadOnlyDisk_RotateTooltipShowsMessage()
    {
        _f.CanWrite = _ => false;
        var (w, _, v) = Open();
        Assert.False(v.CanRotate);
        var rot = Ui.All<Button>(w).Single(b => b.Name == "RotRight");
        Assert.False(rot.IsEnabled);
        Assert.StartsWith(Services.ReadOnlyMessage, ToolTip.GetTip(rot) as string);
    }
}
