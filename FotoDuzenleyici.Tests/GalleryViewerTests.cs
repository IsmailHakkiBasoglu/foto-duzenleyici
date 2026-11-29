using System.Globalization;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Galeride seriler (Serileri topla) ve galeriden açılan görüntüleyici, Gözden geçir, atma.</summary>
public class GalleryViewerTests : IDisposable
{
    readonly string _root = Path.Combine(Path.GetTempPath(), "fd_gv_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();

    public GalleryViewerTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        Directory.CreateDirectory(_root);
    }

    public void Dispose() { try { Directory.Delete(_root, true); } catch { } }

    string Put(string name, DateTime taken, string model = "X-T5")
    {
        var p = Path.Combine(_root, $"{taken:yyyy-MM}", name);
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllBytes(p, TestMedia.Jpeg("FUJIFILM", taken, model: model, orientation: 1));
        return p;
    }

    static readonly DateTime T0 = new(2026, 8, 14, 10, 0, 0);

    /// <summary>Ağustos: 12 karelik seri + 3 tek kare. Temmuz: 1 kare.</summary>
    void Burst12Plus3()
    {
        for (int i = 0; i < 12; i++) Put($"s{i:D2}.jpg", T0.AddSeconds(i));
        Put("x1.jpg", T0.AddHours(1));
        Put("x2.jpg", T0.AddHours(2));
        Put("x3.jpg", T0.AddHours(3));
        Put("j1.jpg", new DateTime(2026, 7, 1, 9, 0, 0));
    }

    MediaCatalog Cat() => CatalogReader.Read(_root, TimelineMethod.CaptureDate);

    async Task<TimelineViewModel> Timeline()
    {
        _f.Settings.Stored.TimelineView = "Gallery";
        var vm = new TimelineViewModel(_f.Services, _f.Settings.Stored, _root);
        vm.Method = TimelineMethod.CaptureDate;
        await vm.CountAsync();
        return vm;
    }

    static GalleryMonth Aug(GalleryViewModel g) => g.Months.Single(m => m.Month == 8);

    // ── Yığın kurma ──────────────────────────────────────────────

    [Fact]
    public void Build_Stacked_OneTilePerBurst_CountUnchanged()
    {
        Burst12Plus3();
        var stacked = Aug(GalleryViewModel.Build(Cat(), KindFilter.Photo, _f.Services, stackBursts: true));
        Assert.Equal(4, stacked.Photos.Count);
        var head = Assert.Single(stacked.Photos, p => p.IsStack);
        Assert.Equal(12, head.StackCount);
        Assert.Equal("×12", head.StackText);
        Assert.Equal("s00.jpg", head.Name);
        Assert.Equal(15, stacked.Files);
        Assert.Equal(15, stacked.All.Count);

        var flat = Aug(GalleryViewModel.Build(Cat(), KindFilter.Photo, _f.Services, stackBursts: false));
        Assert.Equal(15, flat.Photos.Count);
        Assert.Equal(12, flat.Photos.Count(p => p.InBurst));
        Assert.DoesNotContain(flat.Photos, p => p.IsStack);
        Assert.Equal(12, flat.Photos.Count(p => p.ShowBurstDot));
        Assert.DoesNotContain(stacked.Photos, p => p.ShowBurstDot);
        Assert.Equal(15, flat.Files);
    }

    [Fact]
    public void Build_BurstAcrossMonthEnd_SplitPerMonth()
    {
        Put("a.jpg", new DateTime(2026, 8, 31, 23, 59, 59));
        Put("b.jpg", new DateTime(2026, 9, 1, 0, 0, 0));
        Put("c.jpg", new DateTime(2026, 9, 1, 0, 0, 1));
        Put("d.jpg", new DateTime(2026, 9, 1, 0, 0, 2));
        var g = GalleryViewModel.Build(Cat(), KindFilter.Photo, _f.Services, stackBursts: true);
        var sep = g.Months.Single(m => m.Month == 9);
        Assert.Equal(3, Assert.Single(sep.Photos).StackCount);
        Assert.False(Assert.Single(Aug(g).Photos).InBurst);
    }

    // ── Ayar ─────────────────────────────────────────────────────

