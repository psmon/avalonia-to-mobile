using System;
using System.Collections.Generic;
using Avalonia.Media;

namespace IosApp1.A2ui;

/// <summary>
/// Maps A2UI icon names (camelCase Material names) to vector paths. Using geometry instead of font glyphs
/// avoids the "?" boxes the bundled Inter font shows for missing symbols.
/// Paths are from Material Icons (Apache-2.0), 24x24 viewbox.
/// </summary>
public static class A2uiIcons
{
    static readonly Dictionary<string, string> Paths = new(StringComparer.OrdinalIgnoreCase)
    {
        ["send"] = "M2.01 21L23 12 2.01 3 2 10l15 2-15 2z",
        ["favorite"] = "M12 21.35l-1.45-1.32C5.4 15.36 2 12.28 2 8.5 2 5.42 4.42 3 7.5 3c1.74 0 3.41.81 4.5 2.09C13.09 3.81 14.76 3 16.5 3 19.58 3 22 5.42 22 8.5c0 3.78-3.4 6.86-8.55 11.54L12 21.35z",
        ["star"] = "M12 17.27L18.18 21l-1.64-7.03L22 9.24l-7.19-.61L12 2 9.19 8.63 2 9.24l5.46 4.73L5.82 21z",
        ["play"] = "M8 5v14l11-7z",
        ["playArrow"] = "M8 5v14l11-7z",
        ["pause"] = "M6 19h4V5H6v14zm8-14v14h4V5h-4z",
        ["skipNext"] = "M6 18l8.5-6L6 6v12zM16 6v12h2V6h-2z",
        ["skipPrevious"] = "M6 6h2v12H6zm3.5 6l8.5 6V6z",
        ["warning"] = "M1 21h22L12 2 1 21zm12-3h-2v-2h2v2zm0-4h-2v-4h2v4z",
        ["calendarToday"] = "M20 3h-1V1h-2v2H7V1H5v2H4c-1.1 0-2 .9-2 2v16c0 1.1.9 2 2 2h16c1.1 0 2-.9 2-2V5c0-1.1-.9-2-2-2zm0 18H4V8h16v13z",
        ["check"] = "M9 16.17L4.83 12l-1.42 1.41L9 19 21 7l-1.41-1.41z",
        ["close"] = "M19 6.41L17.59 5 12 10.59 6.41 5 5 6.41 10.59 12 5 17.59 6.41 19 12 13.41 17.59 19 19 17.59 13.41 12z",
        ["add"] = "M19 13h-6v6h-2v-6H5v-2h6V5h2v6h6v2z",
        ["info"] = "M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm1 15h-2v-6h2v6zm0-8h-2V7h2v2z",
    };

    // Fallback for names not in the table: a "help" circle.
    const string Unknown =
        "M12 2C6.48 2 2 6.48 2 12s4.48 10 10 10 10-4.48 10-10S17.52 2 12 2zm1 17h-2v-2h2v2zm2.07-7.75l-.9.92C13.45 12.9 13 13.5 13 15h-2v-.5c0-1.1.45-2.1 1.17-2.83l1.24-1.26c.37-.36.59-.86.59-1.41 0-1.1-.9-2-2-2s-2 .9-2 2H8c0-2.21 1.79-4 4-4s4 1.79 4 4c0 .88-.36 1.68-.93 2.25z";

    static readonly Dictionary<string, Geometry> Cache = new(StringComparer.OrdinalIgnoreCase);

    public static Geometry Get(string? name)
    {
        var key = string.IsNullOrEmpty(name) ? "" : name;
        if (Cache.TryGetValue(key, out var geometry))
            return geometry;
        geometry = Geometry.Parse(Paths.GetValueOrDefault(key, Unknown));
        Cache[key] = geometry;
        return geometry;
    }
}
