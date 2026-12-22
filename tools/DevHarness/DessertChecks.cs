using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CaramelContentFramework.DevHarness;

internal static class DessertChecks
{
    private const string Usage = "DESSERT use check <kind> <form>, orphan <kind> <form>, case <kind>, bag <kind> [n], seen <kind>, window, select <kind>, close, caseui, caseclose, resume, awake, live, guests, cup, serve <kind>, plates, furnish, fill <kind>, kept <kind>, combo <kind>, staff, open fridge|oven|prices|none, season halloween|newyear|auto, speed <factor>";
    private const string CaseSaveKey = "DessertCase.v1";
    private const string CloseWindowMethod = "CloseNow";
    private const string SelectCardMethod = "DebugSelect";
    private const string PlaceholderPrefix = "DessertPlaceholder_";
    private const int CasePieces = 3;
    private const int DefaultBagPieces = 2;
    private const int FirstLevel = 1;
    private const float MiddleRoll = 0.5f;
    private const float NormalSpeed = 1f;
    private const int LiveHour = 10;
    private const int TallyTail = 12;
    private const string TallySaveKey = "Dessert.Tally";
    private const string PlateObjectName = "DessertPlate";
    private const int CounterPlaces = 2;
    private const string ToGoField = "prefersToGo";
    private const string CloseMessage = "Close";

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
                case "awake":
                    StayAwake(report);
                    break;
                case "plates":
                    Plates(report);
                    break;
                case "cup":
                    Cups(report);
                    break;
                case "live":
                    GoLive(report);
                    break;
                case "guests":
                    Guests(report);
                    break;
                case "serve":
                    Serve(kindId, report);
                    break;
                case "combo":
                    Combo(kindId, report);
                    break;
                case "staff":
                    Staff(report);
                    break;
                case "scroll":
                    ScrollToTheEnd(report);
                    break;
                case "open":
                    OpenWindow(kindId, report);
                    break;
                case "season":
                    FestiveDesserts.DebugSeason = Enum.TryParse<DessertSeason>(kindId, true, out var season) ? season : (DessertSeason?)null;
                    report($"DESSERT season {FestiveDesserts.SeasonNow} catalog={DessertCatalog.Count}");
                    break;
                case "furnish":
                    DessertPlaces.Furnish(expect);
                    break;
                case "fill":
                    DessertPlaces.Fill(kindId, expect, report);
                    break;
                case "kept":
                    DessertPlaces.Kept(kindId, expect, report);
                    break;
                case "speed":
                    Time.timeScale = float.TryParse(kindId, NumberStyles.Float, CultureInfo.InvariantCulture, out var scale) ? scale : NormalSpeed;
                    report($"DESSERT speed {Time.timeScale:0.0}");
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

    private static void StayAwake(Action<string> report)
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Public;
        var type = typeof(FocusPause);
        type.GetField("TestEnabled", hidden | BindingFlags.Static)?.SetValue(null, (bool?)false);
        var pause = type.GetField("instance", hidden | BindingFlags.Static)?.GetValue(null) as FocusPause;
        var worldHeld = type.GetField("worldHeld", hidden | BindingFlags.Instance);
        var wasHeld = false;
        if (pause != null && worldHeld != null && (bool)worldHeld.GetValue(pause))
        {
            wasHeld = true;
            GamePause.Release(pause);
            worldHeld.SetValue(pause, false);
        }

        if (PauseMenu.IsOpen && PauseMenu.Instance != null)
        {
            PauseMenu.Instance.Resume();
        }

        Resources.FindObjectsOfTypeAll<LevelUpPopupUI>()
            .Where(popup => popup != null && popup.IsOpen)
            .ToList()
            .ForEach(popup => popup.Close());
        Resources.FindObjectsOfTypeAll<ArtiLevelUpModal>()
            .Where(modal => modal != null && ArtiLevelUpModal.IsOpen)
            .ToList()
            .ForEach(modal => modal.SendMessage(CloseMessage));

