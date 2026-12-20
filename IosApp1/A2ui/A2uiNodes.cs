using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Avalonia.Input.TextInput;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace IosApp1.A2ui;

/// <summary>
/// Base view model for one rendered A2UI component. Each subclass has a DataTemplate in
/// A2uiSurfaceView.axaml, so the look of every catalog component is defined declaratively in AXAML.
/// </summary>
public abstract partial class A2uiNode : ObservableObject
{
    protected A2uiSurface Surface { get; private set; } = null!;
    protected JsonObject Def { get; private set; } = null!;
    protected string Scope { get; private set; } = "/";
    protected int Depth { get; private set; }

    public string Id { get; private set; } = "";

    /// <summary>Flex-grow weight inside a Row/Column (0 = size to content).</summary>
    public double Weight { get; private set; }

    internal void Init(A2uiSurface surface, JsonObject def, string scope, int depth)
    {
        Surface = surface;
        Def = def;
        Scope = scope;
        Depth = depth;
        Id = def["id"]?.ToString() ?? "";
        Weight = A2uiEval.ToDouble(A2uiEval.ToPrimitive(def["weight"])) ?? 0;
        OnInit();
    }

    protected virtual void OnInit() { }

    /// <summary>Re-evaluates bound properties against the current data model.</summary>
    public virtual void Refresh() { }

    public virtual IEnumerable<A2uiNode> ChildNodes => [];

    protected object? Eval(string property) => A2uiEval.Eval(Def[property], Surface, Scope);
    protected string Str(string property) => A2uiEval.ToStr(Eval(property));
    protected string Static(string property, string fallback) => Def[property]?.ToString() ?? fallback;

    /// <summary>Absolute data path when the property is a {"@path": ...} binding (two-way inputs).</summary>
    protected string? BoundPath(string property) =>
        Def[property] is JsonObject o && o["@path"]?.ToString() is { } p ? A2uiDataModel.Resolve(p, Scope) : null;

    protected A2uiNode? BuildChild(string? id) =>
        string.IsNullOrEmpty(id) ? null : Surface.Build(id, Scope, Depth + 1);

    /// <summary>Evaluates "@checks"; returns the first failing message, or null when all pass.</summary>
    protected string? FirstFailingCheck()
    {
        if (Def["@checks"] is not JsonArray checks)
            return null;
        foreach (var check in checks.OfType<JsonObject>())
            if (!A2uiEval.ToBool(A2uiEval.Eval(check["condition"], Surface, Scope)))
                return check["message"]?.ToString() ?? "Invalid";
        return null;
    }
}

// ------------------------------------------------------------------ display

public sealed partial class TextNode : A2uiNode
{
    static readonly Regex Heading = new(@"^(#{1,6})\s+");

    [ObservableProperty] public partial string Text { get; set; } = "";
    [ObservableProperty] public partial double FontSize { get; set; } = 15;
    [ObservableProperty] public partial FontWeight FontWeight { get; set; } = FontWeight.Normal;
    [ObservableProperty] public partial bool IsCaption { get; set; }

    public override void Refresh()
    {
        var raw = Str("text");
        var level = 0;
        var match = Heading.Match(raw);
        if (match.Success)
        {
            level = match.Groups[1].Length;
            raw = raw[match.Length..];
        }
        // No markdown engine yet: strip the common inline markers so the text stays legible.
        Text = raw.Replace("**", "").Replace("__", "").Replace("`", "");

        IsCaption = level == 0 && Static("variant", "body") == "caption";
        (FontSize, FontWeight) = level switch
        {
            1 => (28d, FontWeight.Bold),
            2 => (22d, FontWeight.Bold),
            3 => (19d, FontWeight.SemiBold),
            4 => (17d, FontWeight.SemiBold),
            5 or 6 => (15d, FontWeight.SemiBold),
            _ => (IsCaption ? 13d : 15d, FontWeight.Normal),
        };
    }
}

