using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CaramelContentFramework.Core.Localization;
using CaramelContentFramework.Core.Results;
using CaramelContentFramework.Infrastructure;
using HarmonyLib;

namespace CaramelContentFramework.Adapters;

public sealed class LocalizationAdapter : IGameAdapter
{
    private const string TableField = "table";
    private const string LanguagesField = nameof(Loc.Languages);
    private const string ActivateMethod = "Activate";
    private const string TranslateOnlyMethod = "TranslateOnly";

    private static LocalizationCatalog? catalog;
    private static Dictionary<string, string>? gameTable;
    private static HashSet<string> addedCodes = new(StringComparer.Ordinal);

    private readonly IFrameworkLog log;

    public LocalizationAdapter(LocalizationCatalog localization, IFrameworkLog log)
    {
        catalog = localization;
        this.log = log;
    }

    public string Name => "Localization";

    public Result Install(HarmonyPatcher patcher)
    {
        var tableField = AccessTools.Field(typeof(Loc), TableField);
        if (tableField?.GetValue(null) is not Dictionary<string, string> table)
        {
            return Result.Fail("Loc.table was not found; the game may have been updated");
        }

        gameTable = table;
        var activate = patcher.Postfix(typeof(Loc), ActivateMethod, new[] { typeof(string), typeof(bool) }, typeof(LocalizationAdapter), nameof(ActivatePostfix));
        if (activate.IsFailure)
        {
            return activate;
        }

        var english = patcher.Prefix(typeof(Loc), TranslateOnlyMethod, new[] { typeof(string) }, typeof(LocalizationAdapter), nameof(TranslateOnlyPrefix));
        if (english.IsFailure)
        {
            return english;
        }

        var normalize = patcher.Prefix(typeof(Loc), nameof(Loc.Normalize), new[] { typeof(string) }, typeof(LocalizationAdapter), nameof(NormalizePrefix));
        if (normalize.IsFailure)
        {
            return normalize;
        }

        return AddLanguages();
    }

    public static void Refresh()
    {
        if (gameTable is not null && Loc.Version > 0)
        {
            Loc.Reload();
        }
    }

    private Result AddLanguages()
    {
        var added = catalog!.AddedLanguages;
        if (added.Count == 0)
        {
            return Result.Ok();
        }

        var existing = Loc.Languages;
        var missing = added
            .Where(language => existing.All(known => known.code != language.Code))
            .Select(language => new Loc.LanguageInfo(language.Code, language.NativeName))
            .ToArray();
        if (missing.Length == 0)
        {
            return Result.Ok();
        }

        var field = typeof(Loc).GetField(LanguagesField, BindingFlags.Public | BindingFlags.Static);
        if (field is null)
        {
            return Result.Fail("Loc.Languages was not found; the game may have been updated");
        }

        var extended = existing.Concat(missing).ToArray();
        field.SetValue(null, extended);
        if (Loc.Languages.Length != extended.Length)
        {
            return Result.Fail("the game's language list could not be extended");
        }

        addedCodes = new HashSet<string>(missing.Select(language => language.code), StringComparer.Ordinal);
        log.Info($"Languages added: {string.Join(", ", missing.Select(language => $"{language.nativeName} ({language.code})"))}");
        return Result.Ok();
    }

    private static void ActivatePostfix(string code)
    {
        if (catalog is null || gameTable is null || code == LocalizationCatalog.EnglishCode)
        {
            return;
        }

        foreach (var pair in catalog.TableFor(code))
        {
            gameTable[pair.Key] = pair.Value;
        }
    }

    private static bool TranslateOnlyPrefix(string english, ref string __result)
    {
        if (catalog is null || string.IsNullOrEmpty(english) || !Loc.IsEnglish)
        {
            return true;
        }

        if (!catalog.TryTranslate(LocalizationCatalog.EnglishCode, english, out var replaced))
        {
            return true;
        }

        __result = replaced;
        return false;
    }

    private static bool NormalizePrefix(string code, ref string __result)
    {
        if (addedCodes.Count == 0 || string.IsNullOrEmpty(code))
        {
            return true;
        }

        var normalized = code.Trim().ToLowerInvariant();
        if (!addedCodes.Contains(normalized))
        {
            return true;
        }

        __result = normalized;
        return false;
    }
}
