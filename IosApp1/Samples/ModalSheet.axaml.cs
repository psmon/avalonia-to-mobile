using Avalonia.Controls;
using Avalonia.Interactivity;

namespace IosApp1.Samples;

public partial class ModalSheet : ContentPage
{
    public ModalSheet()
    {
        InitializeComponent();
    }

    private async void Done_Click(object? sender, RoutedEventArgs e)
    {
        if (Navigation != null)
            await Navigation.PopModalAsync();
    }
}
