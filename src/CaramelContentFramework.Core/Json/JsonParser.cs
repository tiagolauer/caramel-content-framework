using System.Globalization;
using System.Text;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Core.Json;

public sealed class JsonParser
{
    public const int MaxDepth = 64;

    private readonly string text;
    private int position;
    private int line = 1;
    private int column = 1;
    private int depth;
    private string? failure;

    private JsonParser(string text)
    {
        this.text = text;
    }

    public static Result<JsonNode> Parse(string text)
    {
        if (text is null)
        {
            return Result<JsonNode>.Fail("line 1, column 1: the file is empty");
        }

        var parser = new JsonParser(text);
        return parser.ParseDocument();
    }

    private Result<JsonNode> ParseDocument()
    {
        SkipByteOrderMark();
        SkipTrivia();
        if (failure is not null)
        {
            return Result<JsonNode>.Fail(failure);
        }

        if (AtEnd)
        {
            return Fail("the file is empty");
        }

        var root = ParseValue();
        if (root is null)
        {
            return Result<JsonNode>.Fail(failure!);
        }

        SkipTrivia();
        if (failure is not null)
        {
            return Result<JsonNode>.Fail(failure);
        }

        return AtEnd ? Result<JsonNode>.Ok(root) : Fail($"unexpected '{Current}' after the end of the document");
    }

    private bool AtEnd => position >= text.Length;

    private char Current => text[position];

    private Result<JsonNode> Fail(string message)
    {
        failure ??= $"line {line}, column {column}: {message}";
        return Result<JsonNode>.Fail(failure);
    }

    private JsonNode? Error(string message)
    {
        failure ??= $"line {line}, column {column}: {message}";
        return null;
    }

    private void Advance()
    {
        if (Current == '\n')
        {
            line++;
            column = 1;
        }
        else
        {
            column++;
        }

        position++;
    }

    private void SkipByteOrderMark()
    {
        if (!AtEnd && Current == '\uFEFF')
        {
            position++;
        }
    }

    private void SkipTrivia()
    {
        while (!AtEnd && failure is null)
        {
            var current = Current;
            if (char.IsWhiteSpace(current))
            {
                Advance();
                continue;
            }

            if (current != '/' || position + 1 >= text.Length)
            {
                return;
            }

            var next = text[position + 1];
            if (next == '/')
            {
                SkipLineComment();
                continue;
            }

            if (next == '*')
            {
                SkipBlockComment();
                continue;
            }

            return;
        }
    }

    private void SkipLineComment()
    {
        while (!AtEnd && Current != '\n')
        {
            Advance();
        }
    }

    private void SkipBlockComment()
    {
        var startLine = line;
        var startColumn = column;
        Advance();
        Advance();
        while (!AtEnd)
        {
            if (Current == '*' && position + 1 < text.Length && text[position + 1] == '/')
            {
                Advance();
                Advance();
                return;
            }

            Advance();
        }

        failure ??= $"line {startLine}, column {startColumn}: a /* comment */ is never closed";
    }

    private JsonNode? ParseValue()
    {
        if (AtEnd)
        {
            return Error("the document ends where a value was expected");
        }

        return Current switch
        {
            '{' => ParseObject(),
            '[' => ParseArray(),
            '"' => ParseStringNode(),
            't' => ParseLiteral("true", (l, c) => new JsonBoolean(true, l, c)),
            'f' => ParseLiteral("false", (l, c) => new JsonBoolean(false, l, c)),
            'n' => ParseLiteral("null", (l, c) => new JsonNull(l, c)),
            '-' => ParseNumber(),
            _ when char.IsDigit(Current) => ParseNumber(),
            '\'' => Error("text must use double quotes (\"), not single quotes"),
            _ => Error($"unexpected '{Current}' where a value was expected")
        };
    }

    private JsonNode? ParseObject()
    {
        if (++depth > MaxDepth)
        {
            return Error($"the document is nested deeper than {MaxDepth} levels");
        }

        var node = new JsonObject(line, column);
        Advance();
        SkipTrivia();
        while (failure is null)
        {
            if (AtEnd)
            {
                return Error("an object is never closed with '}'");
            }

            if (Current == '}')
            {
                Advance();
                depth--;
                return node;
            }

            if (Current != '"')
            {
                return Error(Current == '\'' ? "keys must use double quotes (\"), not single quotes" : $"expected a key in double quotes, found '{Current}'");
            }

            var keyLine = line;
            var keyColumn = column;
            var key = ParseString();
            if (key is null)
            {
                return null;
            }

            SkipTrivia();
            if (AtEnd || Current != ':')
            {
                return Error($"expected ':' after the key \"{key}\"");
            }

            Advance();
            SkipTrivia();
            var value = ParseValue();
            if (value is null)
            {
                return null;
            }

            if (!node.TryAdd(key, value))
            {
                line = keyLine;
                column = keyColumn;
                return Error($"the key \"{key}\" appears twice in the same object");
            }

            SkipTrivia();
            if (AtEnd)
            {
                return Error("an object is never closed with '}'");
            }

            if (Current == ',')
            {
                Advance();
                SkipTrivia();
                continue;
            }

            if (Current != '}')
            {
                return Error($"expected ',' or '}}' after the value of \"{key}\", found '{Current}'");
            }
        }

        return null;
    }

