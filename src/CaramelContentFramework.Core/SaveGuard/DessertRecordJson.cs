using System;
using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Json;
using CaramelContentFramework.Core.Packs;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Core.SaveGuard;

public static class DessertRecordJson
{
    private const string KindField = "kind";
    private const string PackField = "pack";
    private const string NameField = "name";
    private const string FormField = "form";
    private const string LevelField = "level";
    private const string PriceField = "price";
    private const string EnergyField = "energy";
    private const string PerkField = "perk";
    private const string PercentField = "percent";
    private const int SmallestAmount = 1;

    public static JsonObject Write(DessertRecord record)
    {
        var node = new JsonObject()
            .With(KindField, new JsonString(record.KindId))
            .With(PackField, new JsonString(record.PackId))
            .With(NameField, new JsonString(record.Name))
            .With(FormField, new JsonString(record.FormId))
            .With(LevelField, new JsonNumber(record.Level, true))
            .With(PriceField, new JsonNumber(record.Price, true))
            .With(EnergyField, new JsonNumber(record.Energy, true));
        if (record.Perk is null)
        {
            return node;
        }

        return node.With(PerkField, new JsonObject()
            .With(KindField, new JsonString(PerkName(record.Perk.Kind)))
            .With(PercentField, new JsonNumber(record.Perk.Percent, true)));
    }

    public static Result<DessertRecord> Read(JsonNode node)
    {
        if (node is not JsonObject entry)
        {
            return Result<DessertRecord>.Fail("a dessert entry is not an object");
        }

        var kindId = ReadText(entry, KindField);
        var packId = ReadText(entry, PackField);
        var name = ReadText(entry, NameField);
        var formId = ReadText(entry, FormField);
        var level = ReadAmount(entry, LevelField);
        var price = ReadAmount(entry, PriceField);
        var energy = ReadAmount(entry, EnergyField);
        if (kindId is null || packId is null || name is null || formId is null || level is null || price is null || energy is null)
        {
            return Result<DessertRecord>.Fail("a dessert entry lacks one of kind, pack, name, form, level, price or energy");
        }

        if (!DessertKindId.IsValid(kindId) || !PackRules.PackIdPattern.IsMatch(packId) || !PackRules.LocalIdPattern.IsMatch(formId))
        {
            return Result<DessertRecord>.Fail($"the dessert entry \"{kindId}\" has an id that is not in the expected form");
        }

        var perk = ReadPerk(entry);
        if (perk.IsFailure)
        {
            return Result<DessertRecord>.Fail($"the dessert entry \"{kindId}\" has a perk that cannot be read: {perk.Error}");
        }

        return Result<DessertRecord>.Ok(new DessertRecord(kindId, packId, name, formId, level.Value, price.Value, energy.Value, perk.Value));
    }

    private static Result<DessertPerkComponent?> ReadPerk(JsonObject entry)
    {
        if (!entry.TryGet(PerkField, out var node) || node is JsonNull)
        {
            return Result<DessertPerkComponent?>.Ok(null);
        }

        if (node is not JsonObject perk)
        {
            return Result<DessertPerkComponent?>.Fail("it is not an object");
        }

        var kindName = ReadText(perk, KindField);
        var percent = ReadAmount(perk, PercentField);
        if (kindName is null || percent is null)
        {
            return Result<DessertPerkComponent?>.Fail("it lacks kind or percent");
        }

        if (int.TryParse(kindName, out _) || !Enum.TryParse<DessertPerkKind>(kindName, true, out var kind))
        {
            return Result<DessertPerkComponent?>.Fail($"\"{kindName}\" is not a perk this framework knows");
        }

        return Result<DessertPerkComponent?>.Ok(new DessertPerkComponent(kind, percent.Value));
    }

    private static string? ReadText(JsonObject entry, string field) =>
        entry.TryGet(field, out var node) && node is JsonString text && text.Value.Trim().Length > 0
            ? text.Value
            : null;

    private static int? ReadAmount(JsonObject entry, string field) =>
        entry.TryGet(field, out var node) && node is JsonNumber number && number.IsInteger && number.Value >= SmallestAmount && number.Value <= int.MaxValue
            ? (int)number.Value
            : null;

    private static string PerkName(DessertPerkKind kind)
    {
        var name = kind.ToString();
        return char.ToLowerInvariant(name[0]) + name.Substring(1);
    }
}
