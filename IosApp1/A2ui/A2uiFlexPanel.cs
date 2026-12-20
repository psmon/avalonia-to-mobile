using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace IosApp1.A2ui;

/// <summary>
/// Minimal flexbox for A2UI Row/Column: justify (start, center, end, spaceBetween, spaceAround, spaceEvenly,
/// stretch), align (start, center, end, stretch) and per-child weight (flex-grow). Rows that overflow shrink
/// their widest children first so text wraps instead of clipping on narrow phones.
/// </summary>
public sealed class A2uiFlexPanel : Panel
{
    public static readonly StyledProperty<Orientation> OrientationProperty =
        StackPanel.OrientationProperty.AddOwner<A2uiFlexPanel>();

    public static readonly StyledProperty<string> JustifyProperty =
        AvaloniaProperty.Register<A2uiFlexPanel, string>(nameof(Justify), "start");

    public static readonly StyledProperty<string> AlignProperty =
        AvaloniaProperty.Register<A2uiFlexPanel, string>(nameof(Align), "stretch");

    static A2uiFlexPanel() =>
        AffectsMeasure<A2uiFlexPanel>(OrientationProperty, JustifyProperty, AlignProperty);

    public Orientation Orientation
    {
        get => GetValue(OrientationProperty);
        set => SetValue(OrientationProperty, value);
    }

    public string Justify
    {
        get => GetValue(JustifyProperty);
        set => SetValue(JustifyProperty, value);
    }

    public string Align
    {
        get => GetValue(AlignProperty);
        set => SetValue(AlignProperty, value);
    }

    bool Horizontal => Orientation == Orientation.Horizontal;

    static double WeightOf(Control c) => c.DataContext is A2uiNode n ? n.Weight : 0;

    Size Make(double main, double cross) => Horizontal ? new Size(main, cross) : new Size(cross, main);
    double Main(Size s) => Horizontal ? s.Width : s.Height;
    double Cross(Size s) => Horizontal ? s.Height : s.Width;

    protected override Size MeasureOverride(Size availableSize)
    {
        var children = Children.Where(c => c.IsVisible).ToList();
        var mainAvail = Main(availableSize);
        var crossAvail = Cross(availableSize);
        var fixedChildren = children.Where(c => WeightOf(c) <= 0).ToList();
        var weighted = children.Where(c => WeightOf(c) > 0).ToList();

        foreach (var child in fixedChildren)
            child.Measure(Make(double.PositiveInfinity, crossAvail));

        // Rows only: if fixed children overflow, give each a fair share (small ones keep their size).
        if (Horizontal && !double.IsInfinity(mainAvail) &&
            fixedChildren.Sum(c => Main(c.DesiredSize)) > mainAvail)
        {
            var remaining = mainAvail;
            var left = fixedChildren.Count;
            foreach (var child in fixedChildren.OrderBy(c => Main(c.DesiredSize)))
            {
                var share = Math.Max(0, remaining / left);
                var size = Math.Min(Main(child.DesiredSize), share);
                child.Measure(Make(size, crossAvail));
                remaining -= Math.Min(Main(child.DesiredSize), size);
                left--;
            }
        }

        var used = fixedChildren.Sum(c => Main(c.DesiredSize));
        if (weighted.Count > 0)
        {
            var free = double.IsInfinity(mainAvail) ? double.PositiveInfinity : Math.Max(0, mainAvail - used);
            var total = weighted.Sum(WeightOf);
            foreach (var child in weighted)
                child.Measure(Make(double.IsInfinity(free) ? free : free * WeightOf(child) / total, crossAvail));
            used += weighted.Sum(c => Main(c.DesiredSize));
        }

        var cross = children.Count == 0 ? 0 : children.Max(c => Cross(c.DesiredSize));
        return Make(used, cross);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var children = Children.Where(c => c.IsVisible).ToList();
        if (children.Count == 0)
            return finalSize;

        var mainFinal = Main(finalSize);
        var crossFinal = Cross(finalSize);
        var sizes = children.Select(c => Main(c.DesiredSize)).ToArray();
        var free = Math.Max(0, mainFinal - sizes.Sum());

        // Weighted children absorb the free space first.
        var totalWeight = children.Sum(WeightOf);
        if (totalWeight > 0 && free > 0)
        {
            for (var i = 0; i < children.Count; i++)
                sizes[i] += free * WeightOf(children[i]) / totalWeight;
            free = 0;
        }

        var n = children.Count;
        double offset = 0, gap = 0;
        switch (Justify)
        {
            case "center": offset = free / 2; break;
            case "end": offset = free; break;
            case "spaceBetween" when n > 1: gap = free / (n - 1); break;
            case "spaceAround": gap = free / n; offset = gap / 2; break;
            case "spaceEvenly": gap = free / (n + 1); offset = gap; break;
            case "stretch":
                for (var i = 0; i < n; i++) sizes[i] += free / n;
                break;
        }

        for (var i = 0; i < n; i++)
        {
            var child = children[i];
            var crossSize = Align == "stretch" ? crossFinal : Math.Min(Cross(child.DesiredSize), crossFinal);
            var crossOffset = Align switch
            {
                "center" => (crossFinal - crossSize) / 2,
                "end" => crossFinal - crossSize,
                _ => 0,
            };
            child.Arrange(Horizontal
                ? new Rect(offset, crossOffset, sizes[i], crossSize)
                : new Rect(crossOffset, offset, crossSize, sizes[i]));
            offset += sizes[i] + gap;
        }
        return finalSize;
    }
}
