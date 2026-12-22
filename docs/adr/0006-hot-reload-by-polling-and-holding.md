# 0006: Hot reload polls the pack folders and holds packs with errors

Date: 2026-12-21. Status: accepted.

## Context

Authors had to restart the game to see every change, about a minute each time. The goal is that saving a JSON or PNG file shows in the running game, without making the game less safe for players.

Three facts about the game shape the design:

- The game keeps references to the objects the framework hands out (`InventoryItemData`, `ShopGood`, sprites). Swapping one for a new object leaves the old one on screen.
- Kate's shop builds its list of goods and its cards once per session.
- An item that sits in an inventory or a chest cannot be unregistered while the game runs without the game dropping it.

## Decision

- **Polling, not `FileSystemWatcher`.** One scan a second of file sizes and write times. No threads, no duplicate events from editors that save in several steps, and the same behaviour under Proton. A change is applied when two scans in a row agree.
- **Reload everything, apply the difference.** The normal loader runs again and a planner compares its result with the registry. There is no second code path that reads single files.
- **Apply or hold, per pack.** A pack without errors is applied. A pack with any error keeps its last good version, items and texts, until the files are fixed. A half-typed file never reaches the game.
- **Update in place.** Changed items keep their runtime type value and the objects the game already holds are edited, not replaced. Icons are decoded into the texture the game is already drawing. To allow that, textures stay readable while hot reload is on.
- **Additions yes, removals no.** New items and new packs are registered at once. Removed items, removed packs and new languages wait for a restart.
- **Off by default**, behind `Dev.HotReload`.

## Consequences

- With hot reload off nothing runs: the component that polls is not even added.
- The shop step reads three private members of `ShopWindow` (`goods`, `productCards`, `OnGoodClicked`). A game update can break it; then listings added while the game runs show after the save is loaded again, and everything else keeps working.
- Kate's goods are now the same `ShopGood` objects on every call, where they used to be new ones. Nothing in the game changes them today.
- Textures use more memory while hot reload is on, because they stay readable.
- An item whose pack file loses it stays sold and usable until the restart. The log says so.
