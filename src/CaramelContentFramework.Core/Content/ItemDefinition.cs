namespace CaramelContentFramework.Core.Content;

public enum ItemCategoryKind
{
    Resources,
    Seeds,
    CoffeeProducts,
    Decor
}

public enum ShopCategoryKind
{
    Coffee,
    Tea,
    Pets,
    Seeds,
    Other,
    Baking,
    NewYear
}

public static class ItemLimits
{
    public const int MinStack = 1;
    public const int MaxStack = 999;
    public const int DefaultStack = 99;
    public const int MinEnergy = 1;
    public const int MaxEnergy = 500;
    public const int MinPrice = 1;
    public const int MaxPrice = 100000;
    public const int MinDailyStock = 1;
    public const int MaxDailyStock = 999;
    public const int DefaultDailyStock = 10;
    public const int MinLotSize = 1;
    public const int MaxLotSize = 99;
    public const int DefaultLotSize = 1;
    public const int MaxNameLength = 64;
    public const int MaxDescriptionLength = 400;
}

public sealed record FoodComponent(int Energy, string? HeldIconPath);

public sealed record ShopComponent(int Price, int DailyStock, int LotSize, ShopCategoryKind Category);

public sealed record ItemDefinition(
    ContentId Id,
    string Name,
    string Description,
    string IconPath,
    int MaxStack,
    ItemCategoryKind Category,
    FoodComponent? Food,
    ShopComponent? Shop)
{
    public bool IsFood => Food is not null;

    public bool IsSoldInShop => Shop is not null;
}
