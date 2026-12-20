using Avalonia.Controls;
using Avalonia.Interactivity;

namespace IosApp1.Samples;

public partial class DrawerSample : DrawerPage
{
    public DrawerSample()
    {
        InitializeComponent();
    }

    private void Close_Click(object? sender, RoutedEventArgs e) => IsOpen = false;
}
