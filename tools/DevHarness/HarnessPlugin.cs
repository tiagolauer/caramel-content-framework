using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using CaramelContentFramework.Api;
using UnityEngine;

namespace CaramelContentFramework.DevHarness;

[BepInPlugin(Guid, "CCF Dev Harness", "0.1.0")]
[BepInDependency(CaramelContent.Guid)]
public sealed class HarnessPlugin : BaseUnityPlugin
{
    public const string Guid = "com.tiagolauer.caramelcontentframework.devharness";

    private const string FolderName = "ccf-dev";
    private const string CommandFile = "command.txt";
    private const string ResultFile = "results.txt";
    private const float PollSeconds = 0.5f;
    private const float EatTimeoutSeconds = 20f;
    private const int EnergyToSpend = 60;

    private const string Cookie = "ccf:tiagolauer.cozysnacks/matcha_cookie";
    private const string Jar = "ccf:tiagolauer.cozysnacks/caramel_jar";
    private const string CookiePortuguese = "Biscoito de Matcha";
    private const int CookiePrice = 14;
    private const int JarPrice = 25;
    private const int CookieEnergy = 30;
    private const int KateBaking = 8;
    private const int KateOther = 5;
    private const string TestChest = "ccf-test-chest";
    private const int ClashSlot = 2;
    private const int ShelfClashSlot = 1;
    private const int FreeSlot = 0;
    private const int ClearAmount = 99;

    private string folder = string.Empty;
    private float nextPoll;
    private bool busy;

    private void Awake()
    {
        folder = Path.Combine(Paths.BepInExRootPath, FolderName);
        Directory.CreateDirectory(folder);
        Application.runInBackground = true;
        Report($"harness ready; write a command to {Path.Combine(folder, CommandFile)}");
    }

    private void Update()
    {
        if (busy || Time.unscaledTime < nextPoll)
        {
            return;
        }

        nextPoll = Time.unscaledTime + PollSeconds;
        var path = Path.Combine(folder, CommandFile);
        if (!File.Exists(path))
        {
            return;
        }

        var command = File.ReadAllText(path).Trim();
        File.Delete(path);
        Report($"> {command}");
        StartCoroutine(Run(command));
    }

    private IEnumerator Run(string command)
    {
        busy = true;
        var parts = command.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        var verb = parts.Length > 0 ? parts[0].ToLowerInvariant() : string.Empty;
        switch (verb)
        {
            case "check":
                RunChecks();
                break;
            case "grant":
                Grant();
                break;
            case "count":
                Count();
                break;
            case "eat":
                yield return Eat();
                break;
            case "commit":
                Expect(GamePrefs.CommitNow(), "GamePrefs.CommitNow wrote the save");
                break;
            case "lang":
                SetLanguage(parts.Length > 1 ? parts[1] : "en");
                break;
            case "state":
                State();
                break;
            case "shop":
                OpenShop();
                break;
            case "stash":
                Stash();
                break;
            case "storages":
                Storages();
                break;
            case "touch":
                Touch();
                break;
            case "clash":
                Clash();
                break;
            case "ledger":
                Ledger();
                break;
            case "clear":
                ChestStorage.Take(TestChest, FreeSlot, ClearAmount);
                ChestStorage.Take(TestChest, ClashSlot, ClearAmount);
                ChestStorage.SetLabel(TestChest, null);
                ShelfStorage.Take(FreeSlot, ClearAmount);
                ShelfStorage.Take(ShelfClashSlot, ClearAmount);
                Storages();
                break;
            case "load":
                Expect(parts.Length > 1 && int.TryParse(parts[1], out var slot) && GameSession.StartGame(slot, false), "loading the save started");
                break;
            case "menu":
                Expect(GameSession.ReturnToMenu(), "returning to the menu without saving");
                break;
            default:
                Report($"unknown command '{command}'; use check, grant, count, eat, commit, lang <code>, state, shop, stash, storages, touch, clash, ledger");
                break;
        }

        busy = false;
    }

