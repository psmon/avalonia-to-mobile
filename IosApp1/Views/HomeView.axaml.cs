using Avalonia.Controls;
using Avalonia.Interactivity;
using IosApp1.Samples;

namespace IosApp1.Views;

public partial class HomeView : ContentPage
{
    public HomeView()
    {
        InitializeComponent();
    }

    private async void Sample_Click(object? sender, RoutedEventArgs e)
    {
        if (sender is Control { DataContext: SampleItem item } && Navigation != null)
            await Navigation.PushAsync(item.Create());
    }
}
