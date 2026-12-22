using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace CaramelContentFramework.DevHarness;

internal static class DessertChecks
{
    private const string Usage = "DESSERT use check <kind> <form>, orphan <kind> <form>, case <kind>, bag <kind> [n], seen <kind>, window, select <kind>, close, caseui, caseclose, resume";
    private const string CaseSaveKey = "DessertCase.v1";
    private const string CloseWindowMethod = "CloseNow";
    private const string SelectCardMethod = "DebugSelect";
    private const string PlaceholderPrefix = "DessertPlaceholder_";
    private const int CasePieces = 3;
    private const int DefaultBagPieces = 2;
    private const int FirstLevel = 1;
    private const float MiddleRoll = 0.5f;

    public static void Run(string[] arguments, Func<bool, string, bool> expect, Action<string> report)
    {
        var verb = arguments.Length > 0 ? arguments[0].ToLowerInvariant() : string.Empty;
        var kindId = arguments.Length > 1 ? arguments[1] : string.Empty;
        var third = arguments.Length > 2 ? arguments[2] : string.Empty;
        try
        {
            switch (verb)
            {
                case "check":
                    CheckInstalled(kindId, third, expect, report);
                    break;
                case "orphan":
                    CheckOrphan(kindId, third, expect, report);
                    break;
                case "case":
                    Stock(kindId, expect);
                    break;
                case "bag":
                    Bag(kindId, int.TryParse(third, out var amount) ? amount : DefaultBagPieces, expect);
                    break;
                case "seen":
                    Seen(kindId, report);
                    break;
                case "window":
                    OpenArtiWindow(expect);
                    break;
                case "select":
                    expect(CallArtiWindow(SelectCardMethod, DessertCatalog.IndexOf(kindId)), $"the card of {kindId} was selected in Arti's window");
                    break;
                case "close":
                    expect(CallArtiWindow(CloseWindowMethod), "Arti's window was closed");
                    break;
                case "caseui":
                    DessertCaseUI.Open();
                    report($"DESSERT case window open={DessertCaseUI.IsOpen}");
                    break;
                case "caseclose":
                    DessertCaseUI.CloseIfOpen();
                    report($"DESSERT case window open={DessertCaseUI.IsOpen}");
                    break;
                case "resume":
                    Resume(report);
                    break;
                default:
                    report(Usage);
                    break;
            }
        }
        catch (Exception exception)
        {
            report($"FAIL dessert {verb} threw {exception.GetType().Name}: {exception.Message}");
            Debug.LogException(exception);
        }
    }

    private static void CheckInstalled(string kindId, string formId, Func<bool, string, bool> expect, Action<string> report)
    {
        if (!TryGetPair(kindId, formId, expect, out var kind, out var form))
        {
            return;
        }

        var index = DessertCatalog.IndexOf(kindId);
        expect(index >= DessertCatalog.BaseCount, $"its index comes after the game's own desserts (index {index}, base {DessertCatalog.BaseCount})");
        expect(DessertCatalog.All.Count(candidate => candidate.Id == kindId) == 1, "it is listed once");
        expect(DessertCatalog.Count == DessertCatalog.All.Count, $"Count matches All ({DessertCatalog.Count})");
        expect(index >= 0 && DessertCatalog.Get(index).Id == kindId, "Get(index) returns it");
        expect(DessertCatalog.IsUnlocked(index, kind.Level), $"it is unlocked at Arti level {kind.Level}");
        expect(kind.Level == FirstLevel || !DessertCatalog.IsUnlocked(index, kind.Level - 1), $"it is locked below level {kind.Level}");
        expect(DessertCatalog.IndexOf(formId) < DessertCatalog.BaseCount, "its form keeps its place among the game's desserts");
        expect(DessertOwn.All.All(recipe => DessertCatalog.TryGet(recipe.Id, out _)), $"the player's own recipes still resolve ({DessertOwn.Count})");
        expect(BakingRecipes.NeedsFor(kind, 1).Count > 0, $"the oven has a recipe for it ({BakingRecipes.NeedsFor(kind, 1).Count} ingredients)");
        Describe(kind, form, expect, report);
        CheckItem(kind, expect);
        var icon = DessertItems.IconOf(kind);
        expect(icon != null && icon != DessertItems.IconOf(form) && !icon.name.StartsWith(PlaceholderPrefix, StringComparison.Ordinal), "the icon is the pack's own picture");
        CheckBorrowedPictures(kind, form, expect);
    }

    private static void CheckOrphan(string kindId, string formId, Func<bool, string, bool> expect, Action<string> report)
    {
        if (!TryGetPair(kindId, formId, expect, out var kind, out var form))
        {
            return;
        }

        expect(DessertCatalog.IndexOf(kindId) < 0, "it has no place in the catalog list");
        expect(DessertCatalog.All.All(candidate => candidate.Id != kindId), "Arti, the oven and the price list do not see it");
        Describe(kind, form, expect, report);
        CheckItem(kind, expect);
        expect(DessertItems.IconOf(kind) != null && DessertItems.IconOf(kind) == DessertItems.IconOf(form), "it shows the icon of its form");
        CheckBorrowedPictures(kind, form, expect);
    }

    private static bool TryGetPair(string kindId, string formId, Func<bool, string, bool> expect, out DessertKind kind, out DessertKind form)
    {
        form = default;
        return expect(DessertCatalog.TryGet(kindId, out kind), $"the catalog resolves {kindId}")
            && expect(DessertCatalog.TryGet(formId, out form), $"the form {formId} is a game dessert");
    }

