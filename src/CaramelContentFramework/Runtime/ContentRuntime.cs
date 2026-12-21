using System;
using System.Collections.Generic;
using System.Linq;
using CaramelContentFramework.Core.Localization;
using CaramelContentFramework.Core.Registry;
using UnityEngine;

namespace CaramelContentFramework.Runtime;

public sealed class ContentRuntime
{
    private readonly SpriteLibrary sprites;
    private readonly Dictionary<string, InventoryItemData> itemData = new(StringComparer.Ordinal);
    private readonly Dictionary<string, MarketPool.FoodSpec> foods = new(StringComparer.Ordinal);

    public ContentRuntime(ContentRegistry registry, LocalizationCatalog localization, SpriteLibrary sprites)
    {
        Registry = registry;
        Localization = localization;
        this.sprites = sprites;
    }

    public ContentRegistry Registry { get; }

    public LocalizationCatalog Localization { get; }

    public static InventoryItemType ToGameType(RegisteredItem item) => (InventoryItemType)item.TypeValue;

    public bool TryGetItemData(InventoryItemType type, out InventoryItemData data)
    {
        data = null!;
        if (!Registry.IsSyntheticType((int)type) || !Registry.TryGet((int)type, out var item))
        {
            return false;
        }

        data = ItemDataFor(item);
        return true;
    }

    public InventoryItemData? ItemDataById(string globalId) =>
        Registry.TryGet(globalId, out var item) ? ItemDataFor(item) : null;

    public MarketPool.FoodSpec? FoodFor(InventoryItemType type) =>
        Registry.IsSyntheticType((int)type) && Registry.TryGet((int)type, out var item) ? FoodFor(item) : null;

    public MarketPool.FoodSpec? FoodFor(string globalId) =>
        Registry.TryGet(globalId, out var item) ? FoodFor(item) : null;

    public Sprite? HeldSpriteFor(string globalId)
    {
        if (!Registry.TryGet(globalId, out var item) || item.Definition.Food is null)
        {
            return null;
        }

        var heldPath = item.Definition.Food.HeldIconPath ?? item.Definition.IconPath;
        return sprites.Get(heldPath);
    }

    public IReadOnlyList<ShopGood> KateShopGoods(bool stockedOnly)
    {
        var goods = new List<ShopGood>();
        foreach (var item in Registry.Items.Where(item => item.Definition.Shop is not null))
        {
            var shop = item.Definition.Shop!;
            var category = GameMappings.ToKateCategory(shop.Category);
            if (stockedOnly && GameMappings.HiddenWhenStockedOnly(category))
            {
                continue;
            }

            var data = ItemDataFor(item);
            goods.Add(new ShopGood
            {
                id = item.GlobalId,
                name = item.Definition.Name,
                description = item.Definition.Description,
                unitPrice = shop.Price,
                kind = ShopGoodKind.Stocked,
                dailyStock = shop.DailyStock,
                lotSize = shop.LotSize,
                itemType = ToGameType(item),
                icon = data.icon,
                category = category,
                owner = NewYearPerson.Kate
            });
        }

        return goods;
    }

    private InventoryItemData ItemDataFor(RegisteredItem item)
    {
        if (itemData.TryGetValue(item.GlobalId, out var cached) && cached != null)
        {
            return cached;
        }

        var definition = item.Definition;
        var data = ScriptableObject.CreateInstance<InventoryItemData>();
        data.hideFlags = HideFlags.HideAndDontSave;
        data.name = item.GlobalId;
        data.id = item.GlobalId;
        data.itemType = ToGameType(item);
        data.itemName = definition.Name;
        data.description = definition.Description;
        data.maxStack = definition.MaxStack;
        data.category = GameMappings.ToGame(definition.Category);
        data.icon = sprites.Get(definition.IconPath);
        itemData[item.GlobalId] = data;
        return data;
    }

    private MarketPool.FoodSpec? FoodFor(RegisteredItem item)
    {
        var food = item.Definition.Food;
        if (food is null)
        {
            return null;
        }

        if (foods.TryGetValue(item.GlobalId, out var cached))
        {
            return cached;
        }

        var spec = new MarketPool.FoodSpec
        {
            type = ToGameType(item),
            id = item.GlobalId,
            name = item.Definition.Name,
            text = item.Definition.Description,
            held = item.GlobalId,
            icon = string.Empty,
            energy = food.Energy
        };
        foods[item.GlobalId] = spec;
        return spec;
    }
}
