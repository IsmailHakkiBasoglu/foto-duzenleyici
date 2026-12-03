using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>
/// Evet/Hayır, Tamam, Evet/Hayır/İptal iletisi (WPF MessageBox). Modal: açıkken sahibi tıklanamaz; Enter varsayılan,
/// Escape vazgeç düğmesidir, pencereyi kapatmak da vazgeçtir.
/// </summary>
public sealed class MessageDialog : Window
{
    /// <summary>Açık ileti (testler için).</summary>
    public static MessageDialog? Open { get; private set; }

    Answer _result;

    MessageDialog(string title, string message, Answer closeResult, params (string Text, Answer Result)[] buttons)
    {
        Title = title;
        _result = closeResult;
        SizeToContent = SizeToContent.WidthAndHeight;
        CanResize = false;
        MinWidth = 340;
        MaxWidth = 560;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        for (int i = 0; i < buttons.Length; i++)
        {
            var (text, result) = buttons[i];
            var b = new Button { Content = text, MinWidth = 88, HorizontalContentAlignment = HorizontalAlignment.Center };
            if (i == 0) { b.IsDefault = true; b.Classes.Add("accent"); }
            if (result == closeResult) b.IsCancel = true;
            b.Click += (_, _) => { _result = result; Close(); };
            row.Children.Add(b);
        }
        Content = new StackPanel
        {
            Margin = new Thickness(22, 20),
            Spacing = 20,
            Children =
            {
                new TextBlock { Text = Words.Platform(message), TextWrapping = TextWrapping.Wrap, MaxWidth = 500 },
                row,
            },
        };
        WindowStack.Track(this);
    }

    static Answer Show(string title, string message, Answer closeResult, params (string, Answer)[] buttons)
    {
        var d = new MessageDialog(title, message, closeResult, buttons);
        var owner = WindowStack.Top;
        var prev = Open;
        Open = d;
        try
        {
            if (owner is null)
            {
                var done = new TaskCompletionSource<bool>();
                d.Closed += (_, _) => done.TrySetResult(true);
                d.Show();
                UiWait.Run(done.Task);
            }
            else
            {
                owner.IsEnabled = false;
                try { UiWait.Run(d.ShowDialog(owner)); }
                finally { owner.IsEnabled = true; owner.Activate(); }
            }
        }
        finally { Open = prev; }
        return d._result;
    }

    public static bool Confirm(string title, string message) =>
        Show(title, message, Answer.No, ("Evet", Answer.Yes), ("Hayır", Answer.No)) == Answer.Yes;

    public static void Info(string title, string message) => Show(title, message, Answer.Cancel, ("Tamam", Answer.Cancel));

    public static Answer Ask(string title, string message) =>
        Show(title, message, Answer.Cancel, ("Evet", Answer.Yes), ("Hayır", Answer.No), ("İptal", Answer.Cancel));
}
