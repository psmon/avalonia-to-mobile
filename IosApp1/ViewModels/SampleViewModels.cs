using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace IosApp1.ViewModels;

public partial class InputsSampleViewModel : ViewModelBase
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Greeting))]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    public partial bool NotificationsOn { get; set; } = true;

    [ObservableProperty]
    public partial double Volume { get; set; } = 40;

    [ObservableProperty]
    public partial decimal? Quantity { get; set; } = 1;

    public string Greeting => string.IsNullOrWhiteSpace(Name)
        ? "Type a name above — this line is bound to it."
        : $"Hello, {Name}!";
}

public sealed record ListRow(string Title, string Detail, string Time)
{
    public string Initial => Title[..1];
}

public partial class ListSampleViewModel : ViewModelBase
{
    private static readonly string[] Names =
        ["Alex", "Bora", "Chris", "Dana", "Eun", "Finn", "Gyu", "Hana", "Ian", "Jin"];

    private int _refreshCount;

    public ObservableCollection<ListRow> Items { get; } = new(
        Enumerable.Range(1, 200).Select(i =>
            new ListRow($"{Names[i % Names.Length]} #{i}", $"Message preview for row {i}", $"{i % 12 + 1}:00")));

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    public partial ListRow? Selected { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Status))]
    public partial string LastRefresh { get; set; } = "never";

    public string Status =>
        $"{Items.Count} rows · pull down to refresh (last: {LastRefresh})" +
        (Selected is null ? "" : $" · selected: {Selected.Title}");

    public async Task RefreshAsync()
    {
        await Task.Delay(1200); // simulate network
        _refreshCount++;
        Items.Insert(0, new ListRow($"New item {_refreshCount}", "Inserted by pull-to-refresh", "now"));
        LastRefresh = DateTime.Now.ToString("HH:mm:ss");
        OnPropertyChanged(nameof(Status));
    }
}

public partial class FeedbackSampleViewModel : ViewModelBase
{
    private int _toastSeq;

    [ObservableProperty]
    public partial double Progress { get; set; }

    [ObservableProperty]
    public partial bool IsToastVisible { get; set; }

    [ObservableProperty]
    public partial string ToastText { get; set; } = "";

    [RelayCommand]
    private async Task RunTask()
    {
        for (var i = 0; i <= 30; i++)
        {
            Progress = i * 100.0 / 30;
            await Task.Delay(100);
        }
        await ShowToast();
    }

    [RelayCommand]
    private async Task ShowToast()
    {
        var seq = ++_toastSeq;
        ToastText = $"✓ Saved ({DateTime.Now:HH:mm:ss})";
        IsToastVisible = true;
        await Task.Delay(2500);
        if (seq == _toastSeq) // a newer toast keeps it open
            IsToastVisible = false;
    }
}

public partial class LayoutSampleViewModel : ViewModelBase
{
    private static Application? App => Application.Current;

    private ThemeVariant Current => App?.RequestedThemeVariant ?? ThemeVariant.Default;

    public bool IsSystemTheme
    {
        get => Current == ThemeVariant.Default;
        set { if (value) SetTheme(ThemeVariant.Default); }
    }

    public bool IsLightTheme
    {
        get => Current == ThemeVariant.Light;
        set { if (value) SetTheme(ThemeVariant.Light); }
    }

    public bool IsDarkTheme
    {
        get => Current == ThemeVariant.Dark;
        set { if (value) SetTheme(ThemeVariant.Dark); }
    }

    private void SetTheme(ThemeVariant variant)
    {
        if (App is null) return;
        App.RequestedThemeVariant = variant;
        OnPropertyChanged(nameof(IsSystemTheme));
        OnPropertyChanged(nameof(IsLightTheme));
        OnPropertyChanged(nameof(IsDarkTheme));
    }
}
