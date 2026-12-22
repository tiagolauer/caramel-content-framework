# Caramel Content Framework

Add new content to [Caramel Creek](https://store.steampowered.com/app/3672660) with JSON and PNG files, no code required. Mods that need logic get a small C# API on top of the same engine.

What packs can add:

- **Items** with their own icon, name, description, stack size and category
- **Food** that the player can eat from the hotbar for energy
- **Kate's shop** listings, restocked daily like the game's own goods
- **Translations** for any text, including your items, plus new languages
- **Save guard**: uninstalling a pack never deletes the player's items, in the inventory, the basket, chests, the big shelf or the waiter's storage. They come back when the pack returns.

![Kate's shop selling the Winter Treats pack](docs/media/shop-winter-treats.png)

![Drinking a hot cocoa from the Winter Treats pack](docs/media/eat-hot-cocoa.gif)

Both pictures show Winter Treats, a pack made with nothing but JSON and PNG files.

## For players

Tested on Caramel Creek 0.4.5 (the version in the main menu), Windows, BepInEx 5.4.23.6. Back up your saves first: `%LocalAppData%\..\LocalLow\Biruk Okami\Caramel Creek\Saves`.

1. Download `CaramelContentFramework-<version>-with-BepInEx.zip` from [Releases](https://github.com/tiagolauer/caramel-content-framework/releases) and extract it into the game folder, next to `CaramelCreek.exe`. It includes [BepInEx](https://github.com/BepInEx/BepInEx) 5.4.23.6, unmodified.
   Already have BepInEx 5.4.23.6 or newer (x64)? Use `CaramelContentFramework-<version>.zip` instead, so your BepInEx is kept.
2. Start the game once.
3. Extract content packs the same way. A pack is any folder with a `ccf-pack.json` under `BepInEx/plugins`. `CozySnacks-<version>.zip` is a small example with two items; `WinterTreats-<version>.zip` adds eleven winter foods, three of them on Kate's New Year tab. `BrazilianBakery-<version>.zip` adds eight Brazilian sweets that Arti bakes and guests can order; it needs framework 0.1.5.

The same downloads are on [Nexus Mods](https://www.nexusmods.com/mods/1?game_id=11683). That page opens once Nexus approves Caramel Creek as a game; until then, use Releases.

After launching, `BepInEx/CaramelContentFramework/report.txt` lists every pack, item and problem found.

To uninstall, delete `BepInEx/plugins/CaramelContentFramework` and the pack folders. Removing a pack is safe: its items in your inventory and basket are kept aside and come back if you reinstall it. Removing the framework itself is not: the game drops items it doesn't know on the next save, so sell or drop pack items first.

If something breaks, remove your mods and try again before reporting it to the game's developer. Problems that only happen with this framework go to [Issues](https://github.com/tiagolauer/caramel-content-framework/issues).

Known limits: decor placed in the world is not covered by the save guard yet; Chinese, Japanese and Korean text won't show until a font is added; baking items appear once Kate's baking tab opens in your save, and New Year items from day 22 of winter.

## For pack authors

A pack is a folder:

```
CozySnacks/
  ccf-pack.json
  content/items.json
  i18n/pt.json
  assets/matcha_cookie.png
```

```json
{
  "items": [
    {
      "id": "matcha_cookie",
      "name": "Matcha Cookie",
      "description": "A soft green tea cookie. Select it on the hotbar and press E to eat it: +30 energy.",
      "icon": "assets/matcha_cookie.png",
      "food": { "energy": 30 },
      "shop": { "price": 14, "category": "baking" }
    }
  ]
}
```

The quickest start is the `ccf` tool from the release page, which needs no install:

```
ccf new-pack yourname.cozy-drinks
ccf validate CozyDrinks
```

`new-pack` writes a pack that already works, with one item, its icon and a translation. `validate` checks a pack without opening the game. With hot reload turned on, the game applies your JSON and PNG files as you save them.

From 0.1.4 a pack can also add desserts to the cafe. Arti bakes them to order and they go in the display case with the game's own. A dessert borrows the looks of a game dessert on the plate, so it needs one picture: its icon. The fields are under [Desserts](docs/authoring-guide.md#desserts) in the authoring guide.

[Your first pack](docs/first-pack.md) walks through all of it with pictures. The [authoring guide](docs/authoring-guide.md) lists every field. [`packs/WinterTreats`](packs/WinterTreats) is a full pack with translations and the `newYear` shop tab. [`packs/BrazilianBakery`](packs/BrazilianBakery) is a full pack of desserts.

## For C# modders

```csharp
[BepInDependency(CaramelContent.Guid)]
public sealed class MyMod : BaseUnityPlugin
{
    private void Awake()
    {
        var result = CaramelContent.Api.RegisterItem(definition);
    }
}
```

See [docs/csharp-api.md](docs/csharp-api.md).

## Documentation

- [Your first pack](docs/first-pack.md): from nothing to an item in Kate's shop
- [Authoring guide](docs/authoring-guide.md): every field, limit and error code
- [C# API](docs/csharp-api.md)
- [Architecture](docs/architecture.md) and [decision records](docs/adr)
- [Development](docs/development.md): building, testing, releasing
- [Feature map](docs/feature-map.md)

## License

MIT. Caramel Creek belongs to its developer; this project ships none of the game's files.
