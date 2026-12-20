using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace IosApp1.A2ui;

/// <summary>
/// Evaluates A2UI dynamic values: literals, {"@path": ...} bindings and {"@call": ...} function calls,
/// plus the basic catalog's renderer-side functions (formatString, formatDate, required, email, ...).
/// Values flow as plain CLR objects: string, double, bool, null, List&lt;object?&gt; or JsonNode (objects/arrays).
/// </summary>
public static class A2uiEval
{
    public static object? Eval(JsonNode? node, A2uiSurface surface, string scope)
    {
        switch (node)
        {
            case null:
                return null;
            case JsonValue v:
                return ToPrimitive(v);
            case JsonArray a:
                return a.Select(x => Eval(x, surface, scope)).ToList();
            case JsonObject o when o["@path"] is JsonValue p:
                return ToPrimitive(surface.Data.Get(A2uiDataModel.Resolve(p.ToString(), scope)));
            case JsonObject o when o["@call"] is JsonValue c:
                return Call(c.ToString(), o["args"] as JsonObject, surface, scope);
            default:
                return node;
        }
    }

    public static object? ToPrimitive(JsonNode? node)
    {
        if (node is not JsonValue v)
            return node;
        return v.GetValueKind() switch
        {
            JsonValueKind.String => v.GetValue<string>(),
            JsonValueKind.Number => v.GetValue<double>(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null,
        };
    }

    public static JsonNode? ToJsonNode(object? value) => value switch
    {
        null => null,
        string s => JsonValue.Create(s),
        double d => JsonValue.Create(d),
        bool b => JsonValue.Create(b),
        JsonNode n => n.DeepClone(),
        List<object?> list => new JsonArray(list.Select(ToJsonNode).ToArray()),
        _ => JsonValue.Create(value.ToString()),
    };

    public static string ToStr(object? value) => value switch
    {
        null => "",
        string s => s,
        double d => d.ToString("0.##########", CultureInfo.InvariantCulture),
        bool b => b ? "true" : "false",
        JsonNode n => n.ToJsonString(),
        List<object?> list => string.Join(", ", list.Select(ToStr)),
        _ => value.ToString() ?? "",
    };

    public static bool ToBool(object? value) => value switch
    {
        bool b => b,
        double d => d != 0,
        string s => s.Length > 0 && !s.Equals("false", StringComparison.OrdinalIgnoreCase),
        null => false,
        _ => true,
    };

    public static double? ToDouble(object? value) => value switch
    {
        double d => d,
        string s when double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) => d,
        bool b => b ? 1 : 0,
        _ => null,
    };

    // ---------------------------------------------------------------- functions

    static object? Call(string name, JsonObject? rawArgs, A2uiSurface surface, string scope)
    {
        if (name == "formatString")
            return FormatString(ToStr(Eval(rawArgs?["value"], surface, scope)), surface, scope);

        var args = new Dictionary<string, object?>();
        if (rawArgs != null)
            foreach (var (key, value) in rawArgs)
                args[key] = Eval(value, surface, scope);
        return Invoke(name, args);
    }

    static object? Invoke(string name, Dictionary<string, object?> a)
    {
        object? Arg(string key) => a.TryGetValue(key, out var v) ? v : null;

