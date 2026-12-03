using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>Yinelenenler bölümü: korunacak konum seçimi. Çift tık dosyayı açar.</summary>
public partial class DuplicatesSection : UserControl
{
    public DuplicatesSection() => InitializeComponent();

    void Row_DoubleTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as Control)?.DataContext is not DuplicateRow row) return;
        e.Handled = true;
        (DataContext as DuplicatesReviewViewModel)?.OpenFileCommand.Execute(row);
    }

    /// <summary>Küçük resim: incelemenin ortak yükleyicisi (bkz. <see cref="ThumbTracker"/>).</summary>
    void Thumb_Loaded(object? sender, RoutedEventArgs e) => ThumbTracker.Attach((Control)sender!);
}