    private static void Describe(DessertKind kind, DessertKind form, Func<bool, string, bool> expect, Action<string> report)
    {
        expect(kind.Eat == form.Eat && kind.Bites == form.Bites, $"it is eaten like its form ({kind.Eat}, {kind.Bites} bites)");
        report($"DESSERT kind name=\"{DessertCatalog.NameOf(kind)}\" raw=\"{kind.Name}\" level={kind.Level} perk={kind.Perk} {kind.PerkPercent}% energy={kind.Energy} catalog={kind.CatalogPrice} price={DessertPrices.Price(kind)} standard={DessertPrices.Standard(kind)}");
    }

    private static void CheckItem(DessertKind kind, Func<bool, string, bool> expect)
    {
        var batch = DessertLedger.NewBatch(kind.Id, DessertStorage.Case);
        var itemId = DessertItemId.Make(kind.Id, batch);
        var item = DessertItems.For(kind.Id, batch);
        expect(item != null && item.id == itemId, $"an inventory item exists for it ({itemId})");
        expect(item != null && ItemDatabase.Instance != null && ItemDatabase.Instance.GetItemDataById(itemId) == item, "ItemDatabase resolves the item id");
        expect(DessertItems.TryRead(item, out var readKind, out var readBatch) && readKind.Id == kind.Id && readBatch == batch, "the item reads back as this dessert");
    }

    private static void CheckBorrowedPictures(DessertKind kind, DessertKind form, Func<bool, string, bool> expect)
    {
        var plate = DessertPictures.Plate(kind, 0);
        expect(plate != null && plate == DessertPictures.Plate(form, 0), "the plate picture is the form's");
        expect(DessertPictures.Plate(kind, kind.Bites) != null, $"the last plate stage is there (stage {kind.Bites})");
        var held = DessertPictures.Held(kind, 0);
        expect(held != null && held == DessertPictures.Held(form, 0), "the held picture is the form's");
    }

    private static InventoryItemData? NewItem(string kindId) =>
        DessertItems.For(kindId, DessertLedger.NewBatch(kindId, DessertStorage.Case));

    private static void Stock(string kindId, Func<bool, string, bool> expect)
    {
        var item = NewItem(kindId);
        if (!expect(item != null, $"an item of {kindId} for the display case"))
        {
            return;
        }

        var before = DessertCase.CountOfKind(kindId);
        var placed = DessertCase.PutAnywhere(item, CasePieces);
        expect(placed == CasePieces, $"the display case took {placed} of {CasePieces}");
        expect(DessertCase.CountOfKind(kindId) == before + placed, $"the case counts {before + placed} of it");
        expect(DessertCase.FreshKinds().Contains(kindId), "fresh kinds in the case include it");
        expect(DessertCase.OrderableKinds().Contains(kindId), "guests may order it");
        expect(NPCController.DessertsInStock().Contains(kindId), "the guest code sees it in stock");
        expect(DessertLure.Pick(new List<string> { kindId }, MiddleRoll) == kindId, "a guest's pick can land on it");
        expect(DessertStock.Of(kindId).display == before + placed, "stock counts it in the display case");
    }

    private static void Bag(string kindId, int amount, Func<bool, string, bool> expect)
    {
        var item = NewItem(kindId);
        var inventory = InventoryManagerNew.Instance;
        expect(item != null && inventory != null && inventory.AddItem(item, amount), $"added {amount} of {kindId} to the bag");
    }

    private static void Seen(string kindId, Action<string> report)
    {
        var known = DessertCatalog.TryGet(kindId, out _);
        var listed = DessertCatalog.IndexOf(kindId) >= 0;
        var raw = GamePrefs.GetString(CaseSaveKey);
        var inventory = InventoryManagerNew.Instance;
        var entries = inventory != null && inventory.items != null
            ? inventory.items.Where(entry => entry != null && entry.itemData != null).ToList()
            : new List<InventoryEntry>();
        var bag = entries.Where(entry => entry.itemData.id != null && entry.itemData.id.Contains(kindId)).Sum(entry => entry.quantity);
        var orderable = DessertCase.OrderableKinds().Contains(kindId);
        report($"DESSERT seen kind={kindId} known={known} listed={listed} caseCount={DessertCase.CountOfKind(kindId)} orderable={orderable} caseRawHasId={raw.Contains(kindId)} bag={bag} bagEntries={entries.Count} catalog={DessertCatalog.Count} base={DessertCatalog.BaseCount}");
    }

    private static void OpenArtiWindow(Func<bool, string, bool> expect)
    {
        var level = Math.Max(ArtiState.Level, FirstLevel);
        var opened = ArtiOrderWindow.Open(level, (string _, int _) => { });
        expect(opened, $"Arti's order window opened at level {level} with {DessertCatalog.UnlockedCount(level)} unlocked desserts");
    }

    private static bool CallArtiWindow(string method, params object[] arguments)
    {
        var target = typeof(ArtiOrderWindow).GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (target == null)
        {
            return false;
        }

        target.Invoke(null, arguments);
        return true;
    }

    private static void Resume(Action<string> report)
    {
        var wasOpen = PauseMenu.IsOpen;
        if (wasOpen && PauseMenu.Instance != null)
        {
            PauseMenu.Instance.Resume();
        }

        report($"DESSERT resume pauseWasOpen={wasOpen} focused={Application.isFocused}");
    }
}
