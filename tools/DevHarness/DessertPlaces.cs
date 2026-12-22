using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CaramelContentFramework.DevHarness;

internal static class DessertPlaces
{
    private const string GameDessert = "butter_cookie";
    private const string TestChest = "ccf-dev-desserts";
    private const string OwnName = "Harness Cake";
    private const string OvenKind = "baking_oven";
    private const string FridgeKind = "dessert_fridge";
    private const int NewRecipe = -1;
    private const int OwnForm = 4;
    private const int TopLevel = 8;
    private const int Pieces = 2;
    private const int ChestSlot = 3;
    private const int ShelfSlot = 5;
    private const int TestMoney = 5000;
    private const int IngredientAmount = 12;
    private const int MinutesToSpoil = 60000;

    public static void Fill(string kindId, Func<bool, string, bool> expect, Action<string> report)
    {
        if (!expect(DessertCatalog.TryGet(kindId, out var kind), $"the catalog resolves {kindId}"))
        {
            return;
        }

        var inventory = InventoryManagerNew.Instance;
        ArtiState.Arrived = true;
        ArtiState.Accepted = true;
        ArtiState.Flyers = CooperationLevels.FlyersFor(TopLevel);
        inventory.money = TestMoney;
        EmptyPlaces();
        FillStorages(kindId, expect);
        FillBoxesAndOrders(kindId, expect);
        BakeOne(kind, expect, report);
        SetMenu(kind, expect);
        CheckOwnRecipes(kindId, expect);
        CheckSeasons(kindId, expect);
        CheckPerk(kind, expect);
        CheckSpoiled(kind, expect);
        report($"DESSERT filled {kindId}: arti level {ArtiState.Level}, catalog {DessertCatalog.Count}, on the price list {DessertPrices.OnTheList().Count}");
    }

    public static void Kept(string kindId, Func<bool, string, bool> expect, Action<string> report)
    {
        if (!expect(DessertCatalog.TryGet(kindId, out var kind), $"the catalog resolves {kindId}"))
        {
            return;
        }

        report($"DESSERT kept \"{DessertCatalog.NameOf(kind)}\" listed={DessertCatalog.IndexOf(kindId) >= 0} energy={kind.Energy} price={DessertPrices.Price(kind)}");
        expect(DessertFridge.CountOfKind(kindId) == Pieces, $"the fridge kept {DessertFridge.CountOfKind(kindId)} of {Pieces}");
        var fromFridge = DessertFridge.TakeOldest(PlaceInFridge(kindId), 1, out var taken);
        expect(fromFridge != null && taken == 1, "a piece comes out of the fridge");
        expect(DessertCase.PutAnywhere(fromFridge, 1) == 1, "that piece goes into the display case");
        expect(CountInChest(kindId) == Pieces, $"the chest kept {CountInChest(kindId)} of {Pieces}");
        expect(CountOnShelf(kindId) == Pieces, $"the shelf kept {CountOnShelf(kindId)} of {Pieces}");
        expect(BoxWith(kindId) >= 0, "Arti's box still lists it");
        expect(BoxExtraWith(kindId) >= 0, "a box that carries it next to a game dessert kept it");
        expect(ArtiOrders.HasPending(kindId), "Arti's order for it is still pending");
        expect(MenuSale.IsDessertOn(kindId), "it is still on the menu");
        expect(kind.Perk == DessertPerk.None || DessertPerks.ActiveEntries().Any(entry => entry.kindId == kindId), "its bonus is still active");
        expect(OvenJob.Has && OvenJob.Current.kindId == kindId, "the batch in the oven is still its own");
        expect(DessertOwn.All.Any(recipe => recipe.name == OwnName && DessertCatalog.TryGet(recipe.Id, out var own) && own.Name == OwnName), "the player's own recipe is untouched");
        OpenBox(kindId, expect);
        Deliver(kindId, expect);
        CollectFromOven(kindId, expect, report);
    }

    public static void Furnish(Func<bool, string, bool> expect)
    {
        var player = PlayerController.Instance;
        var origin = player != null ? player.transform.position : Vector3.zero;
        foreach (var id in new[] { FridgeKind, OvenKind })
        {
            if (DecorPiece.All.Any(piece => piece != null && piece.Kind != null && piece.Kind.Id == id))
            {
                expect(true, $"{id} is already in the cafe");
                continue;
            }

            origin += Vector3.right;
            var made = DecorStore.MakeAndPlace(DecorKinds.ById(id), origin, out var reason);
            expect(made != null, $"{id} was placed ({reason})");
        }
    }

    private static void EmptyPlaces()
    {
        DessertFridge.Clear();
        DessertBoxes.Clear();
        ArtiOrders.Clear();
        OvenJob.Clear();
        ChestStorage.Take(TestChest, ChestSlot, IngredientAmount);
        ShelfStorage.Take(ShelfSlot, IngredientAmount);
    }

