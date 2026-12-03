using Avalonia.Controls;
using Avalonia.Interactivity;
using FotoDuzenleyici.ViewModels;

namespace FotoDuzenleyici.Desktop.Shell;

public partial class FoldersPage : UserControl
{
    public FoldersPage() => InitializeComponent();

    async void Options_Click(object? sender, RoutedEventArgs e)
    {
        if ((DataContext as OrganizeFlowViewModel)?.Folders is not { } f || TopLevel.GetTopLevel(this) is not Window owner) return;
        if (await new OptionsDialog(f.Settings, f.Kind).ShowDialog<bool>(owner)) f.NotifyOptionsChanged();
    }
}
