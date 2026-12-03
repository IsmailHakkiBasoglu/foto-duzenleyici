using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.Desktop.Shell;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Tests;

/// <summary>Yinelenenler ve Kusurlu bölümleri pencerede: tıklama kararı değiştirir, küçük resim yüklenir.</summary>
public class ReviewSectionsTests : IDisposable
{
    readonly string _tmp = Path.Combine(Path.GetTempPath(), "fd_avsec_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();

    public ReviewSectionsTests() => Directory.CreateDirectory(_tmp);
    public void Dispose() { try { Directory.Delete(_tmp, true); } catch { } }

    static Window Host(Control content) => Ui.Show(new Window { Width = 1000, Height = 700, Content = content });

    static MediaFile F(string path, long size, int day) => new()
    {
        Path = path, Size = size, Kind = FileKind.Photo, Created = new DateTime(2024, 1, day),
    };

    [AvaloniaFact]
    public void Duplicates_RowClick_SelectsKeeper()
    {
        var g = new DuplicateGroup
        {
            Keeper = F(Path.Combine(_tmp, "a", "IMG_1.jpg"), 2 * 1048576, 1),
            Copies = new() { F(Path.Combine(_tmp, "b", "IMG_1.jpg"), 2 * 1048576, 2) },
        };
        int changed = 0;
        var vm = new DuplicatesReviewViewModel(DuplicateGroupState.Build(new[] { g }, new PlanOptions { DestinationRoot = _tmp }),
            _f.Services, () => changed++);
        var w = Host(new DuplicatesSection { DataContext = vm });
        Snap.Save(w, "duplicates");

        var other = vm.Groups[0].Rows.Single(r => !r.IsKeeper);
        var radio = Ui.All<RadioButton>(w).Single(r => r.DataContext == other);
        Ui.Click(radio);

        Assert.True(other.IsKeeper);
        Assert.Single(vm.Groups[0].Rows, r => r.IsKeeper);
        Assert.Equal(1, changed);
        Assert.Contains(other.File.Path, Ui.Texts(w));
    }

    FlawedReviewViewModel Flawed(params string[] names)
    {
        var scores = new Dictionary<MediaFile, QualityScore>();
        int day = 1;
        foreach (var n in names)
        {
            var p = Path.Combine(_tmp, n);
            File.WriteAllBytes(p, TestImages.PatternJpeg(64, 48, day));
            scores[new MediaFile { Path = p, Kind = FileKind.Photo, Taken = new DateTime(2024, 3, day++), DateSource = DateSource.Exif }] =
                new QualityScore(5, 120, 0, false);
        }
        var list = FlawedList.Build(scores, Array.Empty<SimilarGroupState>(), 1);
        foreach (var r in list.SelectMany(x => x.Rows)) r.StoreKey = r.Name;
        var saver = new ReviewSaver(new ReviewStore(Path.Combine(_tmp, "k.json")), (_, _) => new NoOp(), _ => { });
        return new FlawedReviewViewModel(list, true, saver, _f.Services, () => { }, _ => { });
    }

    sealed class NoOp : IDisposable { public void Dispose() { } }

    [AvaloniaFact]
    public void Flawed_CardClick_TogglesDecision()
    {
        var vm = Flawed("bulanik.jpg", "ikinci.jpg");
        var w = Host(new FlawedSection { DataContext = vm });
        var cards = Ui.All<FrameCard>(w).ToList();
        Assert.Equal(2, cards.Count);

        var row = (SimilarRow)cards[0].DataContext!;
        Assert.True(row.Keep);
        Ui.Click(cards[0]);
        Assert.False(row.Keep);
        Assert.Equal(1, vm.ReleasedCount);
        Assert.Contains("Ayıkla", Ui.Texts(cards[0]));
        Snap.Save(w, "flawed");
    }

    [AvaloniaFact]
    public void FrameCard_ThumbLoaded_ShowsImage()
    {
        var vm = Flawed("resim.jpg");
        var w = Host(new FlawedSection { DataContext = vm });
        var card = Ui.All<FrameCard>(w).Single();
        var row = (SimilarRow)card.DataContext!;

        Ui.WaitUntil(() => row.Thumb is not null || row.ThumbFailed);
        Assert.NotNull(row.Thumb);
        Ui.WaitUntil(() => Ui.All<Image>(card).Any(i => i.Source is not null));
    }

    /// <summary>
    /// Aynı satırı iki kart gösterirken (sanallaştırmada eski kart henüz kaldırılmadan yenisi yüklenir) biri kaldırılınca
    /// istek öbürü için sürmeli.
    /// </summary>
    [AvaloniaFact]
    public void ThumbTracker_SharedRow_SurvivesOneCardUnload()
    {
        var row = Flawed("ortak.jpg").Groups[0].Rows[0];
        var a = new Border { DataContext = row, Width = 20, Height = 20 };
        var b = new Border { DataContext = row, Width = 20, Height = 20 };
        a.Loaded += (_, _) => ThumbTracker.Attach(a);
        b.Loaded += (_, _) => ThumbTracker.Attach(b);
        var panel = new StackPanel();
        ThumbTracker.Pause(true);
        try
        {
            panel.Children.Add(a);
            panel.Children.Add(b);
            Host(panel);
            panel.Children.Remove(a);
            Dispatcher.UIThread.RunJobs();
        }
        finally { ThumbTracker.Pause(false); }
        Ui.WaitUntil(() => row.Thumb is not null || row.ThumbFailed);
        Assert.NotNull(row.Thumb);
    }
}
