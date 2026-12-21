# Development

## Requirements

- .NET SDK 10
- Caramel Creek (Steam) with BepInEx 5.4.23.6 or newer, x64

## Game location

The plugin compiles against the game's own assemblies. The default path is the standard Steam one. For another location, either set the `CCF_GAME_DIR` environment variable or create `GameDir.props.user` (ignored by git) at the repository root:

```xml
<Project>
  <PropertyGroup>
    <GameDir>D:\SteamLibrary\steamapps\common\Caramel Creek</GameDir>
  </PropertyGroup>
</Project>
```

## Commands

| Task | Command |
|---|---|
| Core tests (no game needed) | `dotnet test tests/CaramelContentFramework.Core.Tests` |
| Validate packs | `dotnet run --project tools/PackValidator -- examples` |
| Build and copy into the game | `dotnet build src/CaramelContentFramework -c Release -p:DeployToGame=true` |

The deploy copies `CaramelContentFramework.dll` and `CaramelContentFramework.Core.dll` to `BepInEx/plugins/CaramelContentFramework`. Copy `examples/CozySnacks` into `BepInEx/plugins` to test with content.

## Checking a build in the game

1. Start the game.
2. `BepInEx/LogOutput.log` must show every adapter as `patched` and the packs as loaded.
3. `BepInEx/CaramelContentFramework/report.txt` lists packs, adapters, items and problems.

## Testing inside a save

`tools/DevHarness` is a BepInEx plugin for testing only. Build it with `dotnet build tools/DevHarness -c Release -p:DeployToGame=true`, load a save with `examples/CozySnacks` installed, then write one command at a time to `BepInEx/ccf-dev/command.txt`:

| Command | What it does |
|---|---|
| `check` | Asserts items, icons, Kate's listings, food values and the Portuguese names |
| `grant` | Adds 5 cookies and 2 jars |
| `eat [id]` | Eats one of that item (the cookie by default): moves it to the hotbar if needed, drains energy to 1 and expects the item's energy back |
| `winter` | Asserts the 11 Winter Treats items: icons, Kate's price and tab, energy, a Portuguese name |
| `wgrant` | Adds one of each Winter Treats item |
| `newyear on\|off\|auto` | Forces Kate's New Year tab open or closed, or gives it back to the game's calendar |
| `shot [name]` | Saves the current frame to `BepInEx/ccf-dev/shots/<name>.png` |
| `record [name] [seconds]` | Saves frames at 12 fps to `BepInEx/ccf-dev/shots/<name>/` for that many seconds (5 by default); other commands keep working meanwhile |
| `commit` | Writes the save now |
| `count` | Prints how many cookies and jars the player has |
| `shop` | Opens Kate's shop window |
| `lang <code>` | Switches the language and prints the cookie's name |
| `state` | Prints the slot, save file and language |
| `load <slot>` | Loads a save from the main menu |
| `menu` | Returns to the main menu without saving |
| `stash` | Puts 3 cookies in slot 2 of a test chest, the jar as its label, 2 jars on shelf slot 1 and 1 cookie in the waiter's storage |
| `storages` | Prints the saved text of the chests, the shelf and the waiter's storage, and what the game sees in them |
| `touch` | Adds wood to free slots, so the game rewrites each storage |
| `clash` | Puts wood in the slots and the label the pack items used |
| `clear` | Empties the test chest and the shelf slots used above |
| `ledger` | Prints the save guard file of the current slot |

Each line of output goes to the BepInEx log and to `BepInEx/ccf-dev/results.txt` as PASS or FAIL. The harness turns on `Application.runInBackground`, so the game keeps running while its window is not focused. Remove the harness folder from `BepInEx/plugins` when done; it never ships.

Two things make `eat` fail that are not bugs. The game opens its pause menu when the window loses focus, and eating stops while it is open, so keep the game in front. And it does not let the player hold food during a cutscene, which includes the whole intro of a new save; `eat` lifts that flag for the test and puts it back afterwards.

Pictures and clips for the mod pages come from `shot` and `record`. For a clip of real play, keep the game in front, start `record` and press the keys yourself (a hotbar number, then E). A save that never finished its intro replays it on every load; hold left click on the skip button at the top left for about three seconds to leave it.

A save guard round trip: `stash`, `commit`, quit, move the pack out of `BepInEx/plugins`, start, `load 3`, then `touch` or `clash`, `commit`, quit, move the pack back, start, `load 3`, `storages`, `count`.

## Versioning

The version lives in `Directory.Build.props` and `src/CaramelContentFramework/PluginInfo.cs` (BepInEx needs a constant). Change both. Pack format changes bump `PackRules.CurrentFormat`.

## Releasing

CI cannot build the plugin, because it compiles against the game's assemblies, which are not ours to upload. Releases are built on a machine with the game installed:

1. Update the version in both places and the date in `CHANGELOG.md`, then commit.
2. Run `powershell -File tools/release.ps1`. It refuses uncommitted changes, checks that both version numbers match, runs the Core tests, builds the plugin, validates the example pack and every pack in `packs/`, and writes to `artifacts/release/<version>/`:
   - `CaramelContentFramework-<version>.zip`
   - `CaramelContentFramework-<version>-with-BepInEx.zip`: the framework plus BepInEx 5.4.23.6, for players without BepInEx. The script downloads BepInEx once into `artifacts/cache`, refuses it unless its SHA-256 matches, and adds `BepInEx/THIRD-PARTY-NOTICES.txt` and the license texts from `tools/bundle`.
   - `CozySnacks-<version>.zip`
   - `<Pack>-<pack version>.zip` for each folder in `packs/`, such as `WinterTreats-1.0.0.zip`. These are content packs published on their own, with the version from their `ccf-pack.json`.
   - `SHA256SUMS.txt`
3. Every zip holds the folder tree of the game folder, so players extract it straight there. Entry names use `/`; mod managers and Linux reject the `\` that Windows PowerShell's built-in zipping writes.
4. Extract the framework zip into the game, start it and check the log before publishing. Check the BepInEx bundle on a clean folder too: move `BepInEx`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` and `changelog.txt` out of the game folder, extract the bundle, start, then put the originals back.
5. Tag and publish: `git tag v<version>`, push the tag, then `gh release create v<version>` with the zips and `SHA256SUMS.txt`.

Builds are reproducible: `EnableSourceControlManagerQueries` is off, so the commit hash does not end up in the DLL or PDB, and the same source gives the same binaries.

## Reading the game's code

`ilspycmd -p -o <out> -r <Managed> <Managed>/Assembly-CSharp.dll` decompiles the game. Never commit decompiled code.