    [Fact]
    public async Task StackBursts_TogglePersistsAndRebuilds()
    {
        Burst12Plus3();
        var vm = await Timeline();
        Assert.True(vm.StackBursts);
        var before = vm.Gallery;
        Assert.Equal(4, Aug(before!).Photos.Count);

        vm.StackBursts = false;

        Assert.False(_f.Settings.Stored.GalleryStackBursts);
        Assert.NotSame(before, vm.Gallery);
        Assert.Equal(15, Aug(vm.Gallery!).Photos.Count);
    }

    // ── Görüntüleyici ────────────────────────────────────────────

    [Fact]
    public async Task OpenFile_OpensViewerOverWholeArchive()
    {
        Burst12Plus3();
        var vm = await Timeline();
        var x2 = Aug(vm.Gallery!).Photos.Single(p => p.Name == "x2.jpg");
        vm.Gallery!.OpenFileCommand.Execute(x2);

        Assert.NotNull(vm.Viewer);
        Assert.Equal(5, vm.Viewer!.Items.Count); // Ağustos 4 karo + Temmuz 1
        Assert.Same(x2, vm.Viewer.Current);
        Assert.Equal("2 / 5", vm.Viewer.Position); // x3, x2, … (yeniden eskiye)
        Assert.Empty(_f.Shell.Files);
    }

    [Fact]
    public async Task OpenDefault_UsesWindows()
    {
        Burst12Plus3();
        var vm = await Timeline();
        var p = Aug(vm.Gallery!).Photos[0];
        vm.Gallery!.OpenDefaultCommand.Execute(p);
        Assert.Equal([p.File.Path], _f.Shell.Files);
        Assert.Null(vm.Viewer);
    }

    [Fact]
    public async Task CloseWithoutMarks_BackToGallery()
    {
        Burst12Plus3();
        var vm = await Timeline();
        var p = Aug(vm.Gallery!).Photos[0];
        vm.Gallery!.OpenFileCommand.Execute(p);
        vm.Viewer!.NextCommand.Execute(null);
        var last = vm.Viewer.Current;
        vm.Viewer.CloseCommand.Execute(null);

        Assert.Null(vm.Viewer);
        Assert.False(vm.IsGalleryReview);
        Assert.Same(last, vm.LastViewed);
    }

    [Fact]
    public async Task CloseWithMarks_OpensGalleryReview()
    {
        Burst12Plus3();
        var vm = await Timeline();
        vm.Gallery!.OpenFileCommand.Execute(Aug(vm.Gallery).Photos[0]);
        vm.Viewer!.MarkAndNextCommand.Execute(null);
        vm.Viewer.CloseCommand.Execute(null);

        Assert.Null(vm.Viewer);
        Assert.True(vm.IsGalleryReview);
        Assert.Equal(1, vm.GalleryMarks!.ReviewLines.Count);
    }

    [Fact]
    public async Task CancelReview_ReopensViewer()
    {
        Burst12Plus3();
        var vm = await Timeline();
        vm.Gallery!.OpenFileCommand.Execute(Aug(vm.Gallery).Photos[0]);
        vm.Viewer!.MarkAndNextCommand.Execute(null);
        var last = vm.Viewer.Current;
        vm.Viewer.CloseCommand.Execute(null);

        vm.GalleryMarks!.CancelReviewCommand.Execute(null);

        Assert.False(vm.IsGalleryReview);
        Assert.NotNull(vm.Viewer);
        Assert.Same(last, vm.Viewer!.Current);
        Assert.Equal(1, vm.GalleryMarks.MarkedCount);
    }

    [Fact]
    public async Task DropMarks_ClosesReview()
    {
        Burst12Plus3();
        var vm = await Timeline();
        vm.Gallery!.OpenFileCommand.Execute(Aug(vm.Gallery).Photos[0]);
        vm.Viewer!.MarkAndNextCommand.Execute(null);
        vm.Viewer.CloseCommand.Execute(null);
        vm.GalleryMarks!.DropMarksCommand.Execute(null);
        Assert.False(vm.IsGalleryReview);
        Assert.Null(vm.Viewer);
        Assert.Null(vm.LeaveQuestion);
    }

    // ── Atma ─────────────────────────────────────────────────────

