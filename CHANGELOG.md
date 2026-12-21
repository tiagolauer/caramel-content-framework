# Changelog

## Unreleased

- Dev harness: `shot` and `record` commands save screenshots and frame sequences of the running game, for the pictures and clips on the mod pages.
- The README shows the Winter Treats pack in game and links to the Nexus Mods page.

## 0.1.2 (2026-12-21)

- New shop category `newYear`: the item goes on Kate's New Year tab, which the game opens on day 22 of winter. Packs that use it need `"framework": "^0.1.2"`.
- Dev harness: `winter`, `wgrant` and `newyear on|off|auto` commands; `eat` takes an item id, moves the item to the hotbar if needed and drains energy first, so the gain is measured without hitting the cap.

## 0.1.1 (2026-12-21)

- New download that includes BepInEx 5.4.23.6, so players install everything with one zip.
- Save guard for chests (including their labels), the big shelf and the waiter's storage. Pack items stay in their slot while the pack is missing and show up there when it returns; if the slot was used meanwhile, they return to the inventory.
- Fixed: removing a pack and leaving the game without saving could, after reinstalling it, give the player those items twice. Items are now set aside only when the game really saves.
- Dev harness: `load`, `menu`, `stash`, `storages`, `touch`, `clash`, `clear` and `ledger` commands, and the game keeps running when its window is not focused.

## 0.1.0 (2026-12-21)

First version.

- Content packs: manifest, dependencies with version ranges, load order, duplicate and cycle detection.
- Items with icon, name, description, stack size and category.
- Food: eat from the hotbar for energy, optional held picture.
- Kate's shop listings with daily stock and lot size.
- Translations for any English text, English overrides and new languages.
- Save guard for the inventory and basket.
- C# API: register items, find their types, add translations.
- Diagnostics with file, line, column, JSON path and field suggestions; report file.
- Pack validator CLI.

Found while testing in a save, fixed before release:

- The game destroyed `BepInEx_Manager` when a game started, stopping every plugin's `Update`. The framework now keeps it alive.
- New languages did not reach the game, because `Loc.Languages` cannot be replaced at runtime, and that failure turned off all translations. Languages are now added by rewriting the code that reads the list, and a failure there no longer affects translations.
- The save guard now releases returned items only after reading them back from the written save, and asks the inventory to save itself after returning them.