    private JsonNode? ParseArray()
    {
        if (++depth > MaxDepth)
        {
            return Error($"the document is nested deeper than {MaxDepth} levels");
        }

        var node = new JsonArray(line, column);
        Advance();
        SkipTrivia();
        while (failure is null)
        {
            if (AtEnd)
            {
                return Error("a list is never closed with ']'");
            }

            if (Current == ']')
            {
                Advance();
                depth--;
                return node;
            }

            var value = ParseValue();
            if (value is null)
            {
                return null;
            }

            node.Add(value);
            SkipTrivia();
            if (AtEnd)
            {
                return Error("a list is never closed with ']'");
            }

            if (Current == ',')
            {
                Advance();
                SkipTrivia();
                continue;
            }

            if (Current != ']')
            {
                return Error($"expected ',' or ']' in a list, found '{Current}'");
            }
        }

        return null;
    }

    private JsonNode? ParseStringNode()
    {
        var startLine = line;
        var startColumn = column;
        var value = ParseString();
        return value is null ? null : new JsonString(value, startLine, startColumn);
    }

    private string? ParseString()
    {
        var builder = new StringBuilder();
        Advance();
        while (!AtEnd)
        {
            var current = Current;
            if (current == '"')
            {
                Advance();
                return builder.ToString();
            }

            if (current == '\n' || current == '\r')
            {
                Error("text is not closed before the end of the line");
                return null;
            }

            if (current < ' ')
            {
                Error("text contains a control character; write it as an escape such as \\t");
                return null;
            }

            if (current == '\\')
            {
                if (!AppendEscape(builder))
                {
                    return null;
                }

                continue;
            }

            builder.Append(current);
            Advance();
        }

        Error("text is not closed with '\"'");
        return null;
    }

    private bool AppendEscape(StringBuilder builder)
    {
        Advance();
        if (AtEnd)
        {
            Error("the document ends inside an escape sequence");
            return false;
        }

        var escape = Current;
        switch (escape)
        {
            case '"':
            case '\\':
            case '/':
                builder.Append(escape);
                break;
            case 'b':
                builder.Append('\b');
                break;
            case 'f':
                builder.Append('\f');
                break;
            case 'n':
                builder.Append('\n');
                break;
            case 'r':
                builder.Append('\r');
                break;
            case 't':
                builder.Append('\t');
                break;
            case 'u':
                return AppendUnicodeEscape(builder);
            default:
                Error($"'\\{escape}' is not a valid escape sequence");
                return false;
        }

        Advance();
        return true;
    }

    private bool AppendUnicodeEscape(StringBuilder builder)
    {
        if (position + 4 >= text.Length)
        {
            Error("'\\u' needs four hexadecimal digits");
            return false;
        }

        var hex = text.Substring(position + 1, 4);
        if (!int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code))
        {
            Error($"'\\u{hex}' is not a valid unicode escape");
            return false;
        }

        builder.Append((char)code);
        for (var i = 0; i < 5; i++)
        {
            Advance();
        }

        return true;
    }

    private JsonNode? ParseNumber()
    {
        var startLine = line;
        var startColumn = column;
        var start = position;
        var isInteger = true;
        if (Current == '-')
        {
            Advance();
        }

        if (AtEnd || !char.IsDigit(Current))
        {
            return Error("a number needs at least one digit");
        }

        while (!AtEnd && char.IsDigit(Current))
        {
            Advance();
        }

        if (!AtEnd && Current == '.')
        {
            isInteger = false;
            Advance();
            if (AtEnd || !char.IsDigit(Current))
            {
                return Error("a decimal point must be followed by digits");
            }

            while (!AtEnd && char.IsDigit(Current))
            {
                Advance();
            }
        }

        if (!AtEnd && (Current == 'e' || Current == 'E'))
        {
            isInteger = false;
            Advance();
            if (!AtEnd && (Current == '+' || Current == '-'))
            {
                Advance();
            }

            if (AtEnd || !char.IsDigit(Current))
            {
                return Error("an exponent must be followed by digits");
            }

            while (!AtEnd && char.IsDigit(Current))
            {
                Advance();
            }
        }

        var raw = text.Substring(start, position - start);
        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            return Error($"'{raw}' is not a valid number");
        }

        return new JsonNumber(value, isInteger, startLine, startColumn);
    }

    private JsonNode? ParseLiteral(string literal, System.Func<int, int, JsonNode> create)
    {
        if (position + literal.Length > text.Length || string.CompareOrdinal(text, position, literal, 0, literal.Length) != 0)
        {
            return Error($"unexpected '{Current}' where a value was expected");
        }

        var startLine = line;
        var startColumn = column;
        for (var i = 0; i < literal.Length; i++)
        {
            Advance();
        }

        return create(startLine, startColumn);
    }
}
