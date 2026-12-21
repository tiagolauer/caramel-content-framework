using System;
using System.Globalization;
using System.Text;

namespace CaramelContentFramework.Core.Json;

public static class JsonWriter
{
    private const string Indent = "  ";

    public static string Write(JsonNode node)
    {
        var builder = new StringBuilder();
        WriteNode(builder, node, 0);
        builder.Append('\n');
        return builder.ToString();
    }

    private static void WriteNode(StringBuilder builder, JsonNode node, int level)
    {
        switch (node)
        {
            case JsonObject jsonObject:
                WriteObject(builder, jsonObject, level);
                break;
            case JsonArray jsonArray:
                WriteArray(builder, jsonArray, level);
                break;
            case JsonString jsonString:
                WriteString(builder, jsonString.Value);
                break;
            case JsonNumber jsonNumber:
                builder.Append(jsonNumber.IsInteger
                    ? ((long)jsonNumber.Value).ToString(CultureInfo.InvariantCulture)
                    : jsonNumber.Value.ToString("R", CultureInfo.InvariantCulture));
                break;
            case JsonBoolean jsonBoolean:
                builder.Append(jsonBoolean.Value ? "true" : "false");
                break;
            case JsonNull:
                builder.Append("null");
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(node), node.Kind, "Unsupported JSON node.");
        }
    }

    private static void WriteObject(StringBuilder builder, JsonObject node, int level)
    {
        if (node.Members.Count == 0)
        {
            builder.Append("{}");
            return;
        }

        builder.Append("{\n");
        for (var i = 0; i < node.Members.Count; i++)
        {
            var member = node.Members[i];
            AppendIndent(builder, level + 1);
            WriteString(builder, member.Key);
            builder.Append(": ");
            WriteNode(builder, member.Value, level + 1);
            builder.Append(i < node.Members.Count - 1 ? ",\n" : "\n");
        }

        AppendIndent(builder, level);
        builder.Append('}');
    }

    private static void WriteArray(StringBuilder builder, JsonArray node, int level)
    {
        if (node.Items.Count == 0)
        {
            builder.Append("[]");
            return;
        }

        builder.Append("[\n");
        for (var i = 0; i < node.Items.Count; i++)
        {
            AppendIndent(builder, level + 1);
            WriteNode(builder, node.Items[i], level + 1);
            builder.Append(i < node.Items.Count - 1 ? ",\n" : "\n");
        }

        AppendIndent(builder, level);
        builder.Append(']');
    }

    private static void AppendIndent(StringBuilder builder, int level)
    {
        for (var i = 0; i < level; i++)
        {
            builder.Append(Indent);
        }
    }

    private static void WriteString(StringBuilder builder, string value)
    {
        builder.Append('"');
        foreach (var character in value)
        {
            switch (character)
            {
                case '"':
                    builder.Append("\\\"");
                    break;
                case '\\':
                    builder.Append("\\\\");
                    break;
                case '\n':
                    builder.Append("\\n");
                    break;
                case '\r':
                    builder.Append("\\r");
                    break;
                case '\t':
                    builder.Append("\\t");
                    break;
                case '\b':
                    builder.Append("\\b");
                    break;
                case '\f':
                    builder.Append("\\f");
                    break;
                default:
                    if (character < ' ')
                    {
                        builder.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        builder.Append(character);
                    }

                    break;
            }
        }

        builder.Append('"');
    }
}
