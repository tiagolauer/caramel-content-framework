using System.Collections.Generic;
using CaramelContentFramework.Core.Diagnostics;
using CaramelContentFramework.Core.Json;
using CaramelContentFramework.Core.Packs;

namespace CaramelContentFramework.Core.Content;

public sealed class ItemsSection : IContentSection
{
    public const string SectionName = "items";

    public string Name => SectionName;

    public void Read(IReadOnlyList<ObjectReader> entries, SectionContext context)
    {
        foreach (var entry in entries)
        {
            var item = ReadItem(entry, context);
            if (item is not null)
            {
                context.Content.AddItem(item);
            }
        }
    }

    private static ItemDefinition? ReadItem(ObjectReader entry, SectionContext context)
    {
        var localId = entry.RequiredString("id", PackRules.LocalIdPattern, PackRules.LocalIdHint);
        var name = entry.RequiredString("name");
        var description = entry.OptionalString("description", string.Empty) ?? string.Empty;
        var iconPath = entry.RequiredString("icon");
        var maxStack = entry.OptionalInt("maxStack", ItemLimits.DefaultStack, ItemLimits.MinStack, ItemLimits.MaxStack);
        var category = entry.OptionalEnum("category", ItemCategoryKind.Resources);
        var food = ReadFood(entry.OptionalObject("food"), context);
        var shop = ReadShop(entry.OptionalObject("shop"));
        entry.ReportUnknownFields();

        ValidateLength(entry, "name", name, ItemLimits.MaxNameLength);
        ValidateLength(entry, "description", description, ItemLimits.MaxDescriptionLength);
        var icon = iconPath is null ? null : context.ResolveAsset(entry, "icon", iconPath);

        if (entry.Failed || localId is null || name is null || icon is null || food.Failed || shop.Failed)
        {
            return null;
        }

        var id = new ContentId(context.Manifest.Id, localId);
        if (!context.TryClaim(id))
        {
            context.Diagnostics.Error(
                DiagnosticCodes.DuplicateContentId,
                $"the id \"{localId}\" is used more than once in this pack",
                entry.Location);
            return null;
        }

        return new ItemDefinition(id, name, description, icon, maxStack, category, food.Value, shop.Value);
    }

    private static (FoodComponent? Value, bool Failed) ReadFood(ObjectReader? reader, SectionContext context)
    {
        if (reader is null)
        {
            return (null, false);
        }

        var energy = reader.RequiredInt("energy", ItemLimits.MinEnergy, ItemLimits.MaxEnergy);
        var heldPath = reader.OptionalString("heldIcon", null);
        reader.ReportUnknownFields();
        var held = heldPath is null ? null : context.ResolveAsset(reader, "heldIcon", heldPath);
        var failed = reader.Failed || energy is null || (heldPath is not null && held is null);
        return failed ? (null, true) : (new FoodComponent(energy!.Value, held), false);
    }

    private static (ShopComponent? Value, bool Failed) ReadShop(ObjectReader? reader)
    {
        if (reader is null)
        {
            return (null, false);
        }

        var price = reader.RequiredInt("price", ItemLimits.MinPrice, ItemLimits.MaxPrice);
        var dailyStock = reader.OptionalInt("dailyStock", ItemLimits.DefaultDailyStock, ItemLimits.MinDailyStock, ItemLimits.MaxDailyStock);
        var lotSize = reader.OptionalInt("lotSize", ItemLimits.DefaultLotSize, ItemLimits.MinLotSize, ItemLimits.MaxLotSize);
        var category = reader.OptionalEnum("category", ShopCategoryKind.Other);
        reader.ReportUnknownFields();
        return reader.Failed || price is null
            ? (null, true)
            : (new ShopComponent(price.Value, dailyStock, lotSize, category), false);
    }

    private static void ValidateLength(ObjectReader entry, string field, string? value, int max)
    {
        if (value is not null && value.Length > max)
        {
            entry.ReportInvalid(field, $"'{field}' is longer than {max} characters");
        }
    }
}
