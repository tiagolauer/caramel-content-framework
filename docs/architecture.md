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

**Core** holds every rule that can be decided without the game: parsing with line and column, validation, version ranges, dependency order, ids, synthetic type allocation and save reconciliation. It has 76 unit tests and runs in CI. The pack validator CLI uses it, so authors get the exact errors the game would give.

**Adapters** are the only code that touches the game. Each one patches a few methods with Harmony. If any of its patches fails (for example after a game update renamed a method), that adapter undoes its own patches, the report marks it disabled with the reason, and the other adapters keep working.

| Adapter | Game methods | Purpose |
|---|---|---|
| Items | `ItemDatabase.GetItemData`, `GetItemDataById` (prefix) | Resolve framework items by type and by id |
| Food | `MarketItems.PoolFood` x2 (postfix), `MarketFood.Picture` (prefix) | Edible items, energy, held picture |
| Kate's shop | `KateShopUI.BuildGoods` (postfix) | Shop listings |
| Localization | `Loc.Activate` (postfix), `Loc.TranslateOnly`, `Loc.Normalize` (prefix), `Loc.Languages` | Translations and new languages |
| Save guard | `InventoryManagerNew.ApplySaveEntries` (prefix), `GamePrefs.Write`, `GamePrefs.WipeSlot` (postfix), `GamePrefs.BeforeCommit` | Keep items of missing packs |

## Item identity

The game identifies items with the closed enum `InventoryItemType`, but saves store a text id. Framework items get:

- a **text id** `ccf:<pack>/<item>`, stable forever, the only thing saved;
- a **synthetic enum value** in `0x40000000..0x4FFFFFFE`, derived from a hash of the text id, used only at runtime and never saved.

Every game API that takes an `InventoryItemType` works with framework items because `GetItemData` resolves them.

## Save guard

When the game loads a save whose inventory has a `ccf:` item from a pack that is not installed, it would drop it silently. The guard runs before that:

1. Framework items whose pack is missing are moved to the ledger file `slotN.sav.ccf.json` as **parked**.
2. Parked items whose pack is back are added to the inventory and kept in the ledger as **pending**.
3. Pending items leave the ledger only after the game's commit (`BeforeCommit`) is followed by a successful `GamePrefs.Write` of that slot, the moment they are on disk in the real save.

The game writes a snapshot taken after `BeforeCommit`, so step 3 never removes an item that is not saved yet. A second load in the same session does not restore pending items again. Ledgers that cannot be read are renamed aside, never overwritten. Wiping a slot deletes its ledger.

Remaining risk: if the game crashes in the instant between writing the save and the guard rewriting its ledger, the next load restores those items once more.

## Extending

A new content type (decor, recipes, NPC lines) needs:

1. an `IContentSection` in Core that reads its JSON and validates it;
2. a model added to `PackContent` and the registry;
3. one adapter in the plugin.

Nothing else in the loader changes. Existing packs keep working because unknown sections are warnings, not errors.
