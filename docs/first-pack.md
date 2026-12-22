# Your first pack

From nothing to your own item on Kate's shelf. No programming, about ten minutes.

You need Caramel Creek with the framework installed (see [For players](../README.md#for-players)), a text editor and any program that saves PNG pictures.

## 1. Get `ccf`

`ccf` is a small command-line tool for pack authors. Download `ccf-<version>-win-x64.zip` from [Releases](https://github.com/tiagolauer/caramel-content-framework/releases) and extract `ccf.exe` anywhere you like. There is nothing to install.

## 2. Create the pack

Open `<game>\BepInEx\plugins` in File Explorer, type `cmd` in the address bar and press Enter. A terminal opens in that folder. Run:

```
ccf new-pack yourname.cozy-drinks
```

If `ccf.exe` is in another folder, write its full path in quotes: `"C:\Tools\ccf.exe" new-pack yourname.cozy-drinks`.

`yourname.cozy-drinks` is the id of the pack: your name, a dot, the name of the pack, all lowercase. Saves remember items by this id, so choose it once and never change it after you share the pack. To pick the display name and the author yourself, add `--name "Cozy Drinks" --author "Your Name"`.

You get a pack that already works:

```
CozyDrinks/
  ccf-pack.json              id, name, version and author of the pack
  content/items.json         the items
  assets/caramel_candy.png   the icon, 32x32 pixels
  i18n/pt.json               the same texts in Portuguese
```

## 3. See it in the game

Start the game, load a save and open Kate's shop. Under **Other** there is a Caramel Candy for 5 coins. Buy one, select it on the hotbar and press E to eat it.

![Kate's shop with the Caramel Candy from the new pack](media/first-pack-shop.png)

## 4. Turn on hot reload

Close the game. Open `BepInEx\config\com.tiagolauer.caramelcontentframework.cfg` in a text editor and change this line under `[Dev]`:

```
HotReload = true
```

From now on the game applies your files a second or two after you save them, and a notice at the top of the screen tells you so.

If there is no `[Dev]` section in that file, the framework is older than 0.1.3: install the latest one and start the game once.

## 5. Change the item

Start the game and load your save. Leave it running, open `CozyDrinks\content\items.json` and change the name, the price and the energy:

```json
{
  "id": "caramel_candy",
  "name": "Salted Caramel",
  "description": "A soft caramel in a paper wrapper. Select it on the hotbar and press E to eat it: +15 energy.",
  "icon": "assets/caramel_candy.png",
  "maxStack": 99,
  "food": { "energy": 15 },
  "shop": { "price": 8, "dailyStock": 10, "category": "other" }
}
```

Save the file.

![The notice the game shows after a reload](media/first-pack-notice.png)

Kate's shelf follows:

![The same card with the new name, price and energy](media/first-pack-edited.png)

A second item is one more block in the `items` list, separated from the first by a comma. It shows up the same way, with the game still open:

![A second item added while the game was running](media/first-pack-added.png)

Draw over `assets\caramel_candy.png` and save: the icon changes everywhere it is shown.

What hot reload does:

| You change | What happens |
|---|---|
| Any field of an item | Applied right away |
| A PNG icon | Applied right away |
| A text in `i18n` | Applied right away |
| A new item, or a whole new pack | Added right away |
| An item or a pack you delete | Stays in the game until you restart it |
| A new language in `languages` | Needs a restart |

A typo cannot break your game. If a file has a mistake, the pack keeps its last good version, the notice says how many errors there are, and `BepInEx\CaramelContentFramework\report.txt` shows each one with its line and column. Fix the file, save, and the pack moves on.

Hot reload is for making packs. Players do not need it, and it is off unless you turn it on.

## 6. Make it yours

- Rename `caramel_candy` to your own item id before you share the pack. Like the pack id, it must never change afterwards.
- Translations are optional. In `i18n/pt.json` the left side is the English text exactly as it is in `items.json`, the right side is the translation. Add `es.json`, `fr.json` and so on the same way.
- Everything an item can have is in the [authoring guide](authoring-guide.md).

## 7. Check and share

```
ccf validate CozyDrinks
```

It reads the pack the way the game does and lists every problem, so you can check without opening the game.

To share the pack, zip the `CozyDrinks` folder. Players extract it into `BepInEx\plugins`. Before you post it, raise `version` in `ccf-pack.json` each time you publish a change.
