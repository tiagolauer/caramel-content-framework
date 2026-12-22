using CaramelContentFramework.Core.Content;

namespace CaramelContentFramework.Runtime;

public static class GameMappings
{
    public const int KateCoffee = 0;
    public const int KateTea = 1;
    public const int KatePets = 2;
    public const int KateSeeds = 3;
    public const int KateEquipment = 4;
    public const int KateOther = 5;
    public const int KateNewYear = 6;
    public const int KateHalloween = 7;
    public const int KateBaking = 8;

    public static ItemCategory ToGame(ItemCategoryKind category) => category switch
    {
        ItemCategoryKind.Seeds => ItemCategory.Seeds,
        ItemCategoryKind.CoffeeProducts => ItemCategory.CoffeeProducts,
        ItemCategoryKind.Decor => ItemCategory.Decor,
        _ => ItemCategory.Resources
    };

    public static int ToKateCategory(ShopCategoryKind category) => category switch
    {
        ShopCategoryKind.Coffee => KateCoffee,
        ShopCategoryKind.Tea => KateTea,
        ShopCategoryKind.Pets => KatePets,
        ShopCategoryKind.Seeds => KateSeeds,
        ShopCategoryKind.Baking => KateBaking,
        ShopCategoryKind.NewYear => KateNewYear,
        _ => KateOther
    };

    public static DessertPerk ToGame(DessertPerkComponent? perk) => perk?.Kind switch
    {
        DessertPerkKind.Speed => DessertPerk.Speed,
        DessertPerkKind.LowerDrain => DessertPerk.LowerDrain,
        DessertPerkKind.GatherLuck => DessertPerk.GatherLuck,
        DessertPerkKind.Tips => DessertPerk.Tips,
        DessertPerkKind.Reputation => DessertPerk.Reputation,
        _ => DessertPerk.None
    };

    public static bool HiddenWhenStockedOnly(int kateCategory) =>
        kateCategory is KateEquipment or KateOther or KateNewYear or KateHalloween or KateBaking;
}
