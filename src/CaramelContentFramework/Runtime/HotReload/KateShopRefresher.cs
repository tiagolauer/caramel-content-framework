using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CaramelContentFramework.Infrastructure;
using HarmonyLib;

namespace CaramelContentFramework.Runtime.HotReload;

public sealed class KateShopRefresher
{
    private const string GoodsField = "goods";
    private const string CardsField = "productCards";
    private const string DirtyField = "dirty";
    private const string ClickMethod = "OnGoodClicked";
    private const string CardNamePrefix = "Card_";

    private readonly FieldInfo? goodsField;
    private readonly FieldInfo? cardsField;
    private readonly FieldInfo? dirtyField;
    private readonly MethodInfo? clickMethod;

    public KateShopRefresher(IFrameworkLog log)
    {
        var goods = AccessTools.Field(typeof(ShopWindow), GoodsField);
        var cards = AccessTools.Field(typeof(ShopWindow), CardsField);
        var dirty = AccessTools.Field(typeof(ShopWindow), DirtyField);
        var click = AccessTools.Method(typeof(ShopWindow), ClickMethod, new[] { typeof(ShopGood) });
        if (goods?.FieldType != typeof(List<ShopGood>) || cards?.FieldType != typeof(List<ShopProductCardUI>) || dirty?.FieldType != typeof(bool) || click is null)
        {
            log.Warning("Hot reload cannot update a shop window that was already opened: the game's shop window changed. Load the save again to see shop changes.");
            return;
        }

        goodsField = goods;
        cardsField = cards;
        dirtyField = dirty;
        clickMethod = click;
    }

    public void Apply(IReadOnlyList<ShopGood> current)
    {
        var shop = KateShopUI.Instance;
        if (goodsField is null || cardsField is null || dirtyField is null || clickMethod is null || shop == null || !shop.IsBuilt)
        {
            return;
        }

        if (shop.productCardPrefab == null || shop.shelfScroll == null || shop.shelfScroll.Content == null)
        {
            return;
        }

        var goods = (List<ShopGood>)goodsField.GetValue(shop);
        var cards = (List<ShopProductCardUI>)cardsField.GetValue(shop);
        var click = (Action<ShopGood>)Delegate.CreateDelegate(typeof(Action<ShopGood>), shop, clickMethod);
        foreach (var good in current)
        {
            var card = cards.FirstOrDefault(candidate => candidate != null && ReferenceEquals(candidate.Good, good));
            if (card == null)
            {
                card = UnityEngine.Object.Instantiate(shop.productCardPrefab, shop.shelfScroll.Content);
                card.name = CardNamePrefix + good.id;
                goods.Add(good);
                cards.Add(card);
            }

            card.Setup(good, click);
        }

        dirtyField.SetValue(shop, true);
    }
}
