using System;
using System.Collections.Generic;
using CaramelContentFramework.Core.Packs;
using CaramelContentFramework.Core.Results;

namespace CaramelContentFramework.Core.Content;

public static class ItemDefinitionValidator
{
    public static Result Validate(ItemDefinition definition, Func<string, bool> fileExists)
    {
        if (definition is null)
        {
            return Result.Fail("the item definition is missing");
        }

        var problems = new List<string>();
        if (!PackRules.PackIdPattern.IsMatch(definition.Id.PackId ?? string.Empty))
        {
            problems.Add($"pack id \"{definition.Id.PackId}\" is invalid ({PackRules.PackIdHint})");
        }

        if (!PackRules.LocalIdPattern.IsMatch(definition.Id.LocalId ?? string.Empty))
        {
            problems.Add($"item id \"{definition.Id.LocalId}\" is invalid ({PackRules.LocalIdHint})");
        }

        if (string.IsNullOrWhiteSpace(definition.Name) || definition.Name.Length > ItemLimits.MaxNameLength)
        {
            problems.Add($"the name must have 1 to {ItemLimits.MaxNameLength} characters");
        }

        if ((definition.Description ?? string.Empty).Length > ItemLimits.MaxDescriptionLength)
        {
            problems.Add($"the description is longer than {ItemLimits.MaxDescriptionLength} characters");
        }

        if (string.IsNullOrWhiteSpace(definition.IconPath) || !fileExists(definition.IconPath))
        {
            problems.Add($"the icon \"{definition.IconPath}\" does not exist");
        }

        if (definition.MaxStack < ItemLimits.MinStack || definition.MaxStack > ItemLimits.MaxStack)
        {
            problems.Add($"maxStack must be between {ItemLimits.MinStack} and {ItemLimits.MaxStack}");
        }

        ValidateFood(definition.Food, fileExists, problems);
        ValidateShop(definition.Shop, problems);
        return problems.Count == 0
            ? Result.Ok()
            : Result.Fail($"{definition.Id}: {string.Join("; ", problems)}");
    }

    private static void ValidateFood(FoodComponent? food, Func<string, bool> fileExists, List<string> problems)
    {
        if (food is null)
        {
            return;
        }

        if (food.Energy < ItemLimits.MinEnergy || food.Energy > ItemLimits.MaxEnergy)
        {
            problems.Add($"food energy must be between {ItemLimits.MinEnergy} and {ItemLimits.MaxEnergy}");
        }

        if (food.HeldIconPath is not null && !fileExists(food.HeldIconPath))
        {
            problems.Add($"the held icon \"{food.HeldIconPath}\" does not exist");
        }
    }

    private static void ValidateShop(ShopComponent? shop, List<string> problems)
    {
        if (shop is null)
        {
            return;
        }

        if (shop.Price < ItemLimits.MinPrice || shop.Price > ItemLimits.MaxPrice)
        {
            problems.Add($"shop price must be between {ItemLimits.MinPrice} and {ItemLimits.MaxPrice}");
        }

        if (shop.DailyStock < ItemLimits.MinDailyStock || shop.DailyStock > ItemLimits.MaxDailyStock)
        {
            problems.Add($"dailyStock must be between {ItemLimits.MinDailyStock} and {ItemLimits.MaxDailyStock}");
        }

        if (shop.LotSize < ItemLimits.MinLotSize || shop.LotSize > ItemLimits.MaxLotSize)
        {
            problems.Add($"lotSize must be between {ItemLimits.MinLotSize} and {ItemLimits.MaxLotSize}");
        }
    }
}