    private void RunChecks()
    {
        var api = CaramelContent.Api;
        Expect(api.LoadedPackIds.Contains("tiagolauer.cozysnacks"), "pack tiagolauer.cozysnacks is loaded");
        Expect(api.TryGetItemType(Cookie, out var cookieType), "cookie has a runtime type");
        Expect(api.TryGetItemType(Jar, out var jarType), "jar has a runtime type");
        Expect(api.IsFrameworkItem(cookieType) && !api.IsFrameworkItem(InventoryItemType.Wood), "framework items are told apart from game items");

        var database = ItemDatabase.Instance;
        if (!Expect(database != null, "ItemDatabase exists"))
        {
            return;
        }

        var cookie = database!.GetItemData(cookieType);
        Expect(cookie != null && cookie.id == Cookie, "GetItemData(type) returns the cookie");
        Expect(database.GetItemDataById(Cookie) == cookie, "GetItemDataById returns the same object");
        Expect(cookie != null && cookie.icon != null && cookie.icon.texture.width == 32, "cookie icon loaded (32 px)");
        Expect(database.GetItemData(InventoryItemType.Wood) != null, "game item Wood still resolves");
        Expect(database.GetItemDataById("ccf:missing.pack/nothing") == null, "unknown framework id resolves to nothing");

        var goods = KateShopUI.BuildGoods(null, null, false);
        var cookieGood = goods.FirstOrDefault(good => good.id == Cookie);
        var jarGood = goods.FirstOrDefault(good => good.id == Jar);
        Expect(cookieGood != null && cookieGood.unitPrice == CookiePrice && cookieGood.category == KateBaking && cookieGood.itemType == cookieType, "Kate sells the cookie (14g, baking)");
        Expect(jarGood != null && jarGood.unitPrice == JarPrice && jarGood.category == KateOther && jarGood.itemType == jarType, "Kate sells the jar (25g, other)");
        Expect(goods.Count(good => good.id.StartsWith("ccf:", StringComparison.Ordinal)) == 2, "no duplicated listings");
        var stocked = KateShopUI.BuildGoods(null, null, true);
        Expect(stocked.All(good => good.id != Cookie && good.id != Jar), "stocked-only list follows the game's category filter");

        Expect(MarketItems.IsFood(cookieType), "cookie is food");
        Expect(!MarketItems.IsFood(jarType), "jar is not food");
        Expect(MarketItems.EnergyOf(cookieType) == CookieEnergy, "cookie gives 30 energy");
        Expect(MarketFood.Picture(MarketFood.FoodName(cookieType), 0) != null, "held picture resolves");

        var original = Loc.Language;
        Loc.SetLanguage("pt");
        Expect(cookie != null && cookie.DisplayName == CookiePortuguese, $"Portuguese name is '{CookiePortuguese}' (got '{cookie?.DisplayName}')");
        Expect(cookie != null && cookie.DisplayDescription.StartsWith("Um biscoito", StringComparison.Ordinal), "Portuguese description");
        Loc.SetLanguage("en");
        Expect(cookie != null && cookie.DisplayName == "Matcha Cookie", "English name back");
        Loc.SetLanguage(original);
        Report($"language restored to {original}");
    }

    private void Grant()
    {
        var inventory = InventoryManagerNew.Instance;
        if (!Expect(inventory != null && inventory.IsLoaded, "a save is loaded"))
        {
            return;
        }

        CaramelContent.Api.TryGetItemType(Cookie, out var cookieType);
        CaramelContent.Api.TryGetItemType(Jar, out var jarType);
        var cookiesBefore = inventory!.GetAmount(cookieType);
        var jarsBefore = inventory.GetAmount(jarType);
        Expect(inventory.AddItem(cookieType, 5), "added 5 cookies");
        Expect(inventory.AddItem(jarType, 2), "added 2 jars");
        Expect(inventory.GetAmount(cookieType) == cookiesBefore + 5, "cookie count went up by 5");
        Expect(inventory.GetAmount(jarType) == jarsBefore + 2, "jar count went up by 2");
        Count();
    }

    private void Count()
    {
        var inventory = InventoryManagerNew.Instance;
        if (inventory == null || !inventory.IsLoaded)
        {
            Report("no save loaded");
            return;
        }

        CaramelContent.Api.TryGetItemType(Cookie, out var cookieType);
        CaramelContent.Api.TryGetItemType(Jar, out var jarType);
        Report($"COUNT cookie={inventory.GetAmount(cookieType)} jar={inventory.GetAmount(jarType)} slot={GamePrefs.Slot}");
    }

    private IEnumerator Eat()
    {
        var inventory = InventoryManagerNew.Instance;
        var energy = PlayerEnergy.Instance;
        if (!Expect(inventory != null && inventory.IsLoaded && energy != null, "a save is loaded with a player"))
        {
            yield break;
        }

        CaramelContent.Api.TryGetItemType(Cookie, out var cookieType);
        var slot = inventory!.items.FindIndex(entry => entry.itemData != null && entry.itemData.itemType == cookieType);
        if (!Expect(slot >= 0, "a cookie is in the inventory"))
        {
            yield break;
        }

        energy!.UseEnergy(EnergyToSpend);
        inventory.SetSelectedIndex(slot);
        yield return null;
        var cookiesBefore = inventory.GetAmount(cookieType);
        var energyBefore = energy.CurrentEnergy;
        Expect(MarketFood.Held == cookieType, "the cookie is held");
        Expect(MarketFood.TryEat(), "eating started");
        var deadline = Time.unscaledTime + EatTimeoutSeconds;
        while (MarketFood.Eating && Time.unscaledTime < deadline)
        {
            yield return null;
        }

        Expect(!MarketFood.Eating, "eating finished");
        Expect(inventory.GetAmount(cookieType) == cookiesBefore - 1, "one cookie was eaten");
        Expect(energy.CurrentEnergy - energyBefore == CookieEnergy, $"energy +{CookieEnergy} (from {energyBefore} to {energy.CurrentEnergy})");
    }

