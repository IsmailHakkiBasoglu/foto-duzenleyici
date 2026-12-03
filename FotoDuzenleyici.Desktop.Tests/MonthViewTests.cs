using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.Desktop.Shell;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Tests;

/// <summary>Ay görünümü: ızgarada seçim ve tuşlar (işaretle, Ayıkla, Gözden geçir'den çık).</summary>
public class MonthViewTests : IDisposable
{
    readonly string _root = Path.Combine(Path.GetTempPath(), "fd_avmon_" + Guid.NewGuid().ToString("N"));
    readonly Fakes _f = new();

    public MonthViewTests()
    {
        CultureInfo.CurrentCulture = new CultureInfo("tr-TR");
        Directory.CreateDirectory(_root);
        for (int i = 0; i < 4; i++)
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

    static void Key(Window w, Key k) => w.KeyPress(k, RawInputModifiers.None, PhysicalKey.None, null);

    /// <summary>Zaman çizelgesi → Ağustos 2026'nın ay görünümü, ilk karo seçili.</summary>
    (Window W, MonthViewModel Month, MonthPhoto First) OpenMonth()
    {
        _f.Settings.Stored.TimelineView = "Gallery";
        var vm = new TimelineViewModel(_f.Services, _f.Settings.Stored, _root) { Method = TimelineMethod.CaptureDate };
        _ = vm.CountAsync();
        var w = Ui.Show(new Window { Width = 1100, Height = 800, Content = new TimelinePage { DataContext = vm } });
        Ui.WaitUntil(() => !vm.IsCounting && vm.Gallery is not null);
        vm.OpenMonth(2026, 8);
        Ui.WaitUntil(() => vm.Month is { IsLoading: false, Photos.Count: 4 });
        var month = vm.Month!;
        Ui.WaitUntil(() => Ui.All<MonthView>(w).Any(m => m.IsEffectivelyVisible)
                           && Ui.All<Border>(Ui.All<MonthView>(w).First()).Any(b => b.DataContext is MonthPhoto && b.ContextMenu is not null));
        var tile = Ui.All<Border>(Ui.All<MonthView>(w).First()).First(b => b.DataContext is MonthPhoto && b.ContextMenu is not null);
        Ui.Click(tile);
        var first = (MonthPhoto)tile.DataContext!;
        Assert.True(first.IsSelected);
        Snap.Save(w, "month");
        return (w, month, first);
    }

    [AvaloniaFact]
    public void Month_Delete_MarksSelected_Mac()
    {
        KeyMap.MacOverride = true;
        var (w, month, first) = OpenMonth();
        Key(w, Avalonia.Input.Key.Back);
        Assert.True(first.Marked);
        Assert.True(month.HasMarked);
        Assert.Contains(month.MarkedText, Ui.Texts(w));
    }

    /// <summary>Fare üstündeyken satır kapsayıcısı boyanmaz (Fluent'in ListBoxItem vurgusu karo sırasını griye boyuyordu).</summary>
    [AvaloniaFact]
    public void Month_RowUnderPointer_NotHighlighted()
    {
        var (w, _, _) = OpenMonth();
        var items = Ui.All<ListBoxItem>(Ui.All<MonthView>(w).First()).ToList();
        Assert.NotEmpty(items);
        Assert.Contains(items, i => i.IsPointerOver);
        foreach (var p in items.SelectMany(i => Ui.All<Avalonia.Controls.Presenters.ContentPresenter>(i).Take(1)))
            Assert.True(p.Background is null or Avalonia.Media.ISolidColorBrush { Color.A: 0 }, "satır boyalı");
    }

    /// <summary>Takvim: günün kutusuna tıklayınca ızgaraya o güne dönülür.</summary>
    [AvaloniaFact]
    public void Month_Calendar_DayClick_ReturnsToGrid()
    {
        var (w, month, _) = OpenMonth();
        Ui.Click(Ui.All<ToggleButton>(w).First(b => b.Content as string == "📅 Takvim"));
        Assert.Equal(MonthViewMode.Calendar, month.Mode);
        Assert.Contains("Pzt", Ui.Texts(w));
        var day = Ui.All<Button>(w).First(b => b.IsEffectivelyVisible && b.DataContext is CalendarDay { Day: 14, InMonth: true });
        Snap.Save(w, "month-calendar");
        Ui.Click(day);
        Assert.Equal(MonthViewMode.Grid, month.Mode);
        Assert.Equal(new DateOnly(2026, 8, 14), month.ScrollTarget);
    }

    [AvaloniaFact]
    public void Month_Enter_StartsTriage()
    {
        var (w, month, first) = OpenMonth();
        Key(w, Avalonia.Input.Key.Enter);
        Assert.True(month.IsTriage);
        Assert.Same(first, month.Current);
        Ui.WaitUntil(() => Ui.All<ViewerView>(w).Any(v => v.IsEffectivelyVisible));
        Assert.Contains("← Ay görünümü (Esc)", Ui.Texts(w));

        Key(w, Avalonia.Input.Key.Right); // tuşlar görüntüleyiciye
        Assert.NotSame(first, month.Current);
        Key(w, Avalonia.Input.Key.Escape);
        Assert.False(month.IsTriage);
    }

    [AvaloniaFact]
    public void Month_Escape_InReview_Cancels()
    {
        var (w, month, first) = OpenMonth();
        Key(w, Avalonia.Input.Key.Delete);
        Assert.True(first.Marked);
        month.OpenReviewCommand.Execute(null);
        Assert.True(month.IsReview);
        Ui.WaitUntil(() => Ui.Texts(w).Contains("Bir resme tıkla: listeden çıkar"));

        Key(w, Avalonia.Input.Key.Escape);

        Assert.False(month.IsReview);
        Assert.NotNull(month); // ay görünümünde kalır
        Assert.True(first.Marked);
    }
}
