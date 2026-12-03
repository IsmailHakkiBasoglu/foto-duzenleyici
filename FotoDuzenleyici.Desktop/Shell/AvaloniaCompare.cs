using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>Karşılaştırma penceresi, ana pencerenin üstünde kalıcı (modal); kapanana dek bekler.</summary>
public sealed class AvaloniaCompare : ICompare
{
    public (SimilarGroupState Current, bool FinishedAll) Open(IReadOnlyList<SimilarGroupState> groups, int start, ReviewStore store, Action changed)
    {
        var owner = WindowStack.Top;
        var w = new CompareWindow(groups, start, store, changed);
        if (owner is null)
        {
            var done = new TaskCompletionSource<bool>();
            w.Closed += (_, _) => done.TrySetResult(true);
            w.Show();
            UiWait.Run(done.Task);
        }
        else
        {
            owner.IsEnabled = false;
            try { UiWait.Run(w.ShowDialog(owner)); }
            finally { owner.IsEnabled = true; owner.Activate(); }
        }
        return (w.Current, w.FinishedAll);
    }
}
