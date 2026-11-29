using System.Windows;
using System.Windows.Controls;

namespace FotoDuzenleyici.App.Shell;

/// <summary>Gözden geçir: işaretli dosyalar, atma düğmesi. Mantık <see cref="ViewModels.MarkSession"/>'da.</summary>
public partial class DiscardReviewView : UserControl
{
    public DiscardReviewView() => InitializeComponent();

    void Thumb_Loaded(object sender, RoutedEventArgs e) => ThumbTracker.Attach((FrameworkElement)sender);
}
