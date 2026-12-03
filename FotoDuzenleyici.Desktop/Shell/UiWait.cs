using Avalonia.Threading;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>
/// ViewModels'in eşzamanlı arayüzleri (klasör seç, evet/hayır) Avalonia'nın async diyaloglarını böyle bekler: UI iş
/// parçacığında iç içe bir olay döngüsü görev bitene kadar döner, arayüz donmaz.
/// </summary>
public static class UiWait
{
    public static T Run<T>(Task<T> task)
    {
        if (!task.IsCompleted)
        {
            var frame = new DispatcherFrame();
            task.ContinueWith(_ => frame.Continue = false, TaskScheduler.Default);
            Dispatcher.UIThread.PushFrame(frame);
        }
        return task.GetAwaiter().GetResult();
    }

    public static void Run(Task task) => Run(task.ContinueWith(t => { t.GetAwaiter().GetResult(); return true; }, TaskScheduler.Default));
}
