using System.Collections.Generic;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.Json;
using CaramelContentFramework.Core.Versioning;

namespace CaramelContentFramework.Core.Packs;

public static class PackManifestParser
{
    private const string RootPath = "$";

    public static PackManifest? Parse(string text, string file, DiagnosticBag diagnostics)
    {
        var document = JsonParser.Parse(text);
        if (document.IsFailure)
        {
            diagnostics.Error(DiagnosticCodes.JsonSyntax, document.Error!, new SourceLocation(file));
            return null;
        }

        if (document.Value is not JsonObject root)
        {
            diagnostics.Error(DiagnosticCodes.WrongType, "the manifest must be an object", new SourceLocation(file, RootPath, document.Value.Line, document.Value.Column));
            return null;
        }

        var reader = new ObjectReader(root, file, RootPath, diagnostics);
        var format = reader.RequiredInt("format", 1, int.MaxValue);
        if (format is not null && format.Value > PackRules.CurrentFormat)
        {
            reader.ReportInvalid("format", $"format {format.Value} needs a newer Caramel Content Framework (this one reads up to {PackRules.CurrentFormat})", DiagnosticCodes.UnsupportedFormat);
        }

        var id = reader.RequiredString("id", PackRules.PackIdPattern, PackRules.PackIdHint);
        var name = reader.RequiredString("name");
        var version = ReadVersion(reader, "version");
        var author = reader.RequiredString("author");
        var description = reader.OptionalString("description", string.Empty) ?? string.Empty;
        var framework = ReadRange(reader, reader.OptionalString("framework", null), "framework");
        var dependencies = ReadDependencies(reader);
        var contentFiles = reader.OptionalStringArray("content");
        var languages = ReadLanguages(reader);
        reader.ReportUnknownFields();

        if (reader.Failed || format is null || id is null || name is null || version is null || author is null || framework is null)
        {
            return null;
        }

        return new PackManifest(format.Value, id, name, version, author, description, framework, dependencies, contentFiles, languages);
    }

    private static SemanticVersion? ReadVersion(ObjectReader reader, string field)
    {
        var text = reader.RequiredString(field);
        if (text is null)
        {
            return null;
        }

        var version = SemanticVersion.Parse(text);
        if (version.IsFailure)
        {
            reader.ReportInvalid(field, version.Error!);
            return null;
        }

        return version.Value;
    }

    private static VersionRange? ReadRange(ObjectReader reader, string? text, string field)
    {
        if (text is null)
        {
            return VersionRange.Any;
        }

        var range = VersionRange.Parse(text);
        if (range.IsFailure)
        {
            reader.ReportInvalid(field, range.Error!);
            return null;
        }

        return range.Value;
    }

    private static IReadOnlyList<PackDependency> ReadDependencies(ObjectReader reader)
    {
        var dependencies = new List<PackDependency>();
        foreach (var entry in reader.OptionalObjectArray("dependencies"))
        {
            var id = entry.RequiredString("id", PackRules.PackIdPattern, PackRules.PackIdHint);
            var range = ReadRange(entry, entry.OptionalString("version", null), "version");
            var optional = entry.OptionalBool("optional", false);
            entry.ReportUnknownFields();
            if (id is not null && range is not null)
            {
                dependencies.Add(new PackDependency(id, range, optional));
            }
        }

        return dependencies;
    }

    private static IReadOnlyList<LanguageDefinition> ReadLanguages(ObjectReader reader)
    {
        var languages = new List<LanguageDefinition>();
        foreach (var entry in reader.OptionalObjectArray("languages"))
        {
            var code = entry.RequiredString("code", PackRules.LanguageCodePattern, PackRules.LanguageCodeHint);
            var nativeName = entry.RequiredString("name");
            entry.ReportUnknownFields();
            if (code is not null && nativeName is not null)
            {
                languages.Add(new LanguageDefinition(code, nativeName));
            }
        }

        return languages;
    }
}