public sealed partial class ImageNode : A2uiNode
{
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };
    static readonly ConcurrentDictionary<string, Task<Bitmap?>> Cache = new();

    string? _loadedUrl;

    [ObservableProperty] public partial Bitmap? Source { get; set; }
    [ObservableProperty] public partial string Status { get; set; } = "";
    public double Width { get; private set; } = double.NaN;
    public double Height { get; private set; } = 180;
    public double Radius { get; private set; } = 10;
    public Stretch Stretch { get; private set; } = Stretch.UniformToFill;
    public HorizontalAlignment Alignment { get; private set; } = HorizontalAlignment.Stretch;

    protected override void OnInit()
    {
        Stretch = Static("fit", "fill") switch
        {
            "cover" => Stretch.UniformToFill,
            "contain" or "scaleDown" => Stretch.Uniform,
            "none" => Stretch.None,
            _ => Stretch.Fill,
        };
        (Width, Height, Radius) = Static("variant", "mediumFeature") switch
        {
            "icon" => (24d, 24d, 4d),
            "avatar" => (40d, 40d, 20d),
            "smallFeature" => (100d, 100d, 8d),
            "largeFeature" => (double.NaN, 260d, 12d),
            "header" => (double.NaN, 200d, 0d),
            _ => (double.NaN, 180d, 10d),
        };
        Alignment = double.IsNaN(Width) ? HorizontalAlignment.Stretch : HorizontalAlignment.Left;
    }

    public override void Refresh()
    {
        var url = Str("url");
        if (url == _loadedUrl)
            return;
        _loadedUrl = url;
        Source = null;

        if (!IsAllowedMediaUrl(url))
        {
            Status = "URL_BLOCKED";
            return;
        }
        Status = "Loading…";
        _ = LoadAsync(url);
    }

    async Task LoadAsync(string url)
    {
        var bitmap = await Cache.GetOrAdd(url, Download);
        Dispatcher.UIThread.Post(() =>
        {
            if (_loadedUrl != url) return;
            Source = bitmap;
            Status = bitmap is null ? "Image unavailable" : "";
        });
    }

    static async Task<Bitmap?> Download(string url)
    {
        try
        {
            byte[] bytes;
            if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                bytes = Convert.FromBase64String(url[(url.IndexOf(',') + 1)..]);
            else
                bytes = await Http.GetByteArrayAsync(url).ConfigureAwait(false);
            return new Bitmap(new MemoryStream(bytes));
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Media URL rules from the basic catalog guide: block, never clean up.</summary>
    static bool IsAllowedMediaUrl(string url)
    {
        if (string.IsNullOrEmpty(url) || url.Any(c => char.IsWhiteSpace(c) || char.IsControl(c) || c == '\\'))
            return false;
        if (url.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            return Regex.IsMatch(url, @"^data:(image/(png|jpeg|gif|webp|bmp)|audio/[\w.+-]+|video/[\w.+-]+)[;,]",
                RegexOptions.IgnoreCase);
        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
               && url.Contains("://") && uri.Host.Length > 0 && uri.UserInfo.Length == 0;
    }
}

public sealed partial class IconNode : A2uiNode
{
    [ObservableProperty] public partial Geometry? Data { get; set; }

    public override void Refresh() => Data = A2uiIcons.Get(Str("name"));
}

public sealed class DividerNode : A2uiNode
{
    public bool IsVertical { get; private set; }
    protected override void OnInit() => IsVertical = Static("axis", "horizontal") == "vertical";
}

public sealed class UnsupportedNode(string component) : A2uiNode
{
    public string Message => $"[{component}] not supported by this renderer yet";
}

// ------------------------------------------------------------------ containers

/// <summary>Row / Column / vertical List. Children are a fixed id list or a template over a data array.</summary>
public partial class ContainerNode(bool horizontal) : A2uiNode
{
    string? _templatePath;
    string? _templateId;

    public Orientation Orientation { get; } = horizontal ? Orientation.Horizontal : Orientation.Vertical;
    public string Justify { get; private set; } = "start";
    public string Align { get; private set; } = "stretch";
    public ObservableCollection<A2uiNode> Children { get; } = new();
    public override IEnumerable<A2uiNode> ChildNodes => Children;

    protected override void OnInit()
    {
        Justify = Static("justify", "start");
        Align = Static("align", "stretch");
        switch (Def["children"])
        {
            case JsonArray ids:
                foreach (var id in ids)
                    if (BuildChild(id?.ToString()) is { } child)
                        Children.Add(child);
                break;
            case JsonObject template:
                _templatePath = A2uiDataModel.Resolve(template["path"]?.ToString() ?? "", Scope);
                _templateId = template["componentId"]?.ToString();
                break;
        }
    }

    public override void Refresh()
    {
        if (_templatePath is null || _templateId is null)
            return;
        var count = Surface.Data.Get(_templatePath) is JsonArray items ? items.Count : 0;
        if (count == Children.Count)
            return; // existing item nodes re-read their own relative paths
        Surface.Forget(Children);
        Children.Clear();
        for (var i = 0; i < count; i++)
            if (Surface.Build(_templateId, $"{_templatePath}/{i}", Depth + 1) is { } child)
                Children.Add(child);
    }
}

/// <summary>Horizontal List: a Row inside a horizontal scroller.</summary>
public sealed class ListNode() : ContainerNode(horizontal: true);

public sealed class CardNode : A2uiNode
{
    public A2uiNode? Child { get; private set; }
    public override IEnumerable<A2uiNode> ChildNodes => Child is null ? [] : [Child];
    protected override void OnInit() => Child = BuildChild(Def["child"]?.ToString());
}

public sealed partial class TabEntry : ObservableObject
{
    [ObservableProperty] public partial string Title { get; set; } = "";
    public A2uiNode? Child { get; init; }
}

public sealed class TabsNode : A2uiNode
{
    readonly List<JsonNode?> _titles = new();

    public ObservableCollection<TabEntry> Tabs { get; } = new();
    public override IEnumerable<A2uiNode> ChildNodes => Tabs.Select(t => t.Child).OfType<A2uiNode>();

    protected override void OnInit()
    {
        if (Def["tabs"] is not JsonArray tabs) return;
        foreach (var tab in tabs.OfType<JsonObject>())
        {
            _titles.Add(tab["title"]);
            Tabs.Add(new TabEntry { Child = BuildChild(tab["child"]?.ToString()) });
        }
    }

    public override void Refresh()
    {
        for (var i = 0; i < Tabs.Count; i++)
            Tabs[i].Title = A2uiEval.ToStr(A2uiEval.Eval(_titles[i], Surface, Scope));
    }
}

// ------------------------------------------------------------------ interactive

public sealed partial class ButtonNode : A2uiNode
{
    public A2uiNode? Child { get; private set; }
    public bool IsPrimary { get; private set; }
    public bool IsBorderless { get; private set; }
    public override IEnumerable<A2uiNode> ChildNodes => Child is null ? [] : [Child];

    [ObservableProperty] public partial bool IsValid { get; set; } = true;
    [ObservableProperty] public partial string? CheckMessage { get; set; }

    protected override void OnInit()
    {
        Child = BuildChild(Def["child"]?.ToString());
        var variant = Static("variant", "default");
        IsPrimary = variant == "primary";
        IsBorderless = variant == "borderless";
    }

    public override void Refresh()
    {
        CheckMessage = FirstFailingCheck();
        IsValid = CheckMessage is null;
    }

    [RelayCommand]
    void Click() => Surface.Dispatch(this, Def["action"], Scope);
}

/// <summary>Shared two-way plumbing: user edits write to the data model, refreshes must not echo back.</summary>
public abstract class InputNode : A2uiNode
{
    protected bool Syncing;
    protected bool Touched;

    protected void WriteBack(string property, JsonNode? value)
    {
        if (Syncing || BoundPath(property) is not { } path)
            return;
        Touched = true;
        Surface.Write(path, value);
    }
}

public sealed partial class TextFieldNode : InputNode
{
    [ObservableProperty] public partial string Label { get; set; } = "";
    [ObservableProperty] public partial string Placeholder { get; set; } = "";
    [ObservableProperty] public partial string Value { get; set; } = "";
    [ObservableProperty] public partial string? Error { get; set; }
    public char PasswordChar { get; private set; }
    public bool IsMultiline { get; private set; }
    public TextInputContentType ContentType { get; private set; } = TextInputContentType.Normal;

    protected override void OnInit()
    {
        var variant = Static("variant", "shortText");
        PasswordChar = variant == "obscured" ? '•' : '\0';
        IsMultiline = variant == "longText";
        ContentType = variant switch
        {
            "obscured" => TextInputContentType.Password,
            "number" => TextInputContentType.Number,
            _ when Id.Contains("email", StringComparison.OrdinalIgnoreCase) => TextInputContentType.Email,
            _ => TextInputContentType.Normal,
        };
    }

    public override void Refresh()
    {
        Syncing = true;
        Label = Str("label");
        Placeholder = Str("placeholder");
        Value = Str("value");
        Syncing = false;
        Error = Touched ? FirstFailingCheck() : null;
    }

    partial void OnValueChanged(string value) => WriteBack("value", JsonValue.Create(value));
}

public sealed partial class CheckBoxNode : InputNode
{
    [ObservableProperty] public partial string Label { get; set; } = "";
    [ObservableProperty] public partial bool? Value { get; set; }

    public override void Refresh()
    {
        Syncing = true;
        Label = Str("label");
        Value = A2uiEval.ToBool(Eval("value"));
        Syncing = false;
    }

    partial void OnValueChanged(bool? value) => WriteBack("value", JsonValue.Create(value == true));
}

public sealed partial class SliderNode : InputNode
{
    [ObservableProperty] public partial string Label { get; set; } = "";
    [ObservableProperty] public partial double Value { get; set; }
    public double Minimum { get; private set; }
    public double Maximum { get; private set; } = 100;
    public double Step { get; private set; }
    public bool Snap => Step > 0;
    public string ValueText => Value.ToString(Maximum <= 1 ? "0.00" : "0.#", CultureInfo.CurrentCulture);

    protected override void OnInit()
    {
        Minimum = A2uiEval.ToDouble(A2uiEval.ToPrimitive(Def["min"])) ?? 0;
        Maximum = A2uiEval.ToDouble(A2uiEval.ToPrimitive(Def["max"])) ?? 100;
        var steps = A2uiEval.ToDouble(A2uiEval.ToPrimitive(Def["steps"])) ?? 0;
        Step = steps > 0 ? (Maximum - Minimum) / steps : 0;
    }

    public override void Refresh()
    {
        Syncing = true;
        Label = Str("label");
        Value = A2uiEval.ToDouble(Eval("value")) ?? Minimum;
        Syncing = false;
    }

    partial void OnValueChanged(double value)
    {
        OnPropertyChanged(nameof(ValueText));
        WriteBack("value", JsonValue.Create(value));
    }
}

public sealed partial class DateTimeNode : InputNode
{
    [ObservableProperty] public partial string Label { get; set; } = "";
    [ObservableProperty] public partial DateTimeOffset? Date { get; set; }
    [ObservableProperty] public partial TimeSpan? Time { get; set; }
    public bool EnableDate { get; private set; }
    public bool EnableTime { get; private set; }

    protected override void OnInit()
    {
        EnableDate = Def["enableDate"] is JsonValue d && A2uiEval.ToBool(A2uiEval.ToPrimitive(d));
        EnableTime = Def["enableTime"] is JsonValue t && A2uiEval.ToBool(A2uiEval.ToPrimitive(t));
        if (!EnableDate && !EnableTime)
            EnableDate = true;
    }

    public override void Refresh()
    {
        Syncing = true;
        Label = Str("label");
        var raw = Str("value");
        if (EnableDate && DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dto))
        {
            var local = dto.ToLocalTime();
            Date = local.Date;
            Time = local.TimeOfDay;
        }
        else if (TimeSpan.TryParse(raw, CultureInfo.InvariantCulture, out var time))
        {
            Time = time;
        }
        Syncing = false;
    }

    partial void OnDateChanged(DateTimeOffset? value) => WriteBack("value", JsonValue.Create(ToIso()));
    partial void OnTimeChanged(TimeSpan? value) => WriteBack("value", JsonValue.Create(ToIso()));

    /// <summary>Native picker values → ISO 8601 for the data model.</summary>
    string ToIso()
    {
        var time = Time ?? TimeSpan.Zero;
        if (!EnableDate)
            return time.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);
        var date = (Date ?? DateTimeOffset.Now).Date;
        if (!EnableTime)
            return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var local = date + time;
        var dto = new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local));
        return dto.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    }
}
