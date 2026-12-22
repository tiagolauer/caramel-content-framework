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
}