        report($"DESSERT awake focusPause={(pause != null)} worldWasHeld={wasHeld} holders={GamePause.HolderCount} paused={GamePause.IsPaused} timeScale={Time.timeScale.ToString("0.0", CultureInfo.InvariantCulture)} intro={IntroCutscene.IsRunning} focused={Application.isFocused}");
    }

    private static void Cups(Action<string> report)
    {
        var cafe = NPCManager_Cafe.Instance;
        if (cafe == null)
        {
            report("DESSERT cup: the cafe has no counter yet");
            return;
        }

        var placed = new List<string>();
        for (var index = 0; index < CounterPlaces; index++)
        {
            var guest = cafe.GetFrontCustomer(index);
            var place = cafe.GetCounterPlace(index);
            if (guest == null || place == null || !place.IsFree || !guest.CanTakeCupNow())
            {
                continue;
            }

            if (Seat.AnyInService)
            {
                typeof(NPCController).GetField(ToGoField, BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(guest, false);
            }

            var cup = CupLedger.Spawn(
                false,
                OrderOf<bool>(guest, ToGoField),
                place,
                false,
                OrderOf<TeaKind>(guest, "orderedTea"),
                OrderOf<TeaAdditive>(guest, "orderedAdditive"),
                OrderOf<CoffeeDrink>(guest, "orderedDrink"),
                OrderOf<MilkKind>(guest, "orderedMilk"));
            placed.Add($"{guest.name}:{(cup != null ? guest.OrderHint() : "no cup")}");
        }

        report($"DESSERT cup placed={placed.Count} [{string.Join(",", placed)}]");
    }

    private static T OrderOf<T>(NPCController guest, string field)
        where T : struct
    {
        var info = typeof(NPCController).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
        return info != null && info.GetValue(guest) is T value ? value : default;
    }

    private static void Plates(Action<string> report)
    {
        var plates = Resources.FindObjectsOfTypeAll<SpriteRenderer>()
            .Where(renderer => renderer != null && renderer.gameObject.name == PlateObjectName && renderer.gameObject.scene.IsValid())
            .Select(renderer => $"{(renderer.sprite != null ? renderer.sprite.name : "-")}:{(renderer.gameObject.activeInHierarchy ? "shown" : "hidden")}")
            .ToList();
        report($"DESSERT plates count={plates.Count} [{string.Join(",", plates)}]");
    }

    private static void GoLive(Action<string> report)
    {
        ArtiState.Arrived = true;
        ArtiState.Accepted = true;
        NPCController.DebugForceDessertWish = true;
        NPCManager.DebugForceCafeDemand = true;
        IntroLocks.NoRandomGuests = false;

        var time = TimeManager.Instance;
        if (time != null)
        {
            time.currentHour = LiveHour;
            time.currentMinute = 0;
        }

        var cafe = CafeManager.Instance;
        if (cafe != null)
        {
            cafe.OpenCafe();
        }

        var scenes = string.Join(",", Enumerable.Range(0, SceneManager.sceneCount).Select(index => SceneManager.GetSceneAt(index).name));
        var locks = string.Join(",", typeof(IntroLocks)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(bool) && (bool)field.GetValue(null))
            .Select(field => field.Name));
        report($"DESSERT live cafeOpen={(cafe != null && cafe.IsOpen)} hour={(time != null ? time.currentHour : -1)} scenes=[{scenes}] introLocks=[{locks}] anyLock={IntroLocks.AnyActive} artiAccepted={ArtiState.Accepted} intro={IntroCutscene.IsRunning} holders={GamePause.HolderCount} timeScale={Time.timeScale.ToString("0.0", CultureInfo.InvariantCulture)}");
    }

    private static void Guests(Action<string> report)
    {
        var guests = NPCController.ActiveNow().Where(guest => guest != null).ToList();
        var inCafe = guests.Where(guest => guest.InTheCafe).ToList();
        var states = string.Join(",", inCafe.GroupBy(guest => guest.CurrentState).Select(group => $"{group.Key}:{group.Count()}"));
        var wishing = guests.Where(guest => guest.WantsDessert).ToList();
        var wanted = string.Join(",", wishing.Select(guest => guest.DessertWanted).Distinct());
        var served = guests.Count(guest => guest.DessertServedThisVisit);
        var time = TimeManager.Instance;
        report($"DESSERT guests active={guests.Count} inCafe={inCafe.Count} states=[{states}] wantDessert={wishing.Count} wishOn={wishing.Count(guest => guest.DessertWishIsOn)} wanted=[{wanted}] servedThisVisit={served} holders={GamePause.HolderCount} clock={(time != null ? $"{time.currentHour:00}:{time.currentMinute:00}" : "-")} paused={PauseMenu.IsOpen} focused={Application.isFocused}");
    }

    private static void Serve(string kindId, Action<string> report)
    {
        var guest = NPCController.ActiveNow().FirstOrDefault(candidate => candidate != null && candidate.WantsDessert && candidate.DessertWanted == kindId);
        if (guest == null)
        {
            report($"DESSERT serve: no guest wants {kindId}");
            return;
        }

        var moneyBefore = Money();
        var before = DessertCase.CountOfKind(kindId);
        var taken = DessertCase.TakeOneIntoTheHands(kindId);
        var held = DessertEating.HeldItem();
        var served = held != null && guest.TryServeDessert(held);
        report($"DESSERT serve guest={guest.name} take={taken} held={(held != null ? held.id : "-")} served={served} servedFlag={guest.DessertServedThisVisit} stillWants={guest.WantsDessert} case={before}->{DessertCase.CountOfKind(kindId)} money={moneyBefore}->{Money()} tally=\"{TallyOf(kindId)}\"");
    }

    private static void Combo(string kindId, Action<string> report)
    {
        MendTheCounter();
        NPCController.DebugForceTableOrder = false;
        NPCController.DebugForceComboOrder = true;
        var cafe = NPCManager_Cafe.Instance;
        var front = Enumerable.Range(0, CounterPlaces)
            .Select(index => cafe != null ? cafe.GetFrontCustomer(index) : null)
            .FirstOrDefault(guest => guest != null && guest.ComboDessertServable && guest.ComboKindId == kindId);
        if (front == null)
        {
            var waiting = NPCController.ActiveNow().Count(guest => guest != null && guest.ComboDessertPending);
            report($"DESSERT combo mended={DessertCaseSpot.CounterIsMended} seats={Seat.AnyInService} ordered={waiting} servable=0");
            return;
        }

        var hint = front.ComboHint();
        var moneyBefore = Money();
        var taken = DessertCase.TakeOneIntoTheHands(kindId);
        var held = DessertEating.HeldItem();
        var served = held != null && front.TryServeDessert(held);
        report($"DESSERT combo served={served} take={taken} order=\"{hint}\" left=\"{front.OrderHint()}\" dessertPending={front.ComboDessertPending} money={moneyBefore}->{Money()} tally=\"{TallyOf(kindId)}\"");
    }

    private static void MendTheCounter()
    {
        if (!DessertCaseSpot.CounterIsMended && SergeiServiceManager.Instance != null)
        {
            SergeiServiceManager.Instance.DebugRepairAll();
        }
    }

    private static void Staff(Action<string> report)
    {
        MendTheCounter();
        NPCController.DebugForceTableOrder = true;
        NPCController.DebugForceTableOrderToGo = false;
        StaffState.Met = true;
        StaffState.Hired = true;
        var worker = StaffWorker.Spawn();
        report($"DESSERT staff present={(worker != null)} scene={(worker != null ? worker.gameObject.scene.name : "-")} holds={(worker != null && worker.HoldsDessert ? worker.HeldDessertKind : "-")} money={Money()} mended={DessertCaseSpot.CounterIsMended} tally=\"{GamePrefs.GetString(TallySaveKey)}\"");
    }

    private static void ScrollToTheEnd(Action<string> report)
    {
        var moved = 0;
        foreach (var scroll in Resources.FindObjectsOfTypeAll<ScrollRect>().Where(candidate => candidate != null && candidate.isActiveAndEnabled))
        {
            scroll.verticalNormalizedPosition = 0f;
            moved++;
        }

        report($"DESSERT scrolled {moved} list(s) to the end");
    }

    private static void OpenWindow(string name, Action<string> report)
    {
        DessertFridgeUI.CloseIfOpen();
        OvenWindow.Close();
        CallArtiWindow(CloseWindowMethod);

        switch (name)
        {
            case "fridge":
                DessertFridgeUI.Open();
                break;
            case "oven":
                OvenWindow.Open(OvenSpot.Placed);
                break;
            case "prices":
                CoffeePriceWindow.Open();
                Resources.FindObjectsOfTypeAll<CoffeePricePopup>()
                    .FirstOrDefault(popup => popup != null && popup.gameObject.scene.IsValid())
                    ?.ShowDessertTab();
                break;
        }

        report($"DESSERT open {name}: fridge={DessertFridgeUI.IsOpen} oven={OvenWindow.IsOpen} prices={CoffeePriceWindow.IsOpen}");
    }

    private static string Money()
    {
        var inventory = InventoryManagerNew.Instance;
        var field = typeof(InventoryManagerNew).GetField("money", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return inventory != null && field != null ? Convert.ToString(field.GetValue(inventory), CultureInfo.InvariantCulture) : "-";
    }

    private static string TallyOf(string kindId)
    {
        var tally = GamePrefs.GetString(TallySaveKey);
        var at = tally.IndexOf(kindId, StringComparison.Ordinal);
        return at < 0 ? string.Empty : tally.Substring(at, Math.Min(kindId.Length + TallyTail, tally.Length - at));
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