    private void SetLanguage(string code)
    {
        Loc.SetLanguage(code);
        var cookieName = CaramelContent.Api.TryGetItemType(Cookie, out var cookieType) && ItemDatabase.Instance != null
            ? ItemDatabase.Instance.GetItemData(cookieType)?.DisplayName ?? "-"
            : "-";
        Report($"language is now {Loc.Language}; languages: {string.Join(", ", Loc.Languages.Select(language => language.code))}; cookie: {cookieName}");
    }

    private void OpenShop()
    {
        var shop = KateShopUI.Instance;
        if (!Expect(shop != null, "Kate's shop window exists in this scene"))
        {
            return;
        }

        shop!.Open();
        Report("Kate's shop opened");
    }

    private void State()
    {
        var inventory = InventoryManagerNew.Instance;
        Report($"STATE slot={GamePrefs.Slot} usesFile={GamePrefs.UsesFile(GamePrefs.Slot)} loaded={inventory != null && inventory.IsLoaded} language={Loc.Language} file={(GamePrefs.HasSlot ? GamePrefs.FileOf(GamePrefs.Slot) : "-")}");
        Count();
    }

    private void Stash()
    {
        var database = ItemDatabase.Instance;
        var cookie = database != null ? database.GetItemDataById(Cookie) : null;
        var jar = database != null ? database.GetItemDataById(Jar) : null;
        if (!Expect(cookie != null && jar != null, "pack items resolve"))
        {
            return;
        }

        Expect(ChestStorage.Ensure(TestChest, 1) != null, $"chest '{TestChest}' exists");
        Expect(ChestStorage.Put(TestChest, ClashSlot, cookie, 3) == 3, $"3 cookies in chest slot {ClashSlot}");
        ChestStorage.SetLabel(TestChest, jar);
        Expect(ChestStorage.LabelOf(TestChest) == jar, "jar is the chest label");
        Expect(ShelfStorage.Put(ShelfClashSlot, jar, 2) == 2, $"2 jars on shelf slot {ShelfClashSlot}");
        Expect(WaiterStorage.StockGoods(cookie, 1) == 1, "1 cookie in the waiter's storage");
        Storages();
    }

    private void Touch()
    {
        var wood = ItemDatabase.Instance != null ? ItemDatabase.Instance.GetItemData(InventoryItemType.Wood) : null;
        if (!Expect(wood != null, "wood resolves"))
        {
            return;
        }

        Expect(ChestStorage.Put(TestChest, FreeSlot, wood, 1) == 1, $"1 wood in chest slot {FreeSlot}");
        Expect(ShelfStorage.Put(FreeSlot, wood, 1) == 1, $"1 wood on shelf slot {FreeSlot}");
        Expect(WaiterStorage.StockGoods(wood, 1) == 1, "1 wood in the waiter's storage");
        Storages();
    }

    private void Clash()
    {
        var wood = ItemDatabase.Instance != null ? ItemDatabase.Instance.GetItemData(InventoryItemType.Wood) : null;
        if (!Expect(wood != null, "wood resolves"))
        {
            return;
        }

        Expect(ChestStorage.Put(TestChest, ClashSlot, wood, 1) == 1, $"1 wood in chest slot {ClashSlot}, where the cookies were");
        ChestStorage.SetLabel(TestChest, wood);
        Expect(ChestStorage.LabelOf(TestChest) == wood, "wood is the chest label");
        Expect(ShelfStorage.Put(ShelfClashSlot, wood, 1) == 1, $"1 wood on shelf slot {ShelfClashSlot}, where the jars were");
        Storages();
    }

    private void Storages()
    {
        foreach (var key in new[] { ChestStorage.SaveKey, ShelfStorage.SaveKey, WaiterStorage.SaveKey })
        {
            var raw = GamePrefs.GetString(key);
            var packEntries = raw.Split(new[] { "ccf:" }, StringSplitOptions.None).Length - 1;
            Report($"RAW {key} packIds={packEntries}: {raw}");
        }

        Report($"LIVE chest cookie={ChestStorage.CountOf(TestChest, Cookie)} label={ChestStorage.LabelOf(TestChest)?.id ?? "-"} shelf jar={ShelfStorage.CountOf(Jar)} waiter cookie={WaiterStorage.CountOf(Cookie)}");
    }

    private void Ledger()
    {
        if (!GamePrefs.UsesFile(GamePrefs.Slot))
        {
            Report("no save slot");
            return;
        }

        var path = GamePrefs.FileOf(GamePrefs.Slot) + ".ccf.json";
        Report(File.Exists(path) ? $"LEDGER {File.ReadAllText(path).Replace(Environment.NewLine, " ")}" : "LEDGER none");
    }

    private bool Expect(bool condition, string description)
    {
        Report($"{(condition ? "PASS" : "FAIL")} {description}");
        return condition;
    }

    private void Report(string line)
    {
        Logger.LogInfo(line);
        File.AppendAllText(Path.Combine(folder, ResultFile), $"{DateTime.Now:HH:mm:ss} {line}{Environment.NewLine}");
    }
}
