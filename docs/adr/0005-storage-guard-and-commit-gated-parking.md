# 0005: Keep storage entries in place, park only at a commit

Date: 2026-12-21. Status: accepted. Amends ADR 0003.

## Context

Chests, the big shelf and the waiter's storage keep their contents as text in the save (`Chest.v1`, `Shelf.v1`, `Waiter.v1`), one `slot|id|quantity` entry per stack. The game drops unknown ids only when it rewrites that text after a change.

`GamePrefs` keeps changes in memory and writes only what `CommitNow` copies. Leaving a game without a commit discards them. ADR 0003 parked inventory items at load, before any commit, so a player who removed a pack and left without saving had the items both in the save file and in the ledger.

## Decision

- Each storage's private `Write` gets a prefix that keeps the text in memory and a postfix that puts entries of missing packs back into the new text, same chest and slot, and updates the storage's `cachedRaw`.
- An entry whose slot was taken, whose chest is gone, or a chest label that was replaced, is held in memory instead.
- Items held in memory, from the inventory on load or from storage, move to the ledger only at `BeforeCommit`. Inventory items wait until their ids are gone from the inventory in memory. Every load clears what is held, because the game reloads the save from disk.
- Each storage is its own adapter, so a game update that breaks one leaves the others working.
- The food and dessert fridges are not patched: they only accept the game's ingredients and desserts.

## Alternatives

- Move storage items to the ledger on load, like the inventory: they would leave the chest the player put them in, and come back in the inventory.
- Keep the entries in the save forever and never park: a taken slot would have two entries, and the game keeps the last one, which can be the player's own item.
- Park after the save is written: a crash between the two writes would lose items. Writing the ledger first can only duplicate them, which is the safer failure.

## Consequences

- Removing a pack is lossless for chests, chest labels, the big shelf and the waiter's storage, and items return where they were.
- Leaving without saving no longer duplicates items.
- If the game's save write fails for good after the ledger was written, the next load with the pack can show those items twice.
- Not covered: decor placed in the world, kitchen and cafe stations, and anything else that stores item ids outside these keys.
