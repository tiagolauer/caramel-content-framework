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
| Desserts section, forms, names in saves | `"desserts": [...]` | `Core/Content/DessertsSection.cs`, `DessertForms.cs`, `DessertKindId.cs` |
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
| Save guard | Loading a save with items of a missing pack | `Adapters/SaveGuardAdapter.cs`, `SaveGuard/InventoryGuard.cs`, `Core/SaveGuard/` |
| Save guard for chests, big shelf, waiter's storage | The game rewriting one of those storages | `Adapters/StorageGuardAdapter.cs`, `SaveGuard/StorageGuard.cs`, `SaveGuard/StorageFormats.cs`, `Core/SaveGuard/HiddenEntryKeeper.cs` |
| Pack desserts in Arti's orders, the display case, the bag and guests' picks | Pack with `desserts` | `Adapters/DessertAdapter.cs`, `Runtime/DessertRuntime.cs` |
| Desserts of a missing pack stay usable | Loading a save after removing the pack | `Core/SaveGuard/DessertRecord.cs`, `DessertRecordJson.cs`, `OrphanLedger.cs`; `SaveGuard/InventoryGuard.cs` (`SlotLedger`, `ChangeSlotLedger`) |
| C# API | `CaramelContent.Api` | `Api/` |
| Hot reload of JSON, PNG and new packs | `HotReload = true` under `[Dev]` in `BepInEx/config/com.tiagolauer.caramelcontentframework.cfg` | `Core/Reloading/` (`FolderSnapshot`, `ReloadGate`, `ReloadPlanner`), `Runtime/HotReload/` (`HotReloader`, `PackFolderScanner`, `HotReloadBehaviour`) |
| Kate's shop follows a reload | Automatic with hot reload | `Runtime/ContentRuntime.cs` (`Refresh`), `Runtime/HotReload/KateShopRefresher.cs` |
| Notice in the game after a reload | Automatic with hot reload | `Runtime/HotReload/GameToast.cs` |

## Tools

| Tool | Command | Code |
|---|---|---|
| New pack | `ccf new-pack <yourname.packname> [--name] [--author] [--out]` | `Core/Authoring/PackScaffold.cs`, `tools/Cli/Commands/NewPackCommand.cs` |
| Pack validator | `ccf validate <folder>` | `tools/Cli/Commands/ValidateCommand.cs` |
| `ccf` from source | `dotnet run --project tools/Cli -- <command>` | `tools/Cli/Program.cs` |
| Release zips (framework, framework with BepInEx, example pack, `ccf.exe`, each pack in `packs/`) and checksums | `powershell -File tools/release.ps1` | `tools/release.ps1` |
| In-game test harness (never shipped) | Deploy, then write a command to `BepInEx/ccf-dev/command.txt` | `tools/DevHarness/HarnessPlugin.cs` |
| Plugins survive a game start | Automatic | `Runtime/SessionKeeper.cs` |

## How to verify

- Automated: `dotnet test tests/CaramelContentFramework.Core.Tests` (185 tests: JSON, versions, manifests, loader, dependencies, registry, save guard ledger and storage entries, new pack, reload gate and plan, desserts and their ledger records). CI also creates a pack with `ccf new-pack` and validates it.
- Hot reload, verified in the game on 2026-12-21 with the harness (`probe`, `shop 5 2000`, `shot`): a pack created while the game ran was sold by Kate at once; price, energy and name edits, a new icon and a new translation applied on save; a file cut in half was reported with line and column and changed nothing; a second item appeared on a shelf that was already built; the notice showed in the game; no exceptions in the log.
- Desserts, verified in the game on 2026-12-22 with a test pack of two desserts and the harness (`dessert check`, `orphan`, `case`, `bag`, `seen`, `window`): both were in the catalog once, translated, unlocked at their level, with the pack icon and the form's plate and hand pictures; the display case and the bag took them and the guest code saw them in stock; with the pack removed they still resolved, kept their pieces in the bag and the case, showed the form's icon and were gone from Arti's window; with the pack back they were listed again; a new game kept its pieces after its first save and the pack's removal; hot reload reported the restart; no exceptions in the log. Later the same day, with an open cafe and `dessert furnish`, `fill`, `kept`, `combo` and `staff`: guests at a table and at the counter, the waiter, the dessert fridge, a chest, the big shelf, Arti's boxes and orders, the oven, prices, the menu switch, the player's own recipes and the festive catalogs, with the pack installed and removed, and with the save guard file missing or damaged. ADR 0007 lists what is still open. The `BrazilianBakery` pack (eight desserts) was checked the same day on 0.1.5: catalog, translations, icons, the display case (it holds six kinds at a time), a guest buying a pudim, and every piece kept with the pack removed and back.
- In the game, with `CozySnacks` and the harness: `check` (22 assertions on items, shop listing, food, translations), `grant`, `eat [id]`, `commit`, `count`, `shop`, `lang <code>`; with `WinterTreats`: `winter` (38 assertions), `wgrant`, `newyear on|off|auto`. Results in `BepInEx/ccf-dev/results.txt`.
- Verified by hand on 2026-12-21: cookie and jar icons in the hotbar, tooltip "Biscoito de Matcha", eating with 7 + E (+30 energy, toast), buying the jar in Kate's shop (25g, delivered), save guard round trip with the pack removed and restored, Polski in the language list. Storage guard with the harness (`stash`, `touch`, `clash`, `menu`, `load`): items kept in their chest, shelf and waiter slots; taken slots and labels parked and returned to the inventory; nothing parked when the game was left without a commit.