    [Fact]
    public async Task GalleryDiscard_RemovedFromCatalogAndCounts()
    {
        Burst12Plus3();
        var vm = await Timeline();
        var x1 = Aug(vm.Gallery!).Photos.Single(p => p.Name == "x1.jpg");
        int before = vm.Table!.Total;
        vm.Gallery!.OpenFileCommand.Execute(x1);
        vm.Viewer!.MarkAndNextCommand.Execute(null);
        vm.Viewer.CloseCommand.Execute(null);

        await vm.GalleryMarks!.DiscardCommand.ExecuteAsync(null);

        Assert.False(File.Exists(x1.File.Path));
        Assert.DoesNotContain(vm.Catalog!.Items, i => i.File.Path == x1.File.Path);
        Assert.Equal(before - 1, vm.Table!.Total);
        Assert.Equal(14, Aug(vm.Gallery!).Files);
        Assert.False(vm.IsGalleryReview);
    }

    [Fact]
    public async Task GalleryDiscard_FilesThatBinRefuses_GoUnderTimelineRoot()
    {
        Burst12Plus3();
        _f.Bin.Can = (_, _) => false;
        var vm = await Timeline();
        var x1 = Aug(vm.Gallery!).Photos.Single(p => p.Name == "x1.jpg");
        vm.Gallery!.OpenFileCommand.Execute(x1);
        vm.Viewer!.MarkAndNextCommand.Execute(null);
        vm.Viewer.CloseCommand.Execute(null);
        await vm.GalleryMarks!.DiscardCommand.ExecuteAsync(null);

        Assert.Single(Directory.GetFiles(Path.Combine(_root, "_Ayiklananlar", Discarder.SubFolder), "x1.jpg", SearchOption.AllDirectories));
    }

    [Fact]
    public async Task GalleryDiscard_Failure_ShownAndStillMarked()
    {
        Burst12Plus3();
        _f.Bin.SendFunc = p => !p.EndsWith("x1.jpg");
        var vm = await Timeline();
        var aug = Aug(vm.Gallery!);
        vm.Gallery!.OpenFileCommand.Execute(aug.Photos.Single(p => p.Name == "x1.jpg"));
        vm.Viewer!.MarkAndNextCommand.Execute(null); // x1 (atılamayacak)
        vm.Viewer.PreviousCommand.Execute(null);
        vm.Viewer.PreviousCommand.Execute(null);
        vm.Viewer.MarkAndNextCommand.Execute(null); // x2 (atılacak)
        vm.Viewer.CloseCommand.Execute(null);
        var marks = vm.GalleryMarks!;
        Assert.Equal(2, marks.MarkedCount);
        await marks.DiscardCommand.ExecuteAsync(null);

        Assert.True(marks.HasFailures);
        Assert.Contains("atılamadı", marks.ResultMessage);
        Assert.True(Aug(vm.Gallery!).Photos.Single(p => p.Name == "x1.jpg").Marked);
        Assert.Equal(1, marks.MarkedCount);

        marks.DismissResultCommand.Execute(null);
        Assert.Null(marks.ResultMessage);
    }

    [Fact]
    public async Task GalleryDiscard_StackHeadRemoved_NextFrameHeads()
    {
        for (int i = 0; i < 4; i++) Put($"s{i}.jpg", T0.AddSeconds(i));
        var vm = await Timeline();
        var head = Assert.Single(Aug(vm.Gallery!).Photos);
        Assert.Equal(4, head.StackCount);
        vm.Gallery!.OpenFileCommand.Execute(head);
        vm.Viewer!.MarkAndNextCommand.Execute(null); // s0
        vm.Viewer.CloseCommand.Execute(null);
        await vm.GalleryMarks!.DiscardCommand.ExecuteAsync(null);

        var after = Assert.Single(Aug(vm.Gallery!).Photos);
        Assert.Equal(3, after.StackCount);
        Assert.Equal("s1.jpg", after.Name);
    }

    // ── Çıkış ────────────────────────────────────────────────────

    [Fact]
    public async Task Leave_WithGalleryMarks_Asks()
    {
        Burst12Plus3();
        var vm = await Timeline();
        vm.Gallery!.OpenFileCommand.Execute(Aug(vm.Gallery).Photos[0]);
        vm.Viewer!.MarkAndNextCommand.Execute(null);
        Assert.Equal("1 dosya atılmak üzere işaretli. Bırakıp çıkılsın mı?", vm.LeaveQuestion);
    }
}
