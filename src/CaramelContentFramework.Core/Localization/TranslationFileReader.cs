using System.Collections.Generic;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.Json;

namespace CaramelContentFramework.Core.Localization;

public static class TranslationFileReader
{
    private const string RootPath = "$";

    public static IReadOnlyDictionary<string, string> Read(string text, string file, DiagnosticBag diagnostics)
    {
        var entries = new Dictionary<string, string>(System.StringComparer.Ordinal);
        var document = JsonParser.Parse(text);
        if (document.IsFailure)
        {
            diagnostics.Error(DiagnosticCodes.JsonSyntax, document.Error!, new SourceLocation(file));
            return entries;
        }

        if (document.Value is not JsonObject root)
        {
            diagnostics.Error(
                DiagnosticCodes.WrongType,
                "a translation file must be an object such as { \"English text\": \"translated text\" }",
                new SourceLocation(file, RootPath, document.Value.Line, document.Value.Column));
            return entries;
        }

        foreach (var member in root.Members)
        {
            if (member.Value is not JsonString translated)
            {
                diagnostics.Error(
                    DiagnosticCodes.WrongType,
                    $"the translation of \"{member.Key}\" must be text, found {JsonNode.Describe(member.Value.Kind)}",
                    new SourceLocation(file, $"{RootPath}[\"{member.Key}\"]", member.Value.Line, member.Value.Column));
                continue;
            }

            if (member.Key.Trim().Length == 0)
            {
                diagnostics.Error(
                    DiagnosticCodes.InvalidValue,
                    "an empty text cannot be translated",
                    new SourceLocation(file, RootPath, member.Value.Line, member.Value.Column));
                continue;
            }

            entries[member.Key] = translated.Value;
        }

        return entries;
    }
}
