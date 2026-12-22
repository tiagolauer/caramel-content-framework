using System;
using System.Linq;
using CaramelContentFramework.Core.Content;

namespace CaramelContentFramework.Core.SaveGuard;

public sealed record DessertRecord(
    string KindId,
    string PackId,
    string Name,
    string FormId,
    int Level,
    int Price,
    int Energy,
    DessertPerkComponent? Perk)
{
    public const string UnknownPack = "unknown";

    private const char WordSeparator = '_';
    private const int RebuiltLevel = 1;
    private const int RebuiltPrice = 14;
    private const int RebuiltEnergy = 30;

    public static DessertRecord From(DessertDefinition definition) =>
        new(
            definition.KindId,
            definition.Id.PackId,
            definition.Name,
            definition.FormId,
            definition.Level,
            definition.Price,
            definition.Energy,
            definition.Perk);

    public static bool TryRebuild(string? kindId, out DessertRecord record)
    {
        record = null!;
        if (!DessertKindId.IsValid(kindId))
        {
            return false;
        }

        record = new DessertRecord(
            kindId!,
            UnknownPack,
            NameFrom(DessertKindId.LocalIdOf(kindId!)),
            DessertForms.All[0].Id,
            RebuiltLevel,
            RebuiltPrice,
            RebuiltEnergy,
            null);
        return true;
    }

    private static string NameFrom(string localId)
    {
        var words = localId
            .Split(new[] { WordSeparator }, StringSplitOptions.RemoveEmptyEntries)
            .Select(word => char.ToUpperInvariant(word[0]) + word.Substring(1));
        return string.Join(" ", words);
    }
}
