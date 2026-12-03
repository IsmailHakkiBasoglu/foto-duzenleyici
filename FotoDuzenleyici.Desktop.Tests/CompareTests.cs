using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.Desktop;
using FotoDuzenleyici.Desktop.Shell;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Tests;

/// <summary>Karşılaştırma penceresi (klavye) ve Benzerler bölümünden açılması.</summary>
public class CompareTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_avcmp_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();
    readonly ReviewStore _store;

    public CompareTests()
    {
        Directory.CreateDirectory(_tmp);
        _store = new ReviewStore(Path.Combine(_tmp, "k.json"));
    }
    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    MediaFile Photo(string name, int seed)
    {
        var p = Path.Combine(_tmp, name);
        File.WriteAllBytes(p, TestImages.PatternJpeg(64, 48, seed));
        return new MediaFile { Path = p, Kind = FileKind.Photo, Width = 64, Height = 48 };
    }

    List<SimilarGroupState> Groups(int count)
    {
        var src = Enumerable.Range(0, count).Select(i => new SimilarGroup
        {
            Members = new() { Photo($"g{i}a.jpg", i * 3), Photo($"g{i}b.jpg", i * 3 + 1), Photo($"g{i}c.jpg", i * 3 + 2) },
            Kind = SimilarKind.Burst,
        });
        var groups = SimilarGroupState.FromGroups(src.ToList());
        foreach (var r in groups.SelectMany(g => g.Rows)) r.StoreKey = r.Name;
        foreach (var g in groups) g.Restore(_store);
        return groups;
    }

    static void Key(Window w, Key k) => w.KeyPress(k, RawInputModifiers.None, PhysicalKey.None, null);

    /// <summary>Modal pencere açılınca (iç içe döngüde) <paramref name="act"/> çalışır.</summary>
    Exception? _inner;

    void WhenOpen(Action<CompareWindow> act)
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(10) };
        t.Tick += (_, _) =>
        {
            if (WindowStack.Top is not CompareWindow { IsVisible: true } w) return;
            t.Stop();
            try { act(w); } catch (Exception ex) { _inner = ex; w.Close(); }
        };
        t.Start();
    }

    [AvaloniaFact]
    public void Compare_Keys_NavigateAndFinish()
    {
        var groups = Groups(3);
        int changed = 0;
        var main = Ui.Show(new Window { Width = 800, Height = 600 });
        WhenOpen(w =>
        {
            Assert.Contains("Grup 1 / 3", Ui.Texts(w).First(s => s.StartsWith("Grup")));
            Key(w, Avalonia.Input.Key.Right);
            Key(w, Avalonia.Input.Key.Right);
            Assert.StartsWith("Grup 3 / 3", Ui.Texts(w).First(s => s.StartsWith("Grup")));
            Snap.Save(w, "compare");
            Key(w, Avalonia.Input.Key.Enter);
        });

        var (current, finished) = new AvaloniaCompare().Open(groups, 0, _store, () => changed++);

        if (_inner is not null) throw new Exception("pencere içinde", _inner);
        Assert.True(finished);
        Assert.Same(groups[2], current);
        Assert.True(groups[2].Reviewed);
        Assert.Equal(1, changed);
        Assert.True(main.IsEnabled);
    }

    [AvaloniaFact]
    public void Compare_Digit_PicksFrame()
    {
        var groups = Groups(1);
        var w = Ui.Show(new CompareWindow(groups, 0, _store, () => { }));
        var rows = groups[0].Rows;

        Key(w, Avalonia.Input.Key.D2);
        Assert.False(rows[1].Keep);
        Assert.True(rows[0].Keep && rows[2].Keep);

        Key(w, Avalonia.Input.Key.D2);
        Assert.True(rows[1].Keep);

        Key(w, Avalonia.Input.Key.Escape);
        Assert.False(w.IsVisible);
        Assert.False(w.FinishedAll);
    }

    sealed class RecordingCompare : ICompare
    {
        public int Opened, Start = -1;
        public (SimilarGroupState Current, bool FinishedAll) Open(IReadOnlyList<SimilarGroupState> groups, int start, ReviewStore store, Action changed)
        {
            Opened++; Start = start;
            return (groups[start], false);
        }
    }

    [AvaloniaFact]
    public void Similar_Enter_OpensCompare()
    {
        var cmp = new RecordingCompare();
        var saver = new ReviewSaver(_store, (_, _) => new NoOp(), _ => { });
        var vm = new SimilarReviewViewModel(Groups(2), true, saver, _f.Services with { Compare = cmp }, () => { }, _ => { });
        var w = Ui.Show(new Window { Width = 1000, Height = 700, Content = new SimilarSection { DataContext = vm } });
        Snap.Save(w, "similar");

        var list = Ui.All<ListBox>(w).Single(l => l.Name == "List");
        vm.Selected = vm.Visible[1];
        Dispatcher.UIThread.RunJobs();
        Assert.True(list.ContainerFromIndex(1)!.Focus(), "odak");
        Key(w, Avalonia.Input.Key.Enter);

        Assert.Equal(1, cmp.Opened);
        Assert.Equal(1, cmp.Start);
    }

    sealed class NoOp : IDisposable { public void Dispose() { } }
}
