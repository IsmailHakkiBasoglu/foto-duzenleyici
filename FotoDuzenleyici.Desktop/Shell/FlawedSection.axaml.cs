using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>Flawed bölümü. Karşılaştırmadan dönünce son bakılan kare/grup görünür kalır.</summary>
public partial class FlawedSection : UserControl
{
    FrameReviewViewModel? _vm;

    public FlawedSection()
    {
        InitializeComponent();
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

    void ScrollTo(FotoDuzenleyici.Core.SimilarGroupState g)
    {
        if (_vm is null) return;
        int i = -1;
        for (int k = 0; k < _vm.Visible.Count; k++) if (_vm.Visible[k] == g) { i = k; break; }
        if (i >= 0) List.GetOrCreateElement(i).BringIntoView();
    }
}
