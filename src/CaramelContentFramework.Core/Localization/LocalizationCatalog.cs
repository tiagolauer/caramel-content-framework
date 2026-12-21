using System;
using System.Collections.Generic;
using System.Linq;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.Packs;

namespace CaramelContentFramework.Core.Localization;

public sealed class LocalizationCatalog
{
    public const string EnglishCode = "en";

    private readonly Dictionary<string, Dictionary<string, Entry>> tables = new(StringComparer.Ordinal);
    private readonly Dictionary<string, (LanguageDefinition Language, string PackId)> languages = new(StringComparer.Ordinal);

    public IReadOnlyCollection<string> LanguageCodes => tables.Keys.ToArray();

    public IReadOnlyList<LanguageDefinition> AddedLanguages =>
        languages.Values.Select(value => value.Language).OrderBy(language => language.Code, StringComparer.Ordinal).ToArray();

    public int EntryCount => tables.Values.Sum(table => table.Count);

    public void AddLanguage(string packId, LanguageDefinition language, DiagnosticBag diagnostics, SourceLocation location)
    {
        if (languages.TryGetValue(language.Code, out var existing))
        {
            if (!string.Equals(existing.Language.NativeName, language.NativeName, StringComparison.Ordinal))
            {
                diagnostics.Warning(
                    DiagnosticCodes.LanguageConflict,
                    $"the language '{language.Code}' is already added by {existing.PackId} as \"{existing.Language.NativeName}\"; keeping that name",
                    location);
            }

            return;
        }

        languages[language.Code] = (language, packId);
    }

    public void AddEntries(
        string packId,
        string languageCode,
        IReadOnlyDictionary<string, string> entries,
        DiagnosticBag diagnostics,
        SourceLocation location)
    {
        if (!tables.TryGetValue(languageCode, out var table))
        {
            table = new Dictionary<string, Entry>(StringComparer.Ordinal);
            tables[languageCode] = table;
        }

        foreach (var pair in entries)
        {
            if (table.TryGetValue(pair.Key, out var existing) &&
                existing.PackId != packId &&
                !string.Equals(existing.Text, pair.Value, StringComparison.Ordinal))
            {
                diagnostics.Warning(
                    DiagnosticCodes.TranslationConflict,
                    $"\"{pair.Key}\" in '{languageCode}' was already translated by {existing.PackId}; {packId} loads later and wins",
                    location);
            }

            table[pair.Key] = new Entry(pair.Value, packId);
        }
    }

    public IReadOnlyDictionary<string, string> TableFor(string languageCode)
    {
        if (!tables.TryGetValue(languageCode, out var table))
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        return table.ToDictionary(pair => pair.Key, pair => pair.Value.Text, StringComparer.Ordinal);
    }

    public bool TryTranslate(string languageCode, string english, out string translated)
    {
        translated = english;
        if (!tables.TryGetValue(languageCode, out var table) || !table.TryGetValue(english, out var entry))
        {
            return false;
        }

        translated = entry.Text;
        return true;
    }

    private readonly struct Entry
    {
        public Entry(string text, string packId)
        {
            Text = text;
            PackId = packId;
        }

        public string Text { get; }

        public string PackId { get; }
    }
}