        switch (name)
        {
            case "required":
                return Arg("value") switch
                {
                    null => false,
                    string s => s.Length > 0,
                    List<object?> l => l.Count > 0,
                    JsonArray arr => arr.Count > 0,
                    _ => true,
                };
            case "email":
                return Regex.IsMatch(ToStr(Arg("value")), @"^[^\s@]+@[^\s@]+\.[^\s@]+$");
            case "regex":
                try
                {
                    var pattern = ToStr(Arg("pattern"));
                    var value = ToStr(Arg("value"));
                    return pattern.Length <= 256 && value.Length <= 4096 &&
                           Regex.IsMatch(value, pattern, RegexOptions.None, TimeSpan.FromMilliseconds(50));
                }
                catch (Exception)
                {
                    return false;
                }
            case "length":
            {
                var len = Arg("value") switch
                {
                    List<object?> l => l.Count,
                    JsonArray arr => arr.Count,
                    var v => ToStr(v).Length,
                };
                var min = ToDouble(Arg("min"));
                var max = ToDouble(Arg("max"));
                return (min is null || len >= min) && (max is null || len <= max);
            }
            case "numeric":
            {
                var v = ToDouble(Arg("value"));
                var min = ToDouble(Arg("min"));
                var max = ToDouble(Arg("max"));
                return v is not null && (min is null || v >= min) && (max is null || v <= max);
            }
            case "and":
                return Arg("values") is List<object?> all && all.All(ToBool);
            case "or":
                return Arg("values") is List<object?> any && any.Any(ToBool);
            case "not":
                return !ToBool(Arg("value"));
            case "formatNumber":
                return FormatNumber(ToDouble(Arg("value")), ToDouble(Arg("decimals")),
                    Arg("grouping") is not false);
            case "formatCurrency":
                return FormatCurrency(ToDouble(Arg("value")), ToStr(Arg("currency")));
            case "formatDate":
                return FormatDate(ToStr(Arg("value")), ToStr(Arg("format")));
            case "pluralize":
                return Pluralize(ToDouble(Arg("value")) ?? 0, a);
            default:
                // openUrl and unknown functions have no value in a binding context.
                return null;
        }
    }

    static string FormatNumber(double? value, double? decimals, bool grouping)
    {
        if (value is null)
            return "";
        var culture = CultureInfo.CurrentCulture;
        if (decimals is { } d)
            return value.Value.ToString((grouping ? "N" : "F") + (int)d, culture);
        return value.Value.ToString(grouping ? "#,##0.###" : "0.###", culture);
    }

    static string FormatCurrency(double? value, string currency)
    {
        if (value is null)
            return "";
        var nfi = (NumberFormatInfo)CultureInfo.CurrentCulture.NumberFormat.Clone();
        var (symbol, digits) = currency.ToUpperInvariant() switch
        {
            "USD" => ("$", 2),
            "EUR" => ("€", 2),
            "GBP" => ("£", 2),
            "JPY" => ("¥", 0),
            "KRW" => ("₩", 0),
            "" => (nfi.CurrencySymbol, nfi.CurrencyDecimalDigits),
            var code => (code + " ", 2),
        };
        nfi.CurrencySymbol = symbol;
        return value.Value.ToString("C" + digits, nfi);
    }

    static string FormatDate(string value, string tr35)
    {
        if (!DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var dto))
            return value;
        var local = dto.ToLocalTime();
        try
        {
            return local.ToString(Tr35ToDotNet(string.IsNullOrEmpty(tr35) ? "yyyy-MM-dd" : tr35),
                CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            return value;
        }
    }

