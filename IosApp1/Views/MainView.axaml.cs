using System;
using Avalonia;
using Avalonia.Controls;
using IosApp1.Samples;
using IosApp1.ViewModels;

namespace IosApp1.Views;

public partial class MainView : NavigationPage
{
    public MainView()
    {
        InitializeComponent();
    }

    protected override async void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        if (CurrentPage != null)
            return;

        await PushAsync(new HomeView { DataContext = new HomeViewModel() });

#if DEBUG
        // Debug-only deep link for automated checks without tapping:
        //   SIMCTL_CHILD_PLAYGROUND_SAMPLE=inputs xcrun simctl launch <udid> <bundle-id>
        var start = SampleCatalog.Find(Environment.GetEnvironmentVariable("PLAYGROUND_SAMPLE"));
        if (start != null)
            await PushAsync(start.Create());
#endif
    }
}
