# 0003: Save guard ledger next to each save slot

Date: 2026-12-21. Status: accepted.

## Context

When a pack is uninstalled, the game drops its items from the inventory on load and the next save makes the loss permanent. Players remove mods all the time; losing progress would make packs risky to try.

## Decision

- Before the inventory is applied, framework items whose pack is missing are moved to `slotN.sav.ccf.json` (parked). The vanilla save is never given an id it cannot resolve.
- Parked items whose pack is installed again are put back into the inventory and kept in the ledger as pending.
- Pending entries are removed only after a commit (`GamePrefs.BeforeCommit`) is followed by a successful `GamePrefs.Write` of the same slot and the written inventory is read back: an entry goes only if its item is in that data or the player has none of it left. A commit alone is not trusted.
- After restoring, the guard asks the inventory to save itself, because the game only saves an inventory that changed.
- Game items are never touched. An unreadable ledger is renamed aside and never overwritten.

## Alternatives

- Keep the items in the vanilla save under their ids: the game drops them anyway.
- Remove from the ledger as soon as items are restored: a crash before the next save would lose them.

## Consequences

- Uninstalling and reinstalling a pack is lossless for the inventory and basket.
- Chests, fridges and shelves are not covered in 0.1.0. Covered since ADR 0005.
- A crash between the game's write and the ledger rewrite can restore those items twice. The window is a single file operation.

## Amended by ADR 0005

In 0.1.0 items were parked in the ledger as soon as the save was loaded. Leaving without a commit kept them in the save file too, so reinstalling the pack gave them twice. ADR 0005 parks them only at a commit.
