using System;
using System.Collections.Generic;
using System.Linq;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.Json;

namespace CaramelContentFramework.Core.Content;

public sealed class ContentFileReader
{
    private const string RootPath = "$";
    private const string FormatField = "format";

    private readonly IReadOnlyDictionary<string, IContentSection> sections;

    public ContentFileReader(IEnumerable<IContentSection> sections)
    {
        this.sections = sections.ToDictionary(section => section.Name, StringComparer.Ordinal);
    }

    public static ContentFileReader CreateDefault() => new(new IContentSection[] { new ItemsSection(), new DessertsSection() });

    public IReadOnlyCollection<string> SectionNames => sections.Keys.ToArray();

    public void Read(string text, string file, SectionContext context)
    {
        var document = JsonParser.Parse(text);
        if (document.IsFailure)
        {
            context.Diagnostics.Error(DiagnosticCodes.JsonSyntax, document.Error!, new SourceLocation(file));
            return;
        }

        if (document.Value is not JsonObject root)
        {
            context.Diagnostics.Error(
                DiagnosticCodes.WrongType,
                "a content file must be an object such as { \"items\": [ ... ] }",
                new SourceLocation(file, RootPath, document.Value.Line, document.Value.Column));
            return;
        }

        var reader = new ObjectReader(root, file, RootPath, context.Diagnostics);
        foreach (var member in root.Members)
        {
            if (member.Key == FormatField)
            {
                continue;
            }

            if (!sections.TryGetValue(member.Key, out var section))
            {
                var suggestion = TextDistance.ClosestMatch(member.Key, sections.Keys);
                var hint = suggestion is null ? string.Empty : $"; did you mean '{suggestion}'?";
                context.Diagnostics.Warning(
                    DiagnosticCodes.UnknownSection,
                    $"'{member.Key}' is not a content type this framework knows and is ignored{hint}",
                    new SourceLocation(file, $"{RootPath}.{member.Key}", member.Value.Line, member.Value.Column));
                continue;
            }

            section.Read(reader.OptionalObjectArray(member.Key), context);
        }
    }
}
