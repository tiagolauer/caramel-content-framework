# Feature map: Caramel Content Framework

Update this file in the same commit whenever a content type, adapter, field, command or file changes.

## How to run

1. `dotnet build src/CaramelContentFramework -c Release -p:DeployToGame=true`
2. Copy `examples/CozySnacks` to `<game>/BepInEx/plugins`.
3. Start the game; read `BepInEx/LogOutput.log` and `BepInEx/CaramelContentFramework/report.txt`.

## Loading

| Feature | How to reach it | Code |
|---|---|---|
| Pack discovery | Any `ccf-pack.json` under `BepInEx/plugins`, depth 5 | `Core/Loading/PackLoader.cs` (`Discover`) |
| Manifest reading | Automatic | `Core/Packs/PackManifestParser.cs` |
| Duplicate and framework checks | Automatic | `PackLoader` (`RejectDuplicates`, `RejectIncompatibleFramework`) |
| Dependency order, cycles | Automatic | `Core/Loading/DependencyResolver.cs` |
| Content files | `content/*.json` or manifest `content` | `PackLoader.ContentFilesOf`, `Core/Content/ContentFileReader.cs` |
| Items section | `"items": [...]` | `Core/Content/ItemsSection.cs` |
| Translations | `i18n/<code>.json` | `PackLoader.LoadTranslations`, `Core/Localization/` |
| Error messages with line, column, suggestions | Log and report | `Core/Json/`, `Core/Diagnostics/` |
| Report file | `BepInEx/CaramelContentFramework/report.txt`; config `General.WriteReport` | `Infrastructure/ReportWriter.cs` |

## In the game

| Feature | How to reach it | Code |
|---|---|---|
| Item in inventory, tooltips, icons | Any game call by type or id | `Adapters/ItemDatabaseAdapter.cs`, `Runtime/ContentRuntime.cs`, `Runtime/SpriteLibrary.cs` |
| Eat for energy | Item with `food`, hotbar + E | `Adapters/FoodAdapter.cs` |
| Kate's shop listing | Item with `shop` | `Adapters/KateShopAdapter.cs` |
| Translated text, new languages | Game language setting | `Adapters/LocalizationAdapter.cs` |
| Save guard | Loading a save with items of a missing pack | `Adapters/SaveGuardAdapter.cs`, `SaveGuard/`, `Core/SaveGuard/` |
| C# API | `CaramelContent.Api` | `Api/` |

## Tools

| Tool | Command | Code |
|---|---|---|
| Pack validator | `dotnet run --project tools/PackValidator -- <folder>` | `tools/PackValidator/Program.cs` |

## How to verify

- Automated: `dotnet test tests/CaramelContentFramework.Core.Tests` (76 tests: JSON, versions, manifests, loader, dependencies, registry, save guard ledger).
- In the game: log shows 5 adapters `patched`; report lists the example's 2 items.
- Not yet verified in a running save: buying in Kate's shop, eating, translated names, save guard round trip. See the dossier checklist.
