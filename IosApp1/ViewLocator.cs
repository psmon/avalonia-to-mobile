using Avalonia.Controls;
using Avalonia.Controls.Templates;
using IosApp1.ViewModels;
using IosApp1.Views;

namespace IosApp1;

/// <summary>
/// Maps a view model to its view. Explicit (no reflection) so it is safe under iOS trimming / AOT.
/// Register new view-model → view pairs here when a view model is used as content.
/// </summary>
public class ViewLocator : IDataTemplate
{
    public Control? Build(object? param) => param switch
    {
        null => null,
        HomeViewModel => new HomeView(),
        _ => new TextBlock { Text = "No view registered for " + param.GetType().Name },
    };

    public bool Match(object? data) => data is ViewModelBase;
}
