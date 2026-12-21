using System;
using System.Collections.Generic;

namespace CaramelContentFramework.Core.Json;

public enum JsonKind
{
    Object,
    Array,
    String,
    Number,
    Boolean,
    Null
}

public abstract class JsonNode
{
    protected JsonNode(int line, int column)
    {
        Line = line;
        Column = column;
    }

    public abstract JsonKind Kind { get; }

    public int Line { get; }

    public int Column { get; }

    public static string Describe(JsonKind kind) => kind switch
    {
        JsonKind.Object => "an object",
        JsonKind.Array => "a list",
        JsonKind.String => "text",
        JsonKind.Number => "a number",
        JsonKind.Boolean => "true or false",
        _ => "null"
    };
}

public sealed class JsonObject : JsonNode
{
    private readonly List<KeyValuePair<string, JsonNode>> members = new();
    private readonly Dictionary<string, JsonNode> index = new(StringComparer.Ordinal);

    public JsonObject(int line = 0, int column = 0) : base(line, column)
    {
    }

    public override JsonKind Kind => JsonKind.Object;

    public IReadOnlyList<KeyValuePair<string, JsonNode>> Members => members;

    public bool TryGet(string key, out JsonNode node) => index.TryGetValue(key, out node!);

    public bool Contains(string key) => index.ContainsKey(key);

    public bool TryAdd(string key, JsonNode node)
    {
        if (index.ContainsKey(key))
        {
            return false;
        }

        index[key] = node;
        members.Add(new KeyValuePair<string, JsonNode>(key, node));
        return true;
    }

    public JsonObject With(string key, JsonNode node)
    {
        if (!TryAdd(key, node))
        {
            throw new ArgumentException($"Key '{key}' is already present.", nameof(key));
        }

        return this;
    }
}

public sealed class JsonArray : JsonNode
{
    private readonly List<JsonNode> items = new();

    public JsonArray(int line = 0, int column = 0) : base(line, column)
    {
    }

    public override JsonKind Kind => JsonKind.Array;

    public IReadOnlyList<JsonNode> Items => items;

    public JsonArray Add(JsonNode node)
    {
        items.Add(node);
        return this;
    }
}

public sealed class JsonString : JsonNode
{
    public JsonString(string value, int line = 0, int column = 0) : base(line, column)
    {
        Value = value;
    }

    public override JsonKind Kind => JsonKind.String;

    public string Value { get; }
}

public sealed class JsonNumber : JsonNode
{
    public JsonNumber(double value, bool isInteger, int line = 0, int column = 0) : base(line, column)
    {
        Value = value;
        IsInteger = isInteger;
    }

    public override JsonKind Kind => JsonKind.Number;

    public double Value { get; }

    public bool IsInteger { get; }
}

public sealed class JsonBoolean : JsonNode
{
    public JsonBoolean(bool value, int line = 0, int column = 0) : base(line, column)
    {
        Value = value;
    }

    public override JsonKind Kind => JsonKind.Boolean;

    public bool Value { get; }
}

public sealed class JsonNull : JsonNode
{
    public JsonNull(int line = 0, int column = 0) : base(line, column)
    {
    }

    public override JsonKind Kind => JsonKind.Null;
}