    private static void FillStorages(string kindId, Func<bool, string, bool> expect)
    {
        expect(DessertFridge.PutAnywhere(NewPiece(kindId), Pieces) == Pieces, $"the fridge took {Pieces}");
        expect(DessertFridge.CountOfKind(kindId) == Pieces, "the fridge counts them");
        expect(ChestStorage.Ensure(TestChest, 1) != null, "a test chest exists");
        expect(ChestStorage.Put(TestChest, ChestSlot, NewPiece(kindId), Pieces) == Pieces, $"the chest took {Pieces}");
        expect(ShelfStorage.Put(ShelfSlot, NewPiece(kindId), Pieces) == Pieces, $"the shelf took {Pieces}");
        var stock = DessertStock.Of(kindId);
        expect(stock.fridge == Pieces && stock.cabinet == Pieces, $"stock counts them ({DessertStock.Detail(stock)})");
    }

    private static void FillBoxesAndOrders(string kindId, Func<bool, string, bool> expect)
    {
        var before = DessertBoxes.All.Count;
        DessertBoxes.Leave(kindId, Pieces, DessertClock.Now);
        DessertBoxes.Leave(GameDessert, 1, DessertClock.Now, new[] { new ArtiOrders.Item { kindId = kindId, count = Pieces } });
        expect(DessertBoxes.All.Count == before + 2, "two boxes were left");
        expect(BoxWith(kindId) >= 0 && BoxExtraWith(kindId) >= 0, "both boxes list it");
        var cart = new List<KeyValuePair<string, int>> { new(kindId, Pieces), new(GameDessert, 1) };
        expect(ArtiOrders.TryPlaceCart(cart), "Arti takes an order with it");
        expect(ArtiOrders.HasPending(kindId), "the order is pending");
    }

    private static void BakeOne(DessertKind kind, Func<bool, string, bool> expect, Action<string> report)
    {
        expect(BakingRecipes.IsBakeable(kind.Id, out _), "the oven offers it");
        var needs = BakingRecipes.NeedsFor(kind, 1);
        foreach (var need in needs)
        {
            InventoryManagerNew.Instance.AddItemOrStash(need.anyOf[0], IngredientAmount);
        }

        expect(BakingRecipes.CanAfford(kind, 1, out var missing), $"the ingredients are enough ({missing})");
        var oven = OvenSpot.Placed;
        if (oven == null)
        {
            report("DESSERT no oven is placed: the batch is started without one");
            OvenJob.Begin(kind.Id, 1, OvenBalance.BakeMinutes(kind, 1), string.Empty);
        }
        else
        {
            OvenJob.Clear();
            expect(oven.TryStart(kind.Id, 1, out var error), $"the oven starts baking it ({error})");
        }

        OvenJob.MarkReady();
        expect(OvenJob.Ready && OvenJob.Current.kindId == kind.Id, $"the batch is ready ({OvenBalance.BakeMinutes(kind, 1)} minutes)");
    }

    private static void SetMenu(DessertKind kind, Func<bool, string, bool> expect)
    {
        expect(DessertPrices.IsOnTheList(kind), "the price list shows it");
        var price = DessertPrices.Standard(kind) + 1;
        DessertPrices.SetPrice(kind, price);
        expect(DessertPrices.Price(kind) == price, $"the player's price is used ({price})");
        MenuSale.SetDessert(kind.Id, false);
        expect(!DessertCase.OrderableKinds().Contains(kind.Id), "guests cannot order it while it is off the menu");
        MenuSale.SetDessert(kind.Id, true);
        DessertCase.PutAnywhere(NewPiece(kind.Id), 1);
        expect(DessertCase.OrderableKinds().Contains(kind.Id), "guests can order it again");
    }

    private static void CheckOwnRecipes(string kindId, Func<bool, string, bool> expect)
    {
        if (DessertOwn.All.All(recipe => recipe.name != OwnName))
        {
            DessertOwn.Save(NewRecipe, OwnName, OwnForm, 1, 1, false, string.Empty);
        }

        var own = DessertOwn.All.First(recipe => recipe.name == OwnName);
        var ownIndex = DessertCatalog.IndexOf(own.Id);
        var packIndex = DessertCatalog.IndexOf(kindId);
        expect(ownIndex > packIndex, $"the player's recipes come after pack desserts ({ownIndex} > {packIndex})");
        expect(DessertCatalog.Get(ownIndex).Id == own.Id && DessertCatalog.Get(packIndex).Id == kindId, "both indexes read back");
        expect(DessertCatalog.Count == DessertCatalog.All.Count, "Count matches All with a player's recipe");
        expect(DessertItems.IconOf(DessertCatalog.Get(ownIndex)) != null, "the player's recipe keeps its icon");
        expect(BakingRecipes.IsBakeable(own.Id, out _) && BakingRecipes.IsBakeable(kindId, out _), "the oven offers both");
    }

