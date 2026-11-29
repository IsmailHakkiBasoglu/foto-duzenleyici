using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.App.Shell;

/// <summary>
/// Zaman çizelgesi sayfası. Galeriden açılan görüntüleyici ve Gözden geçir sayfanın üstünü kaplar; odak dışarıdayken
/// de tuşlar onlara gider. Görüntüleyici kapanınca son bakılan kare galeride seçilir.
/// </summary>
public partial class TimelinePage : UserControl
{
    TimelineViewModel? _vm;
    Window? _window;

    public TimelinePage()
    {
        InitializeComponent();
        DataContextChanged += (_, e) =>
        {
            if (_vm is not null) _vm.PropertyChanged -= Vm_PropertyChanged;
            _vm = e.NewValue as TimelineViewModel;
            if (_vm is not null) _vm.PropertyChanged += Vm_PropertyChanged;
        };
        Loaded += (_, _) =>
        {
            _window = Window.GetWindow(this);
            if (_window is not null) _window.PreviewKeyDown += Window_PreviewKeyDown;
        };
        Unloaded += (_, _) =>
        {
            if (_window is not null) _window.PreviewKeyDown -= Window_PreviewKeyDown;
            _window = null;
        };
    }

    void Vm_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(TimelineViewModel.Viewer) when _vm?.Viewer is not null:
                Dispatcher.BeginInvoke(() => ViewerHost.Focus(), System.Windows.Threading.DispatcherPriority.Loaded);
                break;
            case nameof(TimelineViewModel.LastViewed):
                var last = _vm?.LastViewed;
                Dispatcher.BeginInvoke(() => GalleryHost.Reveal(last), System.Windows.Threading.DispatcherPriority.Loaded);
                break;
        }
    }

    /// <summary>Görüntüleyici ya da Gözden geçir açıkken odak başka yerdeyse tuşlar yine onlara.</summary>
    void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (!IsVisible || e.Handled || _vm is null || _vm.HasMonth) return;
        if (_vm.IsGalleryReview)
        {
            if (e.Key == Key.Escape && _vm.GalleryMarks is { IsDiscarding: false } m) { m.CancelReviewCommand.Execute(null); e.Handled = true; }
            return;
        }
        if (_vm.Viewer is not null && !ViewerHost.IsKeyboardFocusWithin && ViewerHost.HandleKey(e)) e.Handled = true;
    }
}
