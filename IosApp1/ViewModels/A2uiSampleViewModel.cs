using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IosApp1.A2ui;

namespace IosApp1.ViewModels;

/// <summary>One bundled A2UI example (official basic-catalog sample, Assets/A2ui/*.json).</summary>
public sealed record A2uiExample(string Key, string Name, string Description, IReadOnlyList<JsonObject> Messages)
{
    public string RawJson { get; init; } = "";
}

/// <summary>
/// "AI UI (A2UI)" sample: plays bundled agent messages into an <see cref="A2uiProcessor"/> and shows the
/// renderer → agent traffic. Phase 1 = offline (no LLM); "Stream" replays messages with delays.
/// </summary>
public sealed partial class A2uiSampleViewModel : ViewModelBase
{
    static readonly string[] Keys =
    [
        "flight-status", "login-form", "coffee-order", "product-card",
        "task-card", "weather-current", "recipe-card", "music-player",
    ];

    readonly A2uiProcessor _processor = new();
    CancellationTokenSource? _streaming;

    public A2uiSampleViewModel()
    {
        Examples = Keys.Select(Load).OfType<A2uiExample>().ToList();
        _processor.AgentMessage += json => Prepend("→ agent  " + json);
        _processor.Warning += text => Prepend("! " + text);
        _processor.DataChanged += surface => DataModelJson = surface.DataModelJson();
        Events.CollectionChanged += (_, _) => OnPropertyChanged(nameof(NoEvents));
        SelectedExample = Examples.FirstOrDefault();
#if DEBUG
        // Debug-only: SIMCTL_CHILD_A2UI_EXAMPLE=login-form opens a specific example (screenshot checks).
        if (Examples.FirstOrDefault(e => e.Key == Environment.GetEnvironmentVariable("A2UI_EXAMPLE")) is { } start)
            SelectedExample = start;
        RunDebugScript();
#endif
    }

    public bool NoEvents => Events.Count == 0;

    public IReadOnlyList<A2uiExample> Examples { get; }
    public ObservableCollection<A2uiSurface> Surfaces => _processor.Surfaces;
    public ObservableCollection<string> Events { get; } = new();

    [ObservableProperty] public partial A2uiExample? SelectedExample { get; set; }
    [ObservableProperty] public partial string Status { get; set; } = "";
    [ObservableProperty] public partial string DataModelJson { get; set; } = "{}";
    [ObservableProperty] public partial bool ShowMessages { get; set; }

    partial void OnSelectedExampleChanged(A2uiExample? value) => RenderNow();

    [RelayCommand]
    void RenderNow()
    {
        _streaming?.Cancel();
        _processor.Reset();
        Events.Clear();
        if (SelectedExample is not { } example)
            return;
        foreach (var message in example.Messages)
            _processor.Process(message);
        Status = Summary(example, example.Messages.Count);
    }

    /// <summary>Replays the messages one by one, like an agent streaming them over SSE/WebSocket.</summary>
    [RelayCommand]
    async Task StreamAsync()
    {
        _streaming?.Cancel();
        var cts = _streaming = new CancellationTokenSource();
        _processor.Reset();
        Events.Clear();
        DataModelJson = "{}";
        if (SelectedExample is not { } example)
            return;

        for (var i = 0; i < example.Messages.Count; i++)
        {
            Status = $"Streaming… {i}/{example.Messages.Count} messages";
            try
            {
                await Task.Delay(900, cts.Token);
            }
            catch (TaskCanceledException)
            {
                return;
            }
            _processor.Process(example.Messages[i]);
            Prepend("← agent  " + example.Messages[i].Select(kv => kv.Key).First(k => k != "version"));
        }
        Status = Summary(example, example.Messages.Count);
    }

#if DEBUG
    /// <summary>
    /// Debug-only automation for screenshot checks without touch, through the real node code paths:
    ///   A2UI_INPUT="email_field=a@b.co;password_field=secret123"  (TextField / CheckBox / Slider by component id)
    ///   A2UI_TAP="login_btn"                                      (executes a Button's action)
    /// </summary>
    void RunDebugScript()
    {
        var input = Environment.GetEnvironmentVariable("A2UI_INPUT");
        foreach (var pair in (input ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var eq = pair.IndexOf('=');
            if (eq < 0) continue;
            var value = pair[(eq + 1)..];
            switch (FindNode(pair[..eq]))
            {
                case TextFieldNode t: t.Value = value; break;
                case CheckBoxNode c: c.Value = value == "true"; break;
                case SliderNode sl when double.TryParse(value, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var d): sl.Value = d; break;
            }
        }
        if (FindNode(Environment.GetEnvironmentVariable("A2UI_TAP")) is ButtonNode button)
            button.ClickCommand.Execute(null);
    }

    A2uiNode? FindNode(string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        var stack = new Stack<A2uiNode>(Surfaces.Select(s => s.Root).OfType<A2uiNode>());
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            if (node.Id == id) return node;
            foreach (var child in node.ChildNodes) stack.Push(child);
        }
        return null;
    }
#endif

    string Summary(A2uiExample example, int messages)
    {
        var components = Surfaces.Sum(s => s.ComponentCount);
        return $"{example.Description} · {messages} messages · {components} components";
    }

    void Prepend(string line)
    {
        Events.Insert(0, line);
        while (Events.Count > 20)
            Events.RemoveAt(Events.Count - 1);
    }

    static A2uiExample? Load(string key)
    {
        try
        {
            using var stream = AssetLoader.Open(new Uri($"avares://IosApp1/Assets/A2ui/{key}.json"));
            using var reader = new StreamReader(stream);
            var raw = reader.ReadToEnd();
            if (JsonNode.Parse(raw) is not JsonObject doc || doc["messages"] is not JsonArray messages)
                return null;
            return new A2uiExample(
                key,
                doc["name"]?.ToString() ?? key,
                doc["description"]?.ToString() ?? "",
                messages.OfType<JsonObject>().ToList())
            {
                RawJson = messages.ToJsonString(A2uiSurface.PrettyJson),
            };
        }
        catch (Exception)
        {
            return null;
        }
    }
}
