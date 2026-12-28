using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;
using Xunit;

namespace FotoDuzenleyici.Tests;

/// <summary>Gelen kutusu ne zaman yerleştirilir: liste iki yoklamada aynı ve sessiz kalınca; kalanlar yeniden denenmez.</summary>
public class InboxWatcherTests
{
    static readonly DateTime T0 = new(2026, 12, 11, 9, 0, 0, DateTimeKind.Utc);
    static InboxEntry E(string p, DateTime w, long size = 10) => new(p, size, w);

    [Fact]
    public void FirstPoll_NeverPlaces()
    {
        var w = new InboxWatcher();
        Assert.False(w.ShouldPlace([E("a.jpg", T0)], T0.AddMinutes(1)));
    }

    [Fact]
    public void SameListTwice_Quiet_Places()
    {
        var w = new InboxWatcher();
        var s = new[] { E("a.jpg", T0) };
        w.ShouldPlace(s, T0.AddMinutes(1));
        Assert.True(w.ShouldPlace([E("a.jpg", T0)], T0.AddMinutes(1).AddSeconds(5)));
    }

    [Fact]
    public void Empty_NeverPlaces()
    {
        var w = new InboxWatcher();
        w.ShouldPlace([], T0);
        Assert.False(w.ShouldPlace([], T0.AddMinutes(1)));
    }

    [Fact]
    public void GrowingFile_Waits()
    {
        var w = new InboxWatcher();
        w.ShouldPlace([E("a.mp4", T0, 100)], T0.AddMinutes(1));
        Assert.False(w.ShouldPlace([E("a.mp4", T0, 200)], T0.AddMinutes(1).AddSeconds(5)));
        Assert.True(w.ShouldPlace([E("a.mp4", T0, 200)], T0.AddMinutes(1).AddSeconds(10)));
    }

    [Fact]
    public void JustWritten_WaitsForQuiet()
    {
        var w = new InboxWatcher();
        var s = new[] { E("a.jpg", T0) };
        w.ShouldPlace(s, T0.AddSeconds(2));
        Assert.False(w.ShouldPlace(s, T0.AddSeconds(7)));
        Assert.True(w.ShouldPlace(s, T0.AddSeconds(12)));
    }

    [Fact]
    public void LeftoverAfterPlace_NotRetried_UntilListChanges()
    {
        var w = new InboxWatcher();
        var left = new[] { E("kilitli.jpg", T0) };
        w.Placed(left);
        w.ShouldPlace(left, T0.AddMinutes(1));
        Assert.False(w.ShouldPlace(left, T0.AddMinutes(2)));

        var more = new[] { E("kilitli.jpg", T0), E("yeni.jpg", T0.AddMinutes(1)) };
        w.ShouldPlace(more, T0.AddMinutes(3));
        Assert.True(w.ShouldPlace(more, T0.AddMinutes(4)));
    }

    /// <summary>Saati ileri bir makinenin dosyası bütün kutuyu bekletmez.</summary>
    [Fact]
    public void FutureDate_DoesNotBlock()
    {
        var w = new InboxWatcher();
        var s = new[] { E("a.jpg", T0.AddYears(1)) };
        w.ShouldPlace(s, T0);
        Assert.True(w.ShouldPlace(s, T0.AddSeconds(5)));
    }
}
