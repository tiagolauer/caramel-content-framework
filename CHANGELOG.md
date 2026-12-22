# Changelog

## 0.1.5 (2026-12-22)

- Fixed: with a pack removed and the save guard file missing or damaged (a save copied to another computer without it, for example), the game no longer knew the pack's desserts. Pieces in the bag, the boxes and Arti's orders were lost at the next save, and guests could still ask for a dessert nobody could serve. Such pieces now stay usable as a plain dessert, named after the id the pack gave it, and become the real one again when the pack comes back.
- Fixed: one dessert record the framework could not read made it set the whole save guard file aside, together with the items it was keeping for missing packs. Now only that record is skipped, with a line in the log.
- Fixed: if a game update removes the dessert a pack dessert takes its form from, pieces the player already has stay usable and look like a butter cookie.
- Dev harness: commands to run an open cafe (`dessert awake|live|guests|cup|serve|combo|staff|plates|speed`), to fill and check every place a dessert can be (`dessert furnish|fill|kept`), to open the game's dessert windows (`dessert open|scroll|season`), and `achievements`. While it is loaded, the harness refuses every achievement unlock, so tests cannot reach Steam.
## 0.1.4 (2026-12-22)

- New content type `desserts`: a pack dessert joins the cafe's own. Arti bakes it to order from the partnership level the pack sets, it goes in the display case, guests can pick it, and the player eats it for energy and an optional perk. Each dessert names a `form`, one of the game's 16 regular desserts, and takes its way of eating, its bites and its plate and hand pictures from it, so it needs one picture of its own: the icon. Packs that use it need `"framework": "^0.1.4"`. See the [authoring guide](docs/authoring-guide.md#desserts).
- Save guard for desserts: when a pack is removed, its desserts stay in the game until their pieces are gone. They keep working in the bag and the display case, but Arti stops baking them and they leave the oven and the price list. A save that was never loaded before is covered from its first save on.
- `ccf validate` checks desserts, suggests the closest `form` for a typo and counts desserts in its summary. The report and the log count them too, and the report shows each dessert's name in saves.
- Hot reload says when a change to desserts needs a restart.
- Dev harness: `dessert check|orphan|case|bag|seen|window|select|close|caseui|caseclose|resume` commands, and `new` starts a new game in the test slot.

## 0.1.3 (2026-12-21)

- New tool for pack authors, `ccf`, shipped as `ccf.exe` with nothing to install. `ccf new-pack yourname.packname` writes a pack that already works: manifest, one item sold by Kate, its icon and a Portuguese translation. `ccf validate <folder>` is the old validator.
- Hot reload for pack authors: with `HotReload = true` under `[Dev]` in the framework's config file, the game applies saved JSON and PNG files while it runs, including new items and new packs, and Kate's shop window follows. A pack with an error keeps its last good version. Removed items, removed packs and new languages still need a restart. It is off by default.
- New guide, [Your first pack](docs/first-pack.md), from nothing to an item in Kate's shop.
- Dev harness: `shot` and `record` save screenshots and frame sequences of the running game; `probe <id>` prints what the game knows about an item; `skip` ends the intro; `shop [category] [pixels]` opens a category of Kate's shop and scrolls its list.
- The README shows the Winter Treats pack in game and links to the Nexus Mods page.
- `tools/PackValidator` became `tools/Cli`.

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
