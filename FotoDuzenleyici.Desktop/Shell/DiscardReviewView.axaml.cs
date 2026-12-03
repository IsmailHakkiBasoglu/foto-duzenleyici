using Avalonia.Controls;
using Avalonia.Interactivity;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>Gözden geçir: işaretlenenlerin son listesi; ay görünümünden ve galeriden aynı ekran.</summary>
public partial class DiscardReviewView : UserControl
{
    public DiscardReviewView() => InitializeComponent();

    void Thumb_Loaded(object? sender, RoutedEventArgs e) => ThumbTracker.Attach((Control)sender!);
}
