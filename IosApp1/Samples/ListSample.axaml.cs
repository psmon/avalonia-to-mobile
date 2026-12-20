using Avalonia.Controls;
using IosApp1.ViewModels;

namespace IosApp1.Samples;

public partial class ListSample : ContentPage
{
    public ListSample()
    {
        InitializeComponent();
    }

    private async void Refresh_Requested(object? sender, RefreshRequestedEventArgs e)
    {
        var deferral = e.GetDeferral();
        try
        {
            if (DataContext is ListSampleViewModel vm)
                await vm.RefreshAsync();
        }
        finally
        {
            deferral.Complete();
        }
    }
}
