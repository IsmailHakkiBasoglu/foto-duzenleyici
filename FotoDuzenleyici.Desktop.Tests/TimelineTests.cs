using System.Globalization;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.Desktop.Shell;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Tests;

/// <summary>Zaman çizelgesi sayfası: sanallaştırılmış galeri, görüntüleyiciyi açma, görünüm seçimi, Gözden geçir.</summary>
public class TimelineTests : IDisposable
{
    readonly string _root = Path.Combine(Path.GetTempPath(), "fd_avtl_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();

    public TimelineTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        Directory.CreateDirectory(_root);
    }

    public void Dispose() { try { Directory.Delete(_root, true); } catch { } }

    static void Key(Window w, Key k) => w.KeyPress(k, RawInputModifiers.None, PhysicalKey.None, null);

    void Put(string name, DateTime taken)
    {
        var p = Path.Combine(_root, $"{taken:yyyy-MM}", name);
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllBytes(p, TestMedia.Jpeg("FUJIFILM", taken, model: "X-T5", orientation: 1));
    }

    /// <summary>Sayılmış zaman çizelgesi, galeri görünümünde, pencerede.</summary>
    (Window W, TimelineViewModel Vm) Counted(int photos = 3)
    {
        for (int i = 0; i < photos; i++) Put($"p{i}.jpg", new DateTime(2026, 8, 14, 10, 0, 0).AddHours(i));
        _f.Settings.Stored.TimelineView = "Gallery";
        var vm = new TimelineViewModel(_f.Services, _f.Settings.Stored, _root) { Method = TimelineMethod.CaptureDate };
        _ = vm.CountAsync();
        var w = Ui.Show(new Window { Width = 1100, Height = 800, Content = new TimelinePage { DataContext = vm } });
        Ui.WaitUntil(() => !vm.IsCounting && vm.Gallery is not null);
        Ui.WaitUntil(() => Ui.All<GalleryView>(w).Any() && Ui.All<Border>(w).Any(b => b.DataContext is MonthPhoto));
        return (w, vm);
    }

    [AvaloniaFact]
    public void Gallery_10000Photos_RealizesFewRows()
    {
        var items = new List<CatalogItem>();
        for (int i = 0; i < 10_000; i++)
        {
            var t = new DateTime(2026, 12, 1).AddHours(-i * 7);
            items.Add(new CatalogItem(new MediaFile { Path = $"/yok/{t:yyyy-MM}/f{i}.jpg", Kind = FileKind.Photo, Taken = t, DateSource = DateSource.Exif },
                t.Year, t.Month, $"/yok/{t:yyyy-MM}", false));
        }
        var cat = new MediaCatalog("/yok", TimelineMethod.CaptureDate, items, new TimelineResult { Root = "/yok" });
        var g = GalleryViewModel.Build(cat, KindFilter.Photo, _f.Services);
        var w = Ui.Show(new Window { Width = 1000, Height = 700, Content = new GalleryView { DataContext = g } });
        Ui.WaitUntil(() => Ui.All<ListBoxItem>(w).Any());
        Snap.Save(w, "gallery");

        var realized = Ui.All<ListBoxItem>(w).Count();
        Assert.InRange(realized, 1, 59);
        Assert.Contains(Ui.Texts(w), t => t.StartsWith("Aralık 2026 · "));
    }

    [AvaloniaFact]
    public void Gallery_Enter_OpensViewer()
    {
        var (w, vm) = Counted();
        var tile = Ui.All<Border>(w).First(b => b.DataContext is MonthPhoto && b.ContextMenu is not null);
        Ui.Click(tile);
        Assert.True(((MonthPhoto)tile.DataContext!).IsSelected);
        Key(w, Avalonia.Input.Key.Enter);
        Assert.NotNull(vm.Viewer);
        Assert.Same(tile.DataContext, vm.Viewer!.Current);
    }

    [AvaloniaFact]
    public void Timeline_GalleryTableToggle_Remembered()
    {
        var (w, vm) = Counted();
        int before = _f.Settings.Saves;
        Ui.Click(Ui.All<RadioButton>(w).Single(r => r.Content as string == "Tablo"));
        Assert.Equal(TimelineViewKind.Table, vm.View);
        Assert.True(_f.Settings.Saves > before);
        Assert.Equal("Table", _f.Settings.Stored.TimelineView);
        Ui.WaitUntil(() => vm.Table is not null);
        Snap.Save(w, "timeline-table");
        Assert.Contains("Oca", Ui.Texts(w));
    }

    [AvaloniaFact]
    public void GalleryDiscard_Escape_CancelsReview()
    {
        var (w, vm) = Counted();
        vm.Gallery!.OpenFileCommand.Execute(vm.Gallery.VisiblePhotos[0]);
        vm.Viewer!.MarkAndNextCommand.Execute(null);
        vm.Viewer!.CloseCommand.Execute(null);
        Assert.True(vm.IsGalleryReview);
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Atılacaklar — galeriden"));
        Snap.Save(w, "gallery-review");

        Key(w, Avalonia.Input.Key.Escape);

        Assert.False(vm.IsGalleryReview);
    }
}