    /// <summary>Converts a Unicode TR35 date pattern ("E, MMM d", "h:mm a") to a .NET custom format.</summary>
    static string Tr35ToDotNet(string pattern)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < pattern.Length;)
        {
            var c = pattern[i];
            if (c == '\'')
            {
                var end = pattern.IndexOf('\'', i + 1);
                if (end < 0) end = pattern.Length - 1;
                sb.Append(pattern, i, end - i + 1);
                i = end + 1;
                continue;
            }
            var run = 1;
            while (i + run < pattern.Length && pattern[i + run] == c)
                run++;
            sb.Append(c switch
            {
                'E' => run >= 4 ? "dddd" : "ddd",
                'a' => "tt",
                'y' => run == 2 ? "yy" : "yyyy",
                'M' => new string('M', Math.Min(run, 4)),
                'd' or 'H' or 'h' or 'm' or 's' => new string(c, Math.Min(run, 2)),
                'S' => new string('f', Math.Min(run, 7)),
                'z' or 'Z' or 'X' or 'x' => "zzz",
                _ when char.IsLetter(c) => "",
                _ => new string(c, run),
            });
            i += run;
        }
        var result = sb.ToString();
        return result.Length == 1 ? "%" + result : result;
    }

    static string Pluralize(double value, Dictionary<string, object?> a)
    {
        string? Pick(string key) => a.TryGetValue(key, out var v) && v is not null ? ToStr(v) : null;
        var exact = value switch
        {
            0 => Pick("zero"),
            1 => Pick("one"),
            2 => Pick("two"),
            _ => null,
        };
        return exact ?? Pick("other") ?? "";
    }

    // ---------------------------------------------------------------- formatString

    /// <summary>Interpolates ${...} blocks: data paths, literals and nested function calls.</summary>
    public static string FormatString(string template, A2uiSurface surface, string scope)
    {
        var sb = new StringBuilder();
        var i = 0;
        while (i < template.Length)
        {
            if (template[i] == '\\' && i + 2 < template.Length && template[i + 1] == '$' && template[i + 2] == '{')
            {
                sb.Append("${");
                i += 3;
                continue;
            }
            if (template[i] == '$' && i + 1 < template.Length && template[i + 1] == '{')
            {
                var end = FindClose(template, i + 2);
                if (end < 0)
                {
                    sb.Append(template, i, template.Length - i);
                    break;
                }
                sb.Append(ToStr(EvalExpression(template[(i + 2)..end].Trim(), surface, scope)));
                i = end + 1;
                continue;
            }
            sb.Append(template[i]);
            i++;
        }
        return sb.ToString();
    }

    static int FindClose(string s, int start)
    {
        var depth = 1;
        var quote = '\0';
        for (var j = start; j < s.Length; j++)
        {
            var c = s[j];
            if (quote != '\0')
            {
                if (c == quote) quote = '\0';
                continue;
            }
            switch (c)
            {
                case '\'' or '"':
                    quote = c;
                    break;
                case '{':
                    depth++;
                    break;
                case '}' when --depth == 0:
                    return j;
            }
        }
        return -1;
    }

    static readonly Regex CallPattern = new(@"^([A-Za-z_]\w*)\s*\((.*)\)$", RegexOptions.Singleline);

    static object? EvalExpression(string expr, A2uiSurface surface, string scope)
    {
        if (expr.Length == 0)
            return null;
        if (expr.StartsWith("${") && expr.EndsWith('}') && FindClose(expr, 2) == expr.Length - 1)
            return EvalExpression(expr[2..^1].Trim(), surface, scope);
        if (expr.Length >= 2 && (expr[0] == '\'' || expr[0] == '"') && expr[^1] == expr[0])
            return expr[1..^1];
        if (double.TryParse(expr, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
            return number;
        switch (expr)
        {
            case "true": return true;
            case "false": return false;
            case "null": return null;
        }

        var call = CallPattern.Match(expr);
        if (call.Success)
        {
            var name = call.Groups[1].Value;
            var args = new Dictionary<string, object?>();
            foreach (var part in SplitTopLevel(call.Groups[2].Value, ','))
            {
                var colon = IndexOfTopLevel(part, ':');
                if (colon < 0) continue;
                args[part[..colon].Trim()] = EvalExpression(part[(colon + 1)..].Trim(), surface, scope);
            }
            return name == "formatString"
                ? FormatString(ToStr(args.GetValueOrDefault("value")), surface, scope)
                : Invoke(name, args);
        }

        return ToPrimitive(surface.Data.Get(A2uiDataModel.Resolve(expr, scope)));
    }

    static IEnumerable<string> SplitTopLevel(string s, char separator)
    {
        var start = 0;
        int index;
        while ((index = IndexOfTopLevel(s, separator, start)) >= 0)
        {
            yield return s[start..index];
            start = index + 1;
        }
        if (start < s.Length)
            yield return s[start..];
    }

    static int IndexOfTopLevel(string s, char target, int start = 0)
    {
        var depth = 0;
        var quote = '\0';
        for (var j = start; j < s.Length; j++)
        {
            var c = s[j];
            if (quote != '\0')
            {
                if (c == quote) quote = '\0';
                continue;
            }
            if (c is '\'' or '"') quote = c;
            else if (c is '(' or '{' or '[') depth++;
            else if (c is ')' or '}' or ']') depth--;
            else if (c == target && depth == 0) return j;
        }
        return -1;
    }
}
