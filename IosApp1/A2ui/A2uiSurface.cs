using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using CommunityToolkit.Mvvm.ComponentModel;

namespace IosApp1.A2ui;

/// <summary>
/// One A2UI surface: the flat component map, the data model, and the node tree built from "root".
/// Reactivity is deliberately simple: any data change refreshes every live node (surfaces are small).
/// </summary>
public sealed partial class A2uiSurface : ObservableObject
{
    public static readonly JsonSerializerOptions PrettyJson = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    readonly Dictionary<string, JsonObject> _definitions = new();
    readonly List<A2uiNode> _live = new();
    bool _refreshing;

    public A2uiSurface(string id, string? catalogId)
    {
        Id = id;
        CatalogId = catalogId;
    }

    public string Id { get; }
    public string? CatalogId { get; }
    public A2uiDataModel Data { get; } = new();
    public int ComponentCount => _definitions.Count;

    [ObservableProperty] public partial A2uiNode? Root { get; private set; }

    /// <summary>Raised with the JSON of a user action that should go back to the agent.</summary>
    public event Action<string>? ActionRaised;

    /// <summary>Raised after the data model changed (from the agent or from two-way input).</summary>
    public event Action? DataChanged;

    public void UpdateComponents(JsonArray components)
    {
        foreach (var item in components.OfType<JsonObject>())
            if (item["id"]?.ToString() is { Length: > 0 } id)
                _definitions[id] = (JsonObject)item.DeepClone();
        Rebuild();
    }

    public void UpdateDataModel(string path, JsonNode? value)
    {
        Data.Set(path, value);
        RefreshAll();
    }

    /// <summary>Two-way binding write from an input component.</summary>
    public void Write(string absolutePath, JsonNode? value)
    {
        Data.Set(absolutePath, value);
        RefreshAll();
    }

    public string DataModelJson() => Data.Root.ToJsonString(PrettyJson);

    internal void Dispatch(A2uiNode source, JsonNode? action, string scope)
    {
        if (action is not JsonObject a)
            return;

        JsonObject payload;
        if (a["event"] is JsonObject ev)
        {
            var context = new JsonObject();
            if (ev["context"] is JsonObject ctx)
                foreach (var (key, value) in ctx)
                    context[key] = A2uiEval.ToJsonNode(A2uiEval.Eval(value, this, scope));
            payload = new JsonObject
            {
                ["name"] = ev["name"]?.ToString(),
                ["surfaceId"] = Id,
                ["sourceComponentId"] = source.Id,
                ["timestamp"] = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'"),
                ["context"] = context,
            };
        }
        else
        {
            // e.g. {"functionCall": {...}} — logged only in this offline renderer.
            payload = new JsonObject { ["surfaceId"] = Id, ["sourceComponentId"] = source.Id, ["raw"] = a.DeepClone() };
        }

        var message = new JsonObject { ["version"] = "1.0", ["action"] = payload };
        ActionRaised?.Invoke(message.ToJsonString(PrettyJson));
    }

    void Rebuild()
    {
        _live.Clear();
        Root = Build("root", "/", 0);
        DataChanged?.Invoke();
    }

    void RefreshAll()
    {
        if (_refreshing)
            return;
        _refreshing = true;
        try
        {
            foreach (var node in _live.ToArray())
                node.Refresh();
        }
        finally
        {
            _refreshing = false;
        }
        DataChanged?.Invoke();
    }

    internal A2uiNode? Build(string id, string scope, int depth)
    {
        if (depth > 64 || !_definitions.TryGetValue(id, out var def))
            return null;

        A2uiNode node = def["component"]?.ToString() switch
        {
            "Text" => new TextNode(),
            "Image" => new ImageNode(),
            "Icon" => new IconNode(),
            "Row" => new ContainerNode(horizontal: true),
            "Column" => new ContainerNode(horizontal: false),
            "List" => def["direction"]?.ToString() == "horizontal"
                ? new ListNode()
                : new ContainerNode(horizontal: false),
            "Card" => new CardNode(),
            "Tabs" => new TabsNode(),
            "Divider" => new DividerNode(),
            "Button" => new ButtonNode(),
            "TextField" => new TextFieldNode(),
            "CheckBox" => new CheckBoxNode(),
            "Slider" => new SliderNode(),
            "DateTimeInput" => new DateTimeNode(),
            var other => new UnsupportedNode(other ?? "?"),
        };

        node.Init(this, def, scope, depth);
        _live.Add(node);
        node.Refresh();
        return node;
    }

    internal void Forget(IEnumerable<A2uiNode> nodes)
    {
        foreach (var node in nodes)
        {
            _live.Remove(node);
            Forget(node.ChildNodes);
        }
    }
}

/// <summary>Applies agent → renderer messages (A2UI v1.0) to a set of surfaces.</summary>
public sealed class A2uiProcessor
{
    public ObservableCollection<A2uiSurface> Surfaces { get; } = new();

    /// <summary>Renderer → agent messages (user actions), as JSON text.</summary>
    public event Action<string>? AgentMessage;

    /// <summary>Data model changed on some surface.</summary>
    public event Action<A2uiSurface>? DataChanged;

    /// <summary>Protocol problems (unknown message, missing surface, ...).</summary>
    public event Action<string>? Warning;

    public void Reset() => Surfaces.Clear();

    public void Process(JsonObject message)
    {
        if (message["version"]?.ToString() is { } version && version != "1.0")
            Warning?.Invoke($"version {version} — this renderer targets 1.0");

        if (message["createSurface"] is JsonObject create)
        {
            var id = create["surfaceId"]?.ToString() ?? "";
            Remove(id);
            var surface = new A2uiSurface(id, create["catalogId"]?.ToString());
            surface.ActionRaised += json => AgentMessage?.Invoke(json);
            surface.DataChanged += () => DataChanged?.Invoke(surface);
            Surfaces.Add(surface);
        }
        else if (message["updateComponents"] is JsonObject update)
        {
            if (Find(update) is { } s && update["components"] is JsonArray components)
                s.UpdateComponents(components);
        }
        else if (message["updateDataModel"] is JsonObject data)
        {
            Find(data)?.UpdateDataModel(data["path"]?.ToString() ?? "/", data["value"]);
        }
        else if (message["deleteSurface"] is JsonObject delete)
        {
            Remove(delete["surfaceId"]?.ToString() ?? "");
        }
        else
        {
            Warning?.Invoke("unsupported message: " + string.Join(", ", message.Select(kv => kv.Key)));
        }
    }

    A2uiSurface? Find(JsonObject body)
    {
        var id = body["surfaceId"]?.ToString();
        var surface = Surfaces.FirstOrDefault(s => s.Id == id);
        if (surface is null)
            Warning?.Invoke($"unknown surface '{id}'");
        return surface;
    }

    void Remove(string id)
    {
        foreach (var s in Surfaces.Where(s => s.Id == id).ToList())
            Surfaces.Remove(s);
    }
}
