using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Tests;

/// <summary>Takılan kart bir kez sorulur; kapatılan kart çıkarılıp yeniden takılana kadar sorulmaz.</summary>
public class CardWatcherTests
{
    static readonly CameraCard A = new("/Volumes/A", "A"), B = new("/Volumes/B", "B");

    [Fact]
    public void Inserted_Offered_AndRemoved_Cleared()
    {
        var w = new CardWatcher();
        Assert.True(w.Update(new[] { A }));
        Assert.Equal(A, w.Offered);
        Assert.False(w.Update(new[] { A }));
        Assert.True(w.Update(Array.Empty<CameraCard>()));
        Assert.Null(w.Offered);
    }

    [Fact]
    public void Dismissed_NotOfferedAgain_UntilReinserted()
    {
        var w = new CardWatcher();
        w.Update(new[] { A });
        w.Dismiss();
        Assert.Null(w.Offered);
        Assert.False(w.Update(new[] { A }));
        Assert.Null(w.Offered);
        w.Update(Array.Empty<CameraCard>());
        w.Update(new[] { A });
        Assert.Equal(A, w.Offered);
    }

    [Fact]
    public void SecondCard_ReplacesOffer_RemovingOtherKeepsIt()
    {
        var w = new CardWatcher();
        w.Update(new[] { A });
        w.Update(new[] { A, B });
        Assert.Equal(B, w.Offered);
        Assert.False(w.Update(new[] { B }));
        Assert.Equal(B, w.Offered);
    }
}