    private static void CheckSeasons(string kindId, Func<bool, string, bool> expect)
    {
        var before = FestiveDesserts.DebugSeason;
        foreach (var season in new[] { DessertSeason.Halloween, DessertSeason.NewYear, DessertSeason.None })
        {
            FestiveDesserts.DebugSeason = season;
            var all = DessertCatalog.All;
            expect(all.Select(kind => kind.Id).Distinct().Count() == all.Count, $"{season}: no dessert is listed twice ({all.Count})");
            expect(all.Count == DessertCatalog.Count, $"{season}: Count matches All");
            expect(Enumerable.Range(0, all.Count).All(index => DessertCatalog.Get(index).Id == all[index].Id && DessertCatalog.IndexOf(all[index].Id) == index), $"{season}: every index reads back");
            expect(DessertCatalog.IndexOf(kindId) >= DessertCatalog.BaseCount, $"{season}: the pack dessert is listed");
            expect(DessertCatalog.FestiveKinds(season).All(kind => DessertCatalog.IndexOf(kind.Id) >= 0), $"{season}: the festive desserts are listed");
        }

        FestiveDesserts.DebugSeason = before;
    }

    private static void CheckPerk(DessertKind kind, Func<bool, string, bool> expect)
    {
        DessertPerks.Start(kind);
        var active = DessertPerks.ActiveEntries().Where(entry => entry.kindId == kind.Id).ToList();
        expect(active.Count == (kind.Perk == DessertPerk.None ? 0 : 1), $"eating it gives its bonus once ({kind.Perk} {kind.PerkPercent}%)");
        expect(kind.Perk == DessertPerk.None || (DessertPerks.ActiveKind(out var shown) && shown.Id == kind.Id), "the bonus icon is this dessert");
    }

    private static void CheckSpoiled(DessertKind kind, Func<bool, string, bool> expect)
    {
        var batch = DessertLedger.NewBatchAt(kind.Id, DessertStorage.Warm, DessertClock.Now - MinutesToSpoil);
        var fresh = DessertItems.IconOf(kind);
        var spoiled = DessertItems.IconFor(kind, batch);
        expect(DessertLedger.IsSpoiled(batch), "an old piece counts as gone off");
        expect(spoiled != null && spoiled != fresh && spoiled.rect.size == fresh.rect.size, "a spoiled piece has its own picture, as large as the fresh one");
    }

    private static void OpenBox(string kindId, Func<bool, string, bool> expect)
    {
        var before = DessertStock.Of(kindId).bag;
        expect(DessertBoxes.Open(BoxWith(kindId)), "Arti's box opens");
        expect(DessertBoxes.Open(BoxExtraWith(kindId)), "the mixed box opens");
        expect(DessertStock.Of(kindId).bag == before + Pieces + Pieces, $"the bag got both lots ({before} to {DessertStock.Of(kindId).bag})");
    }

    private static void Deliver(string kindId, Func<bool, string, bool> expect)
    {
        expect(ArtiOrders.DeliverNow(0), "Arti's order is delivered");
        expect(!ArtiOrders.HasPending(kindId) && BoxWith(kindId) >= 0, "the delivered box lists it");
    }

    private static void CollectFromOven(string kindId, Func<bool, string, bool> expect, Action<string> report)
    {
        var oven = OvenSpot.Placed;
        if (oven == null)
        {
            report("DESSERT no oven is placed: the batch was not collected");
            return;
        }

        oven.Collect();
        expect(!OvenJob.Has, "the oven gave the batch out");
        report($"DESSERT oven collected {kindId}; the pieces fly to the bag");
    }

    private static InventoryItemData NewPiece(string kindId) =>
        DessertItems.For(kindId, DessertLedger.NewBatch(kindId, DessertStorage.Warm));

    private static int PlaceInFridge(string kindId) =>
        Enumerable.Range(0, DessertFridge.PlaceCount).FirstOrDefault(index => DessertFridge.KindAt(index) == kindId);

    private static int BoxWith(string kindId) =>
        IndexOfBox(box => box.kindId == kindId);

    private static int BoxExtraWith(string kindId) =>
        IndexOfBox(box => box.kindId == GameDessert && box.extras != null && box.extras.Any(item => item.kindId == kindId));

    private static int IndexOfBox(Func<DessertBoxes.Box, bool> matches)
    {
        for (var index = 0; index < DessertBoxes.All.Count; index++)
        {
            if (matches(DessertBoxes.All[index]))
            {
                return index;
            }
        }

        return -1;
    }

    private static int CountInChest(string kindId) =>
        Amount(ChestStorage.Slot(TestChest, ChestSlot), kindId);

    private static int CountOnShelf(string kindId) =>
        Amount(ShelfStorage.Get(ShelfSlot), kindId);

    private static int Amount(InventoryEntry? entry, string kindId) =>
        entry != null && entry.itemData != null && DessertItems.TryRead(entry.itemData, out var kind, out _) && kind.Id == kindId ? entry.quantity : 0;
}
