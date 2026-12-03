using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

public partial class ErrorsSection : UserControl
{
    public ErrorsSection() => InitializeComponent();

    void Thumb_Loaded(object? sender, RoutedEventArgs e) => ThumbTracker.Attach((Control)sender!);

    void List_DoubleTapped(object? sender, TappedEventArgs e)
    {
        // Yalnız satırın üstündeki çift tık (kaydırma çubuğu değil).
        if ((e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(true) is { DataContext: ScanErrorRow row })
            (DataContext as ReviewStepViewModel)?.OpenErrorFileCommand.Execute(row);
    }
}
