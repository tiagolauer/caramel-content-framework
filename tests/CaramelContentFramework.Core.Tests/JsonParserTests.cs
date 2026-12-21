using CaramelContentFramework.Core.Json;
using Xunit;

namespace CaramelContentFramework.Core.Tests;

public sealed class JsonParserTests
{
    [Fact]
    public void ParsesNestedDocumentWithPositions()
    {
        var result = JsonParser.Parse("{\n  \"a\": [1, 2.5, \"x\", true, null]\n}");

        Assert.True(result.IsSuccess);
        var root = Assert.IsType<JsonObject>(result.Value);
        Assert.True(root.TryGet("a", out var node));
        var array = Assert.IsType<JsonArray>(node);
        Assert.Equal(5, array.Items.Count);
        Assert.True(((JsonNumber)array.Items[0]).IsInteger);
        Assert.False(((JsonNumber)array.Items[1]).IsInteger);
        Assert.Equal(2, array.Line);
        Assert.Equal(8, array.Column);
    }

    [Fact]
    public void AcceptsCommentsAndTrailingCommas()
    {
        var result = JsonParser.Parse("// header\n{ /* inline */ \"a\": [1, 2,], }");

        Assert.True(result.IsSuccess);
    }

    [Theory]
    [InlineData("{ \"a\": 1 \"b\": 2 }", "line 1, column 10")]
    [InlineData("{ 'a': 1 }", "double quotes")]
    [InlineData("{ \"a\": 1, \"a\": 2 }", "appears twice")]
    [InlineData("[1, 2", "never closed")]
    [InlineData("\"text", "not closed")]
    [InlineData("{ \"a\": tru }", "unexpected")]
    [InlineData("", "empty")]
    [InlineData("/* open", "never closed")]
    public void ReportsReadableErrors(string text, string expected)
    {
        var result = JsonParser.Parse(text);

        Assert.True(result.IsFailure);
        Assert.Contains(expected, result.Error);
    }

    [Fact]
    public void DecodesEscapes()
    {
        var result = JsonParser.Parse("\"a\\n\\u00e9\\\"\"");

        Assert.Equal("a\né\"", ((JsonString)result.Value).Value);
    }

    [Fact]
    public void RejectsDocumentsNestedTooDeep()
    {
        var text = new string('[', JsonParser.MaxDepth + 1) + new string(']', JsonParser.MaxDepth + 1);

        var result = JsonParser.Parse(text);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void WriterOutputParsesBackToTheSameValues()
    {
        var node = new JsonObject()
            .With("text", new JsonString("quote \" and \\ and \n"))
            .With("number", new JsonNumber(42, true))
            .With("list", new JsonArray().Add(new JsonBoolean(true)).Add(new JsonNull()));

        var parsed = JsonParser.Parse(JsonWriter.Write(node));

        var root = Assert.IsType<JsonObject>(parsed.Value);
        Assert.True(root.TryGet("text", out var text));
        Assert.Equal("quote \" and \\ and \n", ((JsonString)text).Value);
        Assert.True(root.TryGet("number", out var number));
        Assert.Equal(42, ((JsonNumber)number).Value);
    }
}
