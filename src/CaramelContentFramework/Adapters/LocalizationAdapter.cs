using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using CaramelContentFramework.Core.Localization;
using CaramelContentFramework.Core.Results;
using CaramelContentFramework.Infrastructure;
using HarmonyLib;

namespace CaramelContentFramework.Adapters;

public sealed class LocalizationAdapter : IGameAdapter
{
    private const string TableField = "table";
    private const string ActivateMethod = "Activate";
    private const string TranslateOnlyMethod = "TranslateOnly";

    private static readonly Type[] LanguageListReaders = { typeof(Loc), typeof(SettingsPageUI) };

    private static LocalizationCatalog? catalog;
    private static Dictionary<string, string>? gameTable;
    private static Loc.LanguageInfo[] allLanguages = Array.Empty<Loc.LanguageInfo>();

    private readonly IFrameworkLog log;

    public LocalizationAdapter(LocalizationCatalog localization, IFrameworkLog log)
    {
        catalog = localization;
        this.log = log;
    }

    public string Name => "Localization";

    public static Loc.LanguageInfo[] AllLanguages() => allLanguages;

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

        var languages = AddLanguages(patcher);
        if (languages.IsFailure)
        {
            log.Warning($"New languages are not available, translations still work: {languages.Error}");
        }

        return Result.Ok();
    }

    public static void Refresh()
    {
        if (gameTable is not null && Loc.Version > 0)
        {
            Loc.Reload();
        }
    }

    private Result AddLanguages(HarmonyPatcher patcher)
    {
        var existing = Loc.Languages;
        allLanguages = existing;
        var missing = catalog!.AddedLanguages
            .Where(language => existing.All(known => known.code != language.Code))
            .Select(language => new Loc.LanguageInfo(language.Code, language.NativeName))
            .ToArray();
        if (missing.Length == 0)
        {
            return Result.Ok();
        }

        var field = AccessTools.Field(typeof(Loc), nameof(Loc.Languages));
        if (field is null)
        {
            return Result.Fail("Loc.Languages was not found; the game may have been updated");
        }

        allLanguages = existing.Concat(missing).ToArray();
        var readers = LanguageListReaders
            .SelectMany(MethodsOf)
            .Where(method => ReadsField(method, field))
            .ToArray();
        if (readers.Length == 0)
        {
            allLanguages = existing;
            return Result.Fail("no game code reads Loc.Languages any more");
        }

        var done = new List<MethodBase>();
        foreach (var reader in readers)
        {
            var rewritten = patcher.Transpiler(reader, typeof(LocalizationAdapter), nameof(LanguageListTranspiler));
            if (rewritten.IsFailure)
            {
                done.ForEach(patcher.RemoveTranspilers);
                allLanguages = existing;
                return rewritten;
            }

            done.Add(reader);
        }

        log.Info($"Languages added: {string.Join(", ", missing.Select(language => $"{language.nativeName} ({language.code})"))} in {readers.Length} game method(s)");
        return Result.Ok();
    }

    private static IEnumerable<MethodBase> MethodsOf(Type type)
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        foreach (var method in type.GetMethods(all).Where(method => !method.IsAbstract && !method.ContainsGenericParameters))
        {
            yield return method;
        }

        foreach (var nested in type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic).Where(nested => !nested.ContainsGenericParameters))
        {
            foreach (var method in MethodsOf(nested))
            {
                yield return method;
            }
        }
    }

    private static bool ReadsField(MethodBase method, FieldInfo field) =>
        method.GetMethodBody() is not null &&
        PatchProcessor.ReadMethodBody(method).Any(pair => pair.Key == OpCodes.Ldsfld && Equals(pair.Value, field));

    private static IEnumerable<CodeInstruction> LanguageListTranspiler(IEnumerable<CodeInstruction> instructions)
    {
        var field = AccessTools.Field(typeof(Loc), nameof(Loc.Languages));
        var replacement = AccessTools.Method(typeof(LocalizationAdapter), nameof(AllLanguages));
        foreach (var instruction in instructions)
        {
            if (instruction.opcode == OpCodes.Ldsfld && Equals(instruction.operand, field))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = replacement;
            }

            yield return instruction;
        }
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
}
