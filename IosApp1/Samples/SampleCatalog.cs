using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using IosApp1.ViewModels;

namespace IosApp1.Samples;

/// <summary>One playground entry shown on the home menu.</summary>
public sealed record SampleItem(string Key, string Title, string Subtitle, string Badge, Func<Page> Create);

/// <summary>Registry of all playground samples. Add a line here to add a menu entry.</summary>
public static class SampleCatalog
{
    public static IReadOnlyList<SampleItem> All { get; } =
    [
        new("a2ui", "AI UI (A2UI)", "Agent-to-UI: render A2UI v1.0 JSON as native controls", "AI",
            () => new A2uiSample { DataContext = new A2uiSampleViewModel() }),
        new("buttons", "Buttons & Text", "Button variants, toggle, touch target 44pt, type scale", "Aa",
            () => new ButtonsSample()),
        new("inputs", "Inputs & Keyboard", "TextBox keyboard types, switches, slider, pickers", "In",
            () => new InputsSample { DataContext = new InputsSampleViewModel() }),
        new("list", "List & Pull to Refresh", "200-row virtualized list with RefreshContainer", "Li",
            () => new ListSample { DataContext = new ListSampleViewModel() }),
        new("tabs", "Tab Bar", "TabbedPage with bottom tabs (iOS style)", "Tb",
            () => new TabsSample()),
        new("carousel", "Carousel / Onboarding", "Swipeable CarouselPage pages", "Ca",
            () => new CarouselSample()),
        new("drawer", "Drawer Menu", "DrawerPage side menu with gesture", "Dr",
            () => new DrawerSample()),
        new("feedback", "Feedback & Sheets", "Progress, flyout, toast banner, modal sheet", "Fb",
            () => new FeedbackSample { DataContext = new FeedbackSampleViewModel() }),
        new("layout", "Layout, Safe Area & Theme", "Safe-area insets, responsive grid, dark mode", "Ly",
            () => new LayoutSample { DataContext = new LayoutSampleViewModel() }),
    ];

    public static SampleItem? Find(string? key) =>
        All.FirstOrDefault(s => string.Equals(s.Key, key, StringComparison.OrdinalIgnoreCase));
}
