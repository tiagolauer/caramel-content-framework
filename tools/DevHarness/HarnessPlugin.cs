using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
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
    private const int EnergyLeftBeforeEating = 1;
    private const string NotSet = "-";
    private const int TestSlot = 3;
    private const string AchievementsVerb = "achievements";
    private const string CompleteHoldMethod = "CompleteHold";
    private const int LayoutFrames = 3;
    private const float SkipTimeoutSeconds = 60f;
    private const string ShotsFolderName = "shots";
    private const float DefaultRecordSeconds = 5f;
    private const int RecordFramesPerSecond = 12;
    private const int RecordJpegQuality = 92;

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
    private const int KateNewYear = 6;
    private const int IconSize = 32;
    private const string WinterPack = "tiagolauer.wintertreats";
    private const string WinterPrefix = "ccf:tiagolauer.wintertreats/";
    private const string HotCocoaPortuguese = "Chocolate Quente";

    private static readonly WinterTreat[] WinterTreats =
    {
        new("hot_cocoa", 18, 40, KateOther),
        new("spiced_cider", 16, 35, KateOther),
        new("peppermint_bark", 9, 20, KateOther),
        new("sugar_cookie_star", 11, 25, KateOther),
        new("snowball_truffle", 14, 30, KateOther),
        new("panettone_slice", 20, 45, KateOther),
        new("rabanada", 20, 45, KateOther),
        new("cinnamon_star_bread", 23, 50, KateOther),
        new("midnight_grapes", 32, 60, KateNewYear),
        new("lentil_stew", 38, 70, KateNewYear),
        new("countdown_cake", 45, 80, KateNewYear)
    };

    private sealed class WinterTreat
    {
        public WinterTreat(string name, int price, int energy, int kateCategory)
        {
            Name = name;
            Price = price;
            Energy = energy;
            KateCategory = kateCategory;
        }

        public string Name { get; }

        public int Price { get; }

        public int Energy { get; }

        public int KateCategory { get; }

        public string Id => WinterPrefix + Name;
    }

    private string folder = string.Empty;
    private float nextPoll;
    private bool busy;

    private void Awake()
    {
        folder = Path.Combine(Paths.BepInExRootPath, FolderName);
        Directory.CreateDirectory(folder);
        Application.runInBackground = true;
        AchievementGuard.Install();
        Report($"harness ready; achievement guard on={AchievementGuard.IsOn}; write a command to {Path.Combine(folder, CommandFile)}");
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
        if (!AchievementGuard.IsOn && !command.StartsWith(AchievementsVerb, StringComparison.OrdinalIgnoreCase))
        {
            Report("REFUSED the achievement guard is off, so no command is run: a test could unlock Steam achievements");
            return;
        }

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
                yield return Eat(parts.Length > 1 ? parts[1] : Cookie);
                break;
            case "winter":
                RunWinterChecks();
                break;
            case "wgrant":
                GrantWinterTreats();
                break;
            case "newyear":
                ForceNewYear(parts.Length > 1 ? parts[1].ToLowerInvariant() : "auto");
                break;
            case "probe":
                Probe(parts.Length > 1 ? parts[1] : Cookie);
                break;
            case "skip":
                yield return SkipCutscene();
                break;
            case "shot":
                yield return Shot(parts.Length > 1 ? parts[1] : "shot");
                break;
            case "record":
                StartCoroutine(Record(
                    parts.Length > 1 ? parts[1] : "clip",
                    parts.Length > 2 && float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) ? seconds : DefaultRecordSeconds));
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
                yield return OpenShop(
                    parts.Length > 1 && int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var category) ? category : null,
                    parts.Length > 2 && float.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out var scroll) ? scroll : null);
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
            case "new":
                Expect(GameSession.StartGame(TestSlot, true), $"a new game started in slot {TestSlot}");
                break;
            case "dessert":
                DessertChecks.Run(parts.Skip(1).ToArray(), Expect, Report);
                break;
            case AchievementsVerb:
                AchievementFacts.Report(Report);
                Report($"ACH guard on={AchievementGuard.IsOn} probe={AchievementGuard.Probe()} refused={AchievementGuard.Refused}");
                break;
            default:
                Report($"unknown command '{command}'; use check, grant, count, eat [id], commit, lang <code>, state, shop, stash, storages, touch, clash, ledger, clear, load <slot>, menu, winter, wgrant, newyear on|off|auto");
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
        Expect(goods.Count(good => good.id == Cookie || good.id == Jar) == 2, "no duplicated listings");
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

    private IEnumerator Eat(string id)
    {
        var inventory = InventoryManagerNew.Instance;
        var energy = PlayerEnergy.Instance;
        if (!Expect(inventory != null && inventory.IsLoaded && energy != null, "a save is loaded with a player"))
        {
            yield break;
        }

        if (!Expect(CaramelContent.Api.TryGetItemType(id, out var foodType), $"{id} has a runtime type"))
        {
            yield break;
        }

        var slot = inventory!.items.FindIndex(entry => entry.itemData != null && entry.itemData.itemType == foodType);
        if (!Expect(slot >= 0, $"{id} is in the inventory"))
        {
            yield break;
        }

        if (slot >= InventoryManagerNew.HotbarSlotCount)
        {
            var hotbarSlot = InventoryManagerNew.HotbarSlotCount - 1;
            inventory.MoveOrMerge(slot, hotbarSlot);
            slot = hotbarSlot;
            Expect(inventory.items[slot].itemData != null && inventory.items[slot].itemData.itemType == foodType, $"{id} moved to hotbar slot {slot}");
        }

        var pausedCutscene = CutsceneState.IsActive;
        if (pausedCutscene)
        {
            CutsceneState.End();
            Report("cutscene flag lifted for the test; it comes back after eating");
        }

        var expected = MarketItems.EnergyOf(foodType);
        energy!.UseEnergy(Math.Max(0, energy.CurrentEnergy - EnergyLeftBeforeEating));
        inventory.SetSelectedIndex(slot);
        yield return null;
        var amountBefore = inventory.GetAmount(foodType);
        var energyBefore = energy.CurrentEnergy;
        if (!Expect(MarketFood.Held == foodType, $"{id} is held"))
        {
            Report($"HANDS selected={MarketFood.SelectedType()} cutscene={CutsceneState.IsActive} tool={(ToolManager.Instance != null ? ToolManager.Instance.CurrentTool.ToString() : "-")} busy={PlayerHands.IsBusy} drinking={PlayerDrinking.IsDrinking} mayHold={MarketFood.HandsMayHold()}");
        }

        Expect(MarketFood.TryEat(), "eating started");
        var deadline = Time.unscaledTime + EatTimeoutSeconds;
        while (MarketFood.Eating && Time.unscaledTime < deadline)
        {
            yield return null;
        }

        Expect(!MarketFood.Eating, "eating finished");
        Expect(inventory.GetAmount(foodType) == amountBefore - 1, $"one {id} was eaten");
        Expect(energy.CurrentEnergy - energyBefore == expected, $"energy +{expected} (from {energyBefore} to {energy.CurrentEnergy})");
        if (pausedCutscene)
        {
            CutsceneState.Begin();
        }
    }

    private void RunWinterChecks()
    {
        var api = CaramelContent.Api;
        Expect(api.LoadedPackIds.Contains(WinterPack), $"pack {WinterPack} is loaded");
        var database = ItemDatabase.Instance;
        if (!Expect(database != null, "ItemDatabase exists"))
        {
            return;
        }

        var goods = KateShopUI.BuildGoods(null, null, false);
        foreach (var treat in WinterTreats)
        {
            var resolved = api.TryGetItemType(treat.Id, out var type);
            var data = resolved ? database!.GetItemData(type) : null;
            var good = goods.FirstOrDefault(candidate => candidate.id == treat.Id);
            Expect(
                data != null && data.icon != null && data.icon.texture.width == IconSize && data.icon.texture.height == IconSize,
                $"{treat.Name}: item data with a {IconSize} px icon");
            Expect(
                good != null && good.unitPrice == treat.Price && good.category == treat.KateCategory && good.itemType == type,
                $"{treat.Name}: Kate sells it for {treat.Price}g in category {treat.KateCategory} (got {good?.unitPrice}g, {good?.category})");
            Expect(
                resolved && MarketItems.IsFood(type) && MarketItems.EnergyOf(type) == treat.Energy,
                $"{treat.Name}: food with {treat.Energy} energy (got {(resolved ? MarketItems.EnergyOf(type) : 0)})");
        }

        Expect(goods.Count(good => good.id.StartsWith(WinterPrefix, StringComparison.Ordinal)) == WinterTreats.Length, "no duplicated winter listings");
        var stocked = KateShopUI.BuildGoods(null, null, true);
        Expect(stocked.All(good => !good.id.StartsWith(WinterPrefix, StringComparison.Ordinal)), "stocked-only list leaves the winter treats out");
        Report($"NEWYEAR onSale={NewYearShelf.OnSale} force={NewYearShelf.ForceOpen?.ToString() ?? "auto"}");

        var original = Loc.Language;
        Loc.SetLanguage("pt");
        var cocoa = api.TryGetItemType(WinterTreats[0].Id, out var cocoaType) ? database!.GetItemData(cocoaType) : null;
        Expect(cocoa != null && cocoa.DisplayName == HotCocoaPortuguese, $"Portuguese name is '{HotCocoaPortuguese}' (got '{cocoa?.DisplayName}')");
        Loc.SetLanguage(original);
    }

    private void GrantWinterTreats()
    {
        var inventory = InventoryManagerNew.Instance;
        if (!Expect(inventory != null && inventory.IsLoaded, "a save is loaded"))
        {
            return;
        }

        foreach (var treat in WinterTreats)
        {
            Expect(CaramelContent.Api.TryGetItemType(treat.Id, out var type) && inventory!.AddItem(type, 1), $"added 1 {treat.Name}");
        }
    }

    private void Probe(string id)
    {
        var database = ItemDatabase.Instance;
        var data = database != null ? database.GetItemDataById(id) : null;
        if (data == null || !CaramelContent.Api.TryGetItemType(id, out var type))
        {
            Report($"PROBE {id} is not known to the game");
            return;
        }

        var good = KateShopUI.BuildGoods(null, null, false).FirstOrDefault(candidate => candidate.id == id);
        var price = good != null ? $"{good.unitPrice}g x{good.dailyStock}" : NotSet;
        var energy = MarketItems.IsFood(type) ? MarketItems.EnergyOf(type).ToString(CultureInfo.InvariantCulture) : NotSet;
        var icon = data.icon;
        var size = icon != null ? $"{icon.texture.width}x{icon.texture.height}" : NotSet;
        var centre = icon != null && icon.texture.isReadable
            ? ColorUtility.ToHtmlStringRGBA(icon.texture.GetPixel(icon.texture.width / 2, icon.texture.height / 2))
            : NotSet;
        Report($"PROBE {id} name=\"{data.itemName}\" shown=\"{data.DisplayName}\" stack={data.maxStack} shop={price} energy={energy} icon={size} centre={centre}");
    }

    private IEnumerator SkipCutscene()
    {
        var button = CutsceneSkipButtonUI.Instance;
        var complete = typeof(CutsceneSkipButtonUI).GetMethod(CompleteHoldMethod, BindingFlags.Instance | BindingFlags.NonPublic);
        if (button == null || complete == null || !button.IsShown)
        {
            Report($"SKIP nothing to skip (button={(button != null)}, method={(complete != null)})");
            yield break;
        }

        complete.Invoke(button, null);
        Report("SKIP asked, as if the skip button had been held");
        var deadline = Time.realtimeSinceStartup + SkipTimeoutSeconds;
        while (IntroCutscene.IsRunning && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }

        Report(IntroCutscene.IsRunning ? $"SKIP the intro is still running after {SkipTimeoutSeconds} s" : "SKIP done: the intro has ended");
    }

    private IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        var path = Path.Combine(ShotsDirectory(), name + ".png");
        var texture = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Report($"SHOT {path} {texture.width}x{texture.height}");
        Destroy(texture);
    }

    private IEnumerator Record(string name, float seconds)
    {
        var directory = Path.Combine(ShotsDirectory(), name);
        Directory.CreateDirectory(directory);
        var end = Time.unscaledTime + seconds;
        var next = Time.unscaledTime;
        var frames = 0;
        Report($"RECORDING {name} for {seconds.ToString(CultureInfo.InvariantCulture)}s at {RecordFramesPerSecond} fps");
        while (Time.unscaledTime < end)
        {
            yield return new WaitForEndOfFrame();
            if (Time.unscaledTime < next)
            {
                continue;
            }

            next += 1f / RecordFramesPerSecond;
            var texture = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory, $"{frames:D4}.jpg"), texture.EncodeToJPG(RecordJpegQuality));
            Destroy(texture);
            frames++;
        }

        Report($"RECORDED {frames} frames in {directory}");
    }

    private string ShotsDirectory()
    {
        var directory = Path.Combine(folder, ShotsFolderName);
        Directory.CreateDirectory(directory);
        return directory;
    }

    private void ForceNewYear(string mode)
    {
        NewYearShelf.ForceOpen = mode switch
        {
            "on" => true,
            "off" => false,
            _ => null
        };
        Report($"NEWYEAR onSale={NewYearShelf.OnSale} force={NewYearShelf.ForceOpen?.ToString() ?? "auto"}");
    }

    private void SetLanguage(string code)
    {
        Loc.SetLanguage(code);
        var cookieName = CaramelContent.Api.TryGetItemType(Cookie, out var cookieType) && ItemDatabase.Instance != null
            ? ItemDatabase.Instance.GetItemData(cookieType)?.DisplayName ?? "-"
            : "-";
        Report($"language is now {Loc.Language}; languages: {string.Join(", ", Loc.Languages.Select(language => language.code))}; cookie: {cookieName}");
    }

    private IEnumerator OpenShop(int? category, float? scroll)
    {
        var shop = KateShopUI.Instance;
        if (!Expect(shop != null, "Kate's shop window exists in this scene"))
        {
            yield break;
        }

        shop!.Open();
        if (category is null)
        {
            Report("Kate's shop opened");
            yield break;
        }

        shop.OpenCategory(category.Value);
        Report($"Kate's shop opened on category {category.Value}");
        if (scroll is null)
        {
            yield break;
        }

        for (var frame = 0; frame < LayoutFrames; frame++)
        {
            yield return null;
        }

        if (shop.shelfScroll == null)
        {
            Report("the shop list cannot be scrolled from here");
            yield break;
        }

        var list = shop.shelfScroll;
        var furthest = list.Content != null ? Mathf.Max(0f, list.Content.rect.height - list.ViewportHeight) : 0f;
        var offset = Mathf.Clamp(scroll.Value, 0f, furthest);
        list.ScrollToOffset(offset);
        Report($"shop list scrolled {offset.ToString(CultureInfo.InvariantCulture)} px down (the list allows {furthest.ToString(CultureInfo.InvariantCulture)})");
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
