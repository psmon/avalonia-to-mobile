using System;
using System.Linq;
using System.Text.Json.Nodes;

namespace IosApp1.A2ui;

/// <summary>
/// A surface's JSON data model, addressed with JSON-Pointer-like paths ("/items/0/name").
/// Relative paths ("name") are resolved against a scope (used inside list templates).
/// </summary>
public sealed class A2uiDataModel
{
    public JsonNode Root { get; private set; } = new JsonObject();

    public static string Resolve(string path, string scope)
    {
        if (path.StartsWith('/'))
            return path;
        var baseScope = string.IsNullOrEmpty(scope) ? "/" : scope;
        return baseScope.TrimEnd('/') + "/" + path;
    }

    public JsonNode? Get(string path)
    {
        JsonNode? current = Root;
        foreach (var segment in Split(path))
        {
            current = current switch
            {
                JsonObject o => o.TryGetPropertyValue(segment, out var v) ? v : null,
                JsonArray a => int.TryParse(segment, out var i) && i >= 0 && i < a.Count ? a[i] : null,
                _ => null,
            };
            if (current is null)
                return null;
        }
        return current;
    }

    /// <summary>Sets a value, creating intermediate objects. The value is cloned (a JsonNode can have only one parent).</summary>
    public void Set(string path, JsonNode? value)
    {
        var copy = value?.DeepClone();
        var segments = Split(path);
        if (segments.Length == 0)
        {
            Root = copy ?? new JsonObject();
            return;
        }

        JsonNode current = Root;
        for (var i = 0; i < segments.Length - 1; i++)
        {
            var next = Child(current, segments[i]);
            if (next is null)
            {
                next = new JsonObject();
                Assign(current, segments[i], next);
            }
            current = next;
        }
        Assign(current, segments[^1], copy);
    }

    static JsonNode? Child(JsonNode node, string segment) => node switch
    {
        JsonObject o => o[segment],
        JsonArray a when int.TryParse(segment, out var i) && i >= 0 && i < a.Count => a[i],
        _ => null,
    };

    static void Assign(JsonNode node, string segment, JsonNode? value)
    {
        switch (node)
        {
            case JsonObject o:
                o[segment] = value;
                break;
            case JsonArray a when int.TryParse(segment, out var i) && i >= 0:
                while (a.Count <= i)
                    a.Add(null);
                a[i] = value;
                break;
        }
    }

    static string[] Split(string path) =>
        path.Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => s.Replace("~1", "/").Replace("~0", "~"))
            .ToArray();
}
