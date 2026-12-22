using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using CaramelContentFramework.Core.Diagnostics;

namespace CaramelContentFramework.Core.Json;

public sealed class ObjectReader
{
    private readonly JsonObject node;
    private readonly DiagnosticBag diagnostics;
    private readonly HashSet<string> knownFields = new(StringComparer.Ordinal);

    public ObjectReader(JsonObject node, string file, string path, DiagnosticBag diagnostics)
    {
        this.node = node;
        this.diagnostics = diagnostics;
        File = file;
        Path = path;
    }

    public string File { get; }

    public string Path { get; }

    public bool Failed { get; private set; }

    public SourceLocation Location => LocationOf(node, Path);

    public SourceLocation LocationOf(JsonNode target, string path) => new(File, path, target.Line, target.Column);

    public string? RequiredString(string name, Regex? pattern = null, string? patternHint = null)
    {
        knownFields.Add(name);
        if (!node.TryGet(name, out var value))
        {
            ReportError(DiagnosticCodes.MissingRequiredField, $"'{name}' is required", node, Path);
            return null;
        }

        return ReadString(name, value, pattern, patternHint);
    }

    public string? OptionalString(string name, string? fallback, Regex? pattern = null, string? patternHint = null)
    {
        knownFields.Add(name);
        if (!node.TryGet(name, out var value) || value is JsonNull)
        {
            return fallback;
        }

        return ReadString(name, value, pattern, patternHint) ?? fallback;
    }

    public int? RequiredInt(string name, int min, int max)
    {
        knownFields.Add(name);
        if (!node.TryGet(name, out var value))
        {
            ReportError(DiagnosticCodes.MissingRequiredField, $"'{name}' is required", node, Path);
            return null;
        }

        return ReadInt(name, value, min, max);
    }

    public int OptionalInt(string name, int fallback, int min, int max)
    {
        knownFields.Add(name);
        if (!node.TryGet(name, out var value) || value is JsonNull)
        {
            return fallback;
        }

        return ReadInt(name, value, min, max) ?? fallback;
    }

    public bool OptionalBool(string name, bool fallback)
    {
        knownFields.Add(name);
        if (!node.TryGet(name, out var value) || value is JsonNull)
        {
            return fallback;
        }

        if (value is JsonBoolean boolean)
        {
            return boolean.Value;
        }

        ReportWrongType(name, value, JsonKind.Boolean);
        return fallback;
    }

    public TEnum OptionalEnum<TEnum>(string name, TEnum fallback) where TEnum : struct, Enum
    {
        knownFields.Add(name);
        if (!node.TryGet(name, out var value) || value is JsonNull)
        {
            return fallback;
        }

        return ReadEnum<TEnum>(name, value) ?? fallback;
    }

    public TEnum? RequiredEnum<TEnum>(string name) where TEnum : struct, Enum
    {
        knownFields.Add(name);
        if (!node.TryGet(name, out var value))
        {
            ReportError(DiagnosticCodes.MissingRequiredField, $"'{name}' is required", node, Path);
            return null;
        }

        return ReadEnum<TEnum>(name, value);
    }

    public ObjectReader? OptionalObject(string name)
    {
        knownFields.Add(name);
        if (!node.TryGet(name, out var value) || value is JsonNull)
        {
            return null;
        }

        if (value is JsonObject child)
        {
            return new ObjectReader(child, File, ChildPath(name), diagnostics);
        }

        ReportWrongType(name, value, JsonKind.Object);
        return null;
    }

    public IReadOnlyList<ObjectReader> OptionalObjectArray(string name)
    {
        var array = OptionalArray(name);
        if (array is null)
        {
            return Array.Empty<ObjectReader>();
        }

        var readers = new List<ObjectReader>();
        for (var i = 0; i < array.Items.Count; i++)
        {
            var itemPath = $"{ChildPath(name)}[{i}]";
            if (array.Items[i] is JsonObject child)
            {
                readers.Add(new ObjectReader(child, File, itemPath, diagnostics));
                continue;
            }

            ReportError(
                DiagnosticCodes.WrongType,
                $"each entry of '{name}' must be {JsonNode.Describe(JsonKind.Object)}, found {JsonNode.Describe(array.Items[i].Kind)}",
                array.Items[i],
                itemPath);
        }

        return readers;
    }

