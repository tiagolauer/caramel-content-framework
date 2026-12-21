# Caramel Content Framework

Add new content to [Caramel Creek](https://store.steampowered.com/app/3672660) with JSON and PNG files, no code required. Mods that need logic get a small C# API on top of the same engine.

Version 0.1.0 adds:

- **Items** with their own icon, name, description, stack size and category
- **Food** that the player can eat from the hotbar for energy
- **Kate's shop** listings, restocked daily like the game's own goods
- **Translations** for any text, including your items, plus new languages
- **Save guard**: uninstalling a pack never deletes the player's items. They are set aside and come back when the pack returns.

## For players

1. Install [BepInEx 5.4.23.6 or newer](https://github.com/BepInEx/BepInEx/releases) (x64) into the game folder and run the game once.
2. Download `CaramelContentFramework-<version>.zip` from [Releases](https://github.com/tiagolauer/caramel-content-framework/releases) and extract it into the game folder.
3. Extract content packs the same way. A pack is any folder with a `ccf-pack.json` under `BepInEx/plugins`. `CozySnacks-<version>.zip` is a small example with two items.

After launching, `BepInEx/CaramelContentFramework/report.txt` lists every pack, item and problem found.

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

Start from [`examples/CozySnacks`](examples/CozySnacks) and read the [authoring guide](docs/authoring-guide.md). Check a pack without opening the game:

```
dotnet run --project tools/PackValidator -- path/to/your/packs
```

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

- [Authoring guide](docs/authoring-guide.md): every field, limit and error code
- [C# API](docs/csharp-api.md)
- [Architecture](docs/architecture.md) and [decision records](docs/adr)
- [Development](docs/development.md): building, testing, releasing
- [Feature map](docs/feature-map.md)

## License

MIT. Caramel Creek belongs to its developer; this project ships none of the game's files.
