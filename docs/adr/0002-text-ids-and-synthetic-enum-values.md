# 0002: Text ids in saves, synthetic enum values at runtime

Date: 2026-12-21. Status: accepted.

## Context

The game's item type is the closed enum `InventoryItemType` (about 185 values), used across hundreds of methods. Saves store items by a text id and skip ids they do not know.

## Decision

- Every framework item has the id `ccf:<pack id>/<item id>`. It is the only identity that reaches a save and must never change.
- At runtime each item also gets an enum value in `0x40000000 + (FNV-1a(id) mod 0x0FFFFFFF)`, with linear probing on collisions. These values are never saved.
- `ItemDatabase.GetItemData` and `GetItemDataById` are patched to resolve both.

## Consequences

- Every game API that takes an `InventoryItemType` accepts framework items without per-method patches.
- Pack ids work as namespaces: two packs cannot collide on item ids.
- Code that switches on specific enum values treats framework items as unknown, which is the safe default. Behaviour (food, shop) comes from explicit adapters.
- Renaming a pack or item id loses that item in existing saves (it becomes an orphan held by the save guard). The authoring guide says so.
