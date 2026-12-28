using Avalonia.Threading;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>
/// ViewModels'in eşzamanlı arayüzleri (klasör seç, evet/hayır) Avalonia'nın async diyaloglarını böyle bekler: UI iş
/// parçacığında iç içe bir olay döngüsü görev bitene kadar döner, arayüz donmaz.
/// </summary>
public static class UiWait
{
    static int _open;

    /// <summary>Bir diyalog açık: zamanlayıcılar dönmeye devam eder ama kendiliğinden iş başlatmamalı.</summary>
    public static bool IsWaiting => _open > 0;

    public static T Run<T>(Task<T> task)
    {
        if (!task.IsCompleted)
        {
            var frame = new DispatcherFrame();
            task.ContinueWith(_ => frame.Continue = false, TaskScheduler.Default);
            _open++;
            try { Dispatcher.UIThread.PushFrame(frame); }
            finally { _open--; }
        }
        return task.GetAwaiter().GetResult();
    }

    public static void Run(Task task) => Run(task.ContinueWith(t => { t.GetAwaiter().GetResult(); return true; }, TaskScheduler.Default));
}
