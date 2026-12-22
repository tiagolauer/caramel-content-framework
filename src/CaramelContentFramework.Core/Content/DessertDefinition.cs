namespace CaramelContentFramework.Core.Content;

public enum DessertPerkKind
{
    Speed,
    LowerDrain,
    GatherLuck,
    Tips,
    Reputation
}

public enum DessertEatStyle
{
    Hands,
    Fork
}

public static class DessertLimits
{
    public const int MinLevel = 1;
    public const int MaxLevel = 8;
    public const int DefaultLevel = 1;
    public const int MinPrice = 1;
    public const int MaxPrice = 1000;
    public const int MinEnergy = 1;
    public const int MaxEnergy = 500;
    public const int MinPerkPercent = 1;
    public const int MaxPerkPercent = 50;
    public const int MaxNameLength = 64;
}

public sealed record DessertPerkComponent(DessertPerkKind Kind, int Percent);

public sealed record DessertDefinition(
    ContentId Id,
    string Name,
    string FormId,
    string IconPath,
    int Level,
    int Price,
    int Energy,
    DessertPerkComponent? Perk)
{
    public string KindId => DessertKindId.For(Id);
}
