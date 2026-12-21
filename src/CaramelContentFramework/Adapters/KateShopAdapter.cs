using System.Collections.Generic;
using CaramelContentFramework.Core.Results;
using CaramelContentFramework.Infrastructure;
using CaramelContentFramework.Runtime;
using UnityEngine;

namespace CaramelContentFramework.Adapters;

public sealed class KateShopAdapter : IGameAdapter
{
    private static ContentRuntime? runtime;

    public KateShopAdapter(ContentRuntime contentRuntime)
    {
        runtime = contentRuntime;
    }

    public string Name => "Kate's shop";

    public Result Install(HarmonyPatcher patcher) =>
        patcher.Postfix(
            typeof(KateShopUI),
            nameof(KateShopUI.BuildGoods),
            new[] { typeof(Sprite), typeof(Sprite), typeof(bool) },
            typeof(KateShopAdapter),
            nameof(BuildGoodsPostfix));

    private static void BuildGoodsPostfix(bool stockedOnly, List<ShopGood>? __result)
    {
        if (runtime is null || __result is null)
        {
            return;
        }

        __result.AddRange(runtime.KateShopGoods(stockedOnly));
    }
}
