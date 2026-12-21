# Architecture

## Layers

```
content packs (JSON, PNG)      C# mods
          \                    /
     Core (netstandard2.1, no Unity, no Harmony)
       Json -> Packs -> Content sections -> Loading -> Registry
       Localization catalog, Save guard ledger, Diagnostics
                     |
     Plugin (BepInEx 5)
       Runtime: sprites, InventoryItemData, food specs, shop goods
       Adapters (one per game system, each its own Harmony instance)
       SaveGuard: ledger file per save slot
                     |
               Caramel Creek
```

**Core** holds every rule that can be decided without the game: parsing with line and column, validation, version ranges, dependency order, ids, synthetic type allocation and save reconciliation. It has 77 unit tests and runs in CI. The pack validator CLI uses it, so authors get the exact errors the game would give.

**Adapters** are the only code that touches the game. Each one patches a few methods with Harmony. If any of its patches fails (for example after a game update renamed a method), that adapter undoes its own patches, the report marks it disabled with the reason, and the other adapters keep working.

| Adapter | Game methods | Purpose |
|---|---|---|
| Items | `ItemDatabase.GetItemData`, `GetItemDataById` (prefix) | Resolve framework items by type and by id |
| Food | `MarketItems.PoolFood` x2 (postfix), `MarketFood.Picture` (prefix) | Edible items, energy, held picture |
| Kate's shop | `KateShopUI.BuildGoods` (postfix) | Shop listings |
| Localization | `Loc.Activate` (postfix), `Loc.TranslateOnly` (prefix); every method of `Loc` and `SettingsPageUI` that reads `Loc.Languages` (transpiler) | Translations and new languages |
| Save guard | `InventoryManagerNew.ApplySaveEntries` (prefix), `InventoryManagerNew.LateUpdate`, `GamePrefs.Write`, `GamePrefs.WipeSlot` (postfix), `GamePrefs.BeforeCommit` | Keep items of missing packs |

`Loc.Languages` is `static readonly`, and Mono ignores writes to it through reflection, so new languages are added by rewriting the places that read the field: each `ldsfld Loc.Languages` becomes a call that returns the extended list. If that rewrite fails, only new languages are lost; translations keep working.

## Session reset

When a game starts or loads, the game's `SessionReset` destroys every `DontDestroyOnLoad` root that lacks its `KeepAcrossSessions` component. That includes `BepInEx_Manager`, the object every BepInEx plugin lives on, so any plugin with `Update` or coroutines would stop. The framework adds `KeepAcrossSessions` to that root at startup, which keeps all plugins alive. Harmony patches are static and never depended on it.

## Item identity

The game identifies items with the closed enum `InventoryItemType`, but saves store a text id. Framework items get:

- a **text id** `ccf:<pack>/<item>`, stable forever, the only thing saved;
- a **synthetic enum value** in `0x40000000..0x4FFFFFFE`, derived from a hash of the text id, used only at runtime and never saved.

Every game API that takes an `InventoryItemType` works with framework items because `GetItemData` resolves them.

## Save guard

When the game loads a save whose inventory has a `ccf:` item from a pack that is not installed, it would drop it silently. The guard runs before that:

1. Framework items whose pack is missing are moved to the ledger file `slotN.sav.ccf.json` as **parked**.
2. Parked items whose pack is back are added to the inventory and kept in the ledger as **pending**. The inventory is marked for saving on its first `LateUpdate` after the load, because the game only saves an inventory that changed.
3. After a commit (`BeforeCommit`) and a successful `GamePrefs.Write` of that slot, the guard reads the inventory that was written. A pending item leaves the ledger only if it is in that data, or if the player no longer has any of it.

A second load in the same session does not restore pending items again. Ledgers that cannot be read are renamed aside, never overwritten. Wiping a slot deletes its ledger.

Verified in the game on 2026-12-21: 8 cookies and 4 jars parked when the pack was removed, the save written without them, returned when the pack came back, written into the save, the ledger removed, and a further load with the same counts.

Remaining risk: if the game crashes in the instant between writing the save and the guard rewriting its ledger, the next load restores those items once more.

## Extending

A new content type (decor, recipes, NPC lines) needs:

1. an `IContentSection` in Core that reads its JSON and validates it;
2. a model added to `PackContent` and the registry;
3. one adapter in the plugin.

Nothing else in the loader changes. Existing packs keep working because unknown sections are warnings, not errors.
