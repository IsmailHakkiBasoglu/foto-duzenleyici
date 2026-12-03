using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.Desktop.Shell;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Tests;

public class TimeScrubberTests
{
    static GalleryLayout Layout()
    {
        var months = Enumerable.Range(0, 24).Select(i =>
        {
            var d = new DateTime(2026, 12, 1).AddMonths(-i);
            var photos = Enumerable.Range(0, 40).Select(k =>
                new MonthPhoto(new MediaFile { Path = $"/yok/{d:yyyy-MM}/{k}.jpg", Kind = FileKind.Photo, Taken = d }, [], false)).ToList();
            return new GalleryMonth(d.Year, d.Month, photos);
        }).ToList();
        return GalleryLayout.Build(months, 6, 40, 104);
    }

    [AvaloniaFact]
    public void Scrubber_Drag_RaisesScrubbedWithOffset()
    {
        var layout = Layout();
        var s = new TimeScrubber { Width = 52, Height = 1000 };
        var w = Ui.Show(new Window { Width = 200, Height = 1000, Content = s });
        s.SetLayout(layout, 700, 0);
        var scrubbed = new List<double>();
        int started = 0, ended = 0;
        s.Scrubbed += scrubbed.Add;
        s.DragStarted += () => started++;
        s.DragEnded += () => ended++;

        var top = s.TranslatePoint(new Point(26, 100), w)!.Value;
        var mid = s.TranslatePoint(new Point(26, 500), w)!.Value;
        w.MouseDown(top, MouseButton.Left);
        Assert.True(s.IsDragging);
        w.MouseMove(mid);
        w.MouseUp(mid, MouseButton.Left);

        Assert.False(s.IsDragging);
        Assert.Equal(1, started);
        Assert.Equal(1, ended);
        double expected = (500 - 4) / (1000.0 - 8) * (layout.TotalHeight - 700);
        Assert.Equal(expected, scrubbed[^1], 3);
        var month = layout.MonthAtOffset(scrubbed[^1])!;
        Assert.Equal(layout.MonthAtOffset(layout.TotalHeight / 2 - 350)!.Month, month.Month);
    }
}
