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

    public void ReplaceEntriesOf(IReadOnlyCollection<string> owners, LocalizationCatalog fresh)
    {
        var owned = new HashSet<string>(owners, StringComparer.Ordinal);
        foreach (var code in tables.Keys.ToArray())
        {
            var table = tables[code];
            foreach (var key in table.Where(pair => owned.Contains(pair.Value.PackId)).Select(pair => pair.Key).ToArray())
            {
                table.Remove(key);
            }

            if (table.Count == 0)
            {
                tables.Remove(code);
            }
        }

        foreach (var freshTable in fresh.tables)
        {
            if (!tables.TryGetValue(freshTable.Key, out var table))
            {
                table = new Dictionary<string, Entry>(StringComparer.Ordinal);
                tables[freshTable.Key] = table;
            }

            foreach (var pair in freshTable.Value.Where(pair => owned.Contains(pair.Value.PackId)))
            {
                table[pair.Key] = pair.Value;
            }
        }

        foreach (var code in tables.Where(pair => pair.Value.Count == 0).Select(pair => pair.Key).ToArray())
        {
            tables.Remove(code);
        }

        foreach (var language in fresh.languages.Where(language => !languages.ContainsKey(language.Key)))
        {
            languages[language.Key] = language.Value;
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