    public IReadOnlyList<string> OptionalStringArray(string name)
    {
        var array = OptionalArray(name);
        if (array is null)
        {
            return Array.Empty<string>();
        }

        var values = new List<string>();
        for (var i = 0; i < array.Items.Count; i++)
        {
            if (array.Items[i] is JsonString text)
            {
                values.Add(text.Value);
                continue;
            }

            ReportError(
                DiagnosticCodes.WrongType,
                $"each entry of '{name}' must be {JsonNode.Describe(JsonKind.String)}, found {JsonNode.Describe(array.Items[i].Kind)}",
                array.Items[i],
                $"{ChildPath(name)}[{i}]");
        }

        return values;
    }

    public JsonArray? OptionalArray(string name)
    {
        knownFields.Add(name);
        if (!node.TryGet(name, out var value) || value is JsonNull)
        {
            return null;
        }

        if (value is JsonArray array)
        {
            return array;
        }

        ReportWrongType(name, value, JsonKind.Array);
        return null;
    }

    public void ReportUnknownFields()
    {
        foreach (var member in node.Members)
        {
            if (knownFields.Contains(member.Key))
            {
                continue;
            }

            var suggestion = TextDistance.ClosestMatch(member.Key, knownFields);
            var hint = suggestion is null ? string.Empty : $"; did you mean '{suggestion}'?";
            diagnostics.Warning(
                DiagnosticCodes.UnknownField,
                $"'{member.Key}' is not a known field and is ignored{hint}",
                LocationOf(member.Value, ChildPath(member.Key)));
        }
    }

    public void ReportInvalid(string name, string message, string code = DiagnosticCodes.InvalidValue)
    {
        var target = node.TryGet(name, out var value) ? value : node;
        ReportError(code, message, target, ChildPath(name));
    }

    public string ChildPath(string name) => $"{Path}.{name}";

    private string? ReadString(string name, JsonNode value, Regex? pattern, string? patternHint)
    {
        if (value is not JsonString text)
        {
            ReportWrongType(name, value, JsonKind.String);
            return null;
        }

        if (text.Value.Trim().Length == 0)
        {
            ReportError(DiagnosticCodes.InvalidValue, $"'{name}' cannot be empty", value, ChildPath(name));
            return null;
        }

        if (pattern is not null && !pattern.IsMatch(text.Value))
        {
            var hint = patternHint is null ? string.Empty : $" ({patternHint})";
            ReportError(DiagnosticCodes.InvalidValue, $"'{name}' has an invalid value \"{text.Value}\"{hint}", value, ChildPath(name));
            return null;
        }

        return text.Value;
    }

    private int? ReadInt(string name, JsonNode value, int min, int max)
    {
        if (value is not JsonNumber number)
        {
            ReportWrongType(name, value, JsonKind.Number);
            return null;
        }

        if (!number.IsInteger || number.Value < int.MinValue || number.Value > int.MaxValue)
        {
            ReportError(DiagnosticCodes.InvalidValue, $"'{name}' must be a whole number", value, ChildPath(name));
            return null;
        }

        var result = (int)number.Value;
        if (result < min || result > max)
        {
            ReportError(DiagnosticCodes.InvalidValue, $"'{name}' must be between {min} and {max}; found {result}", value, ChildPath(name));
            return null;
        }

        return result;
    }

    private TEnum? ReadEnum<TEnum>(string name, JsonNode value) where TEnum : struct, Enum
    {
        if (value is not JsonString text)
        {
            ReportWrongType(name, value, JsonKind.String);
            return null;
        }

        var normalized = text.Value.Replace("_", string.Empty).Replace("-", string.Empty);
        if (!int.TryParse(normalized, out _) && Enum.TryParse<TEnum>(normalized, true, out var parsed))
        {
            return parsed;
        }

        var allowed = Enum.GetNames(typeof(TEnum)).Select(ToCamelCase).ToArray();
        ReportError(
            DiagnosticCodes.InvalidValue,
            $"'{name}' must be one of {string.Join(", ", allowed)}; found \"{text.Value}\"",
            value,
            ChildPath(name));
        return null;
    }

    private void ReportWrongType(string name, JsonNode value, JsonKind expected) =>
        ReportError(
            DiagnosticCodes.WrongType,
            $"'{name}' must be {JsonNode.Describe(expected)}, found {JsonNode.Describe(value.Kind)}",
            value,
            ChildPath(name));

    private void ReportError(string code, string message, JsonNode target, string path)
    {
        Failed = true;
        diagnostics.Error(code, message, LocationOf(target, path));
    }

    private static string ToCamelCase(string value) =>
        value.Length == 0 ? value : char.ToLowerInvariant(value[0]) + value.Substring(1);
}
