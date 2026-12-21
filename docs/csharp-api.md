# C# API

For BepInEx plugins that need logic. The API registers content into the same registry that JSON packs use, so items from code get the same save guard, shop and food behaviour.

## Setup

Reference `CaramelContentFramework.dll` and `CaramelContentFramework.Core.dll` (from `BepInEx/plugins/CaramelContentFramework`, with `Private=false`) and declare the dependency so your plugin loads after the framework:

```csharp
[BepInPlugin("you.mymod", "My Mod", "1.0.0")]
[BepInDependency(CaramelContent.Guid)]
public sealed class MyMod : BaseUnityPlugin
```

`CaramelContent.Api` throws with an explanation if it is used before the framework is ready. `CaramelContent.IsReady` checks without throwing.

## Registering an item

```csharp
var id = ContentId.Create("you.mymod", "lucky_bean");
if (id.IsFailure)
{
    Logger.LogError(id.Error);
    return;
}

var definition = new ItemDefinition(
    id.Value,
    "Lucky Bean",
    "Shiny. Probably lucky.",
    Path.Combine(Path.GetDirectoryName(Info.Location)!, "lucky_bean.png"),
    MaxStack: 20,
    ItemCategoryKind.Resources,
    Food: null,
    Shop: new ShopComponent(Price: 50, DailyStock: 3, LotSize: 1, ShopCategoryKind.Other));

var registered = CaramelContent.Api.RegisterItem(definition);
if (registered.IsSuccess)
{
    InventoryItemType type = registered.Value;
}
```

Register in `Awake`. Every call returns a `Result`; failures are also written to the log with the reason.

The returned `InventoryItemType` is valid for this session only and is not stored in saves. Saves use the text id, so never persist the number.

## Other calls

| Member | Use |
|---|---|
| `TryGetItemType(globalId, out type)` | Find the runtime type of any framework item, from code or JSON. |
| `IsFrameworkItem(type)` | Tell framework items from the game's. |
| `AddTranslations(ownerId, languageCode, entries)` | Add English-to-language pairs at runtime. |
| `LoadedPackIds` | Ids of JSON packs that loaded. |
| `FrameworkVersion` | The running framework version. |

## Stability

The API follows semantic versioning from 1.0.0. Until then, minor versions may change it; the changelog says how.
