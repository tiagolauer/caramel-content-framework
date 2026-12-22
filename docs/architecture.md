# Architecture

## Layers

```
content packs (JSON, PNG)      C# mods
          \                    /
     Core (netstandard2.1, no Unity, no Harmony)
       Json -> Packs -> Content sections -> Loading -> Registry
       Localization catalog, Save guard ledger, Diagnostics
       Authoring (new pack), Reloading (what changed, what to apply)
                     |
     Plugin (BepInEx 5)
       Runtime: sprites, InventoryItemData, food specs, shop goods, hot reload
       Adapters (one per game system, each its own Harmony instance)
       SaveGuard: ledger file per save slot
                     |
               Caramel Creek
```

**Core** holds every rule that can be decided without the game: parsing with line and column, validation, version ranges, dependency order, ids, synthetic type allocation and save reconciliation. It has 114 unit tests and runs in CI. The `ccf` tool for authors uses it, so `ccf validate` gives the exact errors the game would give and `ccf new-pack` writes packs with the same code that reads them.

**Adapters** are the only code that touches the game. Each one patches a few methods with Harmony. If any of its patches fails (for example after a game update renamed a method), that adapter undoes its own patches, the report marks it disabled with the reason, and the other adapters keep working.

| Adapter | Game methods | Purpose |
|---|---|---|
| Items | `ItemDatabase.GetItemData`, `GetItemDataById` (prefix) | Resolve framework items by type and by id |
| Food | `MarketItems.PoolFood` x2 (postfix), `MarketFood.Picture` (prefix) | Edible items, energy, held picture |
| Kate's shop | `KateShopUI.BuildGoods` (postfix) | Shop listings |
| Localization | `Loc.Activate` (postfix), `Loc.TranslateOnly` (prefix); every method of `Loc` and `SettingsPageUI` that reads `Loc.Languages` (transpiler) | Translations and new languages |
| Save guard | `InventoryManagerNew.ApplySaveEntries` (prefix), `InventoryManagerNew.LateUpdate`, `GamePrefs.Write`, `GamePrefs.WipeSlot` (postfix), `GamePrefs.BeforeCommit` | Keep items of missing packs |
| Save guard: chests, big shelf, waiter's storage | `ChestStorage.Write`, `ShelfStorage.Write`, `WaiterStorage.Write` (prefix and postfix), each its own adapter | Keep items of missing packs in storage |

`Loc.Languages` is `static readonly`, and Mono ignores writes to it through reflection, so new languages are added by rewriting the places that read the field: each `ldsfld Loc.Languages` becomes a call that returns the extended list. If that rewrite fails, only new languages are lost; translations keep working.

## Session reset

When a game starts or loads, the game's `SessionReset` destroys every `DontDestroyOnLoad` root that lacks its `KeepAcrossSessions` component. That includes `BepInEx_Manager`, the object every BepInEx plugin lives on, so any plugin with `Update` or coroutines would stop. The framework adds `KeepAcrossSessions` to that root at startup, which keeps all plugins alive. Harmony patches are static and never depended on it.

## Item identity

The game identifies items with the closed enum `InventoryItemType`, but saves store a text id. Framework items get:

- a **text id** `ccf:<pack>/<item>`, stable forever, the only thing saved;
- a **synthetic enum value** in `0x40000000..0x4FFFFFFE`, derived from a hash of the text id, used only at runtime and never saved.

Every game API that takes an `InventoryItemType` works with framework items because `GetItemData` resolves them.

## Save guard

When the game loads a save with a `ccf:` item from a pack that is not installed, it drops the item, and the next save makes that permanent. The guard sits around those two moments.

The game keeps every save change in memory and writes to disk only what a commit (`GamePrefs.CommitNow`) copies. Leaving a game without a commit throws the changes away. The guard follows the same rule: nothing an item leaves behind is trusted until a commit carries it.

### Inventory and basket

1. On load, framework items whose pack is missing are taken out of the inventory and held in memory.
2. At the next commit (`BeforeCommit`), held items whose ids are gone from the inventory in memory move to the ledger file `slotN.sav.ccf.json` as **parked**. Items still in that inventory stay held and the inventory is asked to save itself. If the player leaves without a commit, the file still has the items and nothing is parked.
3. Parked items whose pack is back are added to the inventory and kept in the ledger as **pending**. The inventory is marked for saving on its first `LateUpdate` after the load, because the game only saves an inventory that changed.
4. After a commit and a successful `GamePrefs.Write` of that slot, the guard reads the inventory that was written. A pending item leaves the ledger only if it is in that data, or if the player no longer has any of it.

### Chests, the big shelf and the waiter's storage

These keep their contents as text under `Chest.v1`, `Shelf.v1` and `Waiter.v1`, one `slot|id|quantity` entry per stack. The game only drops unknown ids when it rewrites that text, so the guard patches each storage's `Write`:

1. Before `Write`, the text in memory is kept.
2. After `Write`, entries of missing packs from that text go back into the new text, in the same chest and slot. When the pack returns, the game loads them where they were. The storage's `cachedRaw` is updated too, so the game does not reload it.
3. If the slot now holds something else, the chest is gone, or the chest has a new label, the entry is held in memory and parked at the next commit, like the inventory. It comes back to the inventory when the pack returns.

The food and dessert fridges only accept the game's own ingredients and desserts, so pack items never reach them.

A second load in the same session does not restore pending items again. Ledgers that cannot be read are renamed aside, never overwritten. Wiping a slot deletes its ledger.

Verified in the game on 2026-12-21, with the dev harness on a test save:

- Removing the pack and returning to the menu without a commit, then loading again: every item still in its chest, shelf and waiter slot, nothing in the ledger.
- Removing the pack, filling the chest slot, the chest label, the shelf slot and the waiter slot those items used, and committing: 12 cookies and 7 jars parked, none left in the save; with the pack back, all 12 and 7 in the inventory, the ledger gone after the next commit.
- Removing the pack and using only other slots: the save kept the pack items in their slots; with the pack back, each one was where it had been.

Remaining risk: the ledger is written right before the game writes the save. If that write then fails for good, the next load with the pack can show those items twice.

## Hot reload

Off by default; `HotReload = true` under `[Dev]` turns it on for pack authors. See [ADR 0006](adr/0006-hot-reload-by-polling-and-holding.md).

1. Once a second, `PackFolderScanner` takes the size and write time of every file of every pack. `ReloadGate` lets a change through only after two scans in a row agree, so a file is never read while the editor is still writing it.
2. The whole load runs again with the normal `PackLoader`. `ReloadPlanner` compares the result with the registry: items of packs without errors are **added** or **changed**; a pack with an error is **held**, and nothing of it is touched.
3. Changed items keep their runtime type value (`ContentRegistry.Replace`). The objects the game already holds are updated in place, never replaced: the `InventoryItemData`, the `ShopGood` of Kate's shop and the texture behind each icon. That is why open windows follow without being rebuilt.
4. Kate's shop builds its shelf once per session, so `KateShopRefresher` adds a card for each new listing to a shelf that was already built. It reaches three private members of the game's `ShopWindow`; if a game update changes them, only this step is skipped, with a warning.
5. The result goes to the log, to `report.txt` and to a notice in the game.

Removed items and packs stay registered until the game restarts, because an item that is in an inventory cannot leave safely while the game runs. New languages need a restart too.

## Extending

A new content type (decor, recipes, NPC lines) needs:

1. an `IContentSection` in Core that reads its JSON and validates it;
2. a model added to `PackContent` and the registry;
3. one adapter in the plugin.

Nothing else in the loader changes. Existing packs keep working because unknown sections are warnings, not errors.
