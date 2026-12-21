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

    private string folder = string.Empty;
    private float nextPoll;
    private bool busy;

    private void Awake()
    {
        folder = Path.Combine(Paths.BepInExRootPath, FolderName);
        Directory.CreateDirectory(folder);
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
            default:
                Report($"unknown command '{command}'; use check, grant, count, eat, commit, lang <code>, state");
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
