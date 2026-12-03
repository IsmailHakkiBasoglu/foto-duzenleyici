using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using FotoDuzenleyici.Core;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>
/// Benzerler ve Kusurlu bölümlerinde bir kare. Tek tık kalsın ↔ ayıkla; çift tık karşılaştırmayı açar ve ilk
/// tıklamanın değiştirdiği işareti geri alır (klasikteki davranış).
/// </summary>
public partial class FrameCard : UserControl
{
    static (SimilarRow Row, bool Before)? _lastToggle;

    public FrameCard() => InitializeComponent();

    FrameReviewViewModel? Section
    {
        get
        {
            for (Visual? v = this; v is not null; v = v.GetVisualParent())
                if (v is StyledElement { DataContext: FrameReviewViewModel vm }) return vm;
            return null;
        }
    }

    void Card_Tapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is not SimilarRow row || Section is not { } vm) return;
        _lastToggle = (row, row.Keep);
        vm.ToggleCommand.Execute(row);
    }

    void Card_DoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is not SimilarRow row || Section is not { } vm) return;
        e.Handled = true;
        if (_lastToggle is { } t && t.Row == row && row.Keep != t.Before) row.Keep = t.Before;
        _lastToggle = null;
        var group = vm.Groups.FirstOrDefault(g => g.Rows.Contains(row));
        if (group is not null) vm.OpenCompareCommand.Execute(group);
    }

    void Thumb_Loaded(object? sender, RoutedEventArgs e) => ThumbTracker.Attach(ThumbHost);
}
