# Changelog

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
