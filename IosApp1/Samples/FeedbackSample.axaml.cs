using Avalonia.Controls;
using Avalonia.Interactivity;

namespace IosApp1.Samples;

public partial class FeedbackSample : ContentPage
{
    public FeedbackSample()
    {
        InitializeComponent();
    }

    private async void Modal_Click(object? sender, RoutedEventArgs e)
    {
        if (Navigation != null)
            await Navigation.PushModalAsync(new ModalSheet());
    }
}
