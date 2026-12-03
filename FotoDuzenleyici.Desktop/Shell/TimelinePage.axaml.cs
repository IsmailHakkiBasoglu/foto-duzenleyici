using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

/// <summary>
/// Zaman çizelgesi sayfası. Galeriden açılan görüntüleyici ve Gözden geçir sayfanın üstünü kaplar; odak dışarıdayken
/// de tuşlar onlara gider. Görüntüleyici kapanınca son bakılan kare galeride seçilir.
/// </summary>
public partial class TimelinePage : UserControl
{
    TimelineViewModel? _vm;
    TopLevel? _top;

    public TimelinePage()
    {
        InitializeComponent();
        DataContextChanged += (_, _) =>
        {
            if (_vm is not null) _vm.PropertyChanged -= Vm_PropertyChanged;
            _vm = DataContext as TimelineViewModel;
            if (_vm is not null) _vm.PropertyChanged += Vm_PropertyChanged;
        };
        Loaded += (_, _) =>
        {
            _top = TopLevel.GetTopLevel(this);
            _top?.AddHandler(KeyDownEvent, Window_KeyDown, RoutingStrategies.Tunnel);
        };
        Unloaded += (_, _) =>
        {
            _top?.RemoveHandler(KeyDownEvent, Window_KeyDown);
            _top = null;
        };
    }

    void Vm_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TimelineViewModel.Viewer) && _vm?.Viewer is not null)
            Dispatcher.UIThread.Post(() => ViewerHost.Focus(), DispatcherPriority.Loaded);
        else if (e.PropertyName == nameof(TimelineViewModel.LastViewed))
        {
            var last = _vm?.LastViewed;
            Dispatcher.UIThread.Post(() => GalleryHost.Reveal(last), DispatcherPriority.Loaded);
        }
    }

    /// <summary>Görüntüleyici ya da Gözden geçir açıkken odak başka yerdeyse tuşlar yine onlara.</summary>
    void Window_KeyDown(object? sender, KeyEventArgs e)
    {
        if (!IsEffectivelyVisible || e.Handled || _vm is null || _vm.HasMonth) return;
        if (_vm.IsGalleryReview)
        {
            if (e.Key == Key.Escape && _vm.GalleryMarks is { IsDiscarding: false } m) { m.CancelReviewCommand.Execute(null); e.Handled = true; }
            return;
        }
        if (_vm.Viewer is not null && !ViewerHost.IsKeyboardFocusWithin && ViewerHost.HandleKey(e)) e.Handled = true;
    }
}
