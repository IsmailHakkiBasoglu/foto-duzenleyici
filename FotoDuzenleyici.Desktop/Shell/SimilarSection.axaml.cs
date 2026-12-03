using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>Similar bölümü. Karşılaştırmadan dönünce son bakılan kare/grup görünür kalır.</summary>
public partial class SimilarSection : UserControl
{
    FrameReviewViewModel? _vm;

    public SimilarSection()
    {
        InitializeComponent();
        // ListBox Enter'ı kendisi işleyebilir: işlenmiş olayı da al.
        List.AddHandler(KeyDownEvent, List_KeyDown, Avalonia.Interactivity.RoutingStrategies.Bubble, handledEventsToo: true);
        DataContextChanged += (_, _) =>
        {
            if (_vm is not null) _vm.PropertyChanged -= OnVmChanged;
            _vm = DataContext as FrameReviewViewModel;
            if (_vm is not null) _vm.PropertyChanged += OnVmChanged;
        };
    }

    void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FrameReviewViewModel.Selected) && _vm?.Selected is { } g)
            Dispatcher.UIThread.Post(() => ScrollTo(g), DispatcherPriority.Loaded);
    }

    void ScrollTo(FotoDuzenleyici.Core.SimilarGroupState g) => List.ScrollIntoView(g);

    void List_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || _vm?.Selected is not { } g) return;
        e.Handled = true;
        _vm.OpenCompareCommand.Execute(g);
    }
}
