using CaramelContentFramework.Core.Content;
using CaramelContentFramework.Core.Results;
using CaramelContentFramework.Infrastructure;
using CaramelContentFramework.Runtime;
using UnityEngine;

namespace CaramelContentFramework.Adapters;

public sealed class FoodAdapter : IGameAdapter
{
    private static ContentRuntime? runtime;

    public FoodAdapter(ContentRuntime contentRuntime)
    {
        runtime = contentRuntime;
    }

    public string Name => "Food";

    public Result Install(HarmonyPatcher patcher)
    {
        var byType = patcher.Postfix(
            typeof(MarketItems),
            nameof(MarketItems.PoolFood),
            new[] { typeof(InventoryItemType) },
            typeof(FoodAdapter),
            nameof(PoolFoodByTypePostfix));
        if (byType.IsFailure)
        {
            return byType;
        }

        var byId = patcher.Postfix(
            typeof(MarketItems),
            nameof(MarketItems.PoolFood),
            new[] { typeof(string) },
            typeof(FoodAdapter),
            nameof(PoolFoodByIdPostfix));
        if (byId.IsFailure)
        {
            return byId;
        }

        return patcher.Prefix(
            typeof(MarketFood),
            nameof(MarketFood.Picture),
            new[] { typeof(string), typeof(int) },
            typeof(FoodAdapter),
            nameof(PicturePrefix));
    }

    private static void PoolFoodByTypePostfix(InventoryItemType type, ref MarketPool.FoodSpec? __result)
    {
        if (__result is null && runtime is not null)
        {
            __result = runtime.FoodFor(type);
        }
    }

    private static void PoolFoodByIdPostfix(string itemId, ref MarketPool.FoodSpec? __result)
    {
        if (__result is null && runtime is not null && ContentId.IsFrameworkId(itemId))
        {
            __result = runtime.FoodFor(itemId);
        }
    }

    private static bool PicturePrefix(string food, ref Sprite? __result)
    {
        if (runtime is null || !ContentId.IsFrameworkId(food))
        {
            return true;
        }

        __result = runtime.HeldSpriteFor(food);
        return false;
    }
}
