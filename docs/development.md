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
| Validate packs | `dotnet run --project tools/Cli -- validate examples` |
| Create a pack | `dotnet run --project tools/Cli -- new-pack yourname.packname --out <folder>` |
| Build `ccf.exe` (native, no .NET needed to run it) | `dotnet publish tools/Cli -c Release -r win-x64 -p:NativeCli=true` |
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
| `probe <id>` | Prints what the game knows about an item: name, shown name, stack, Kate's price and stock, energy, icon size and the colour of its centre pixel |
| `skip` | Ends the intro as if the skip button had been held, and waits until it is over |
| `shot [name]` | Saves the current frame to `BepInEx/ccf-dev/shots/<name>.png` |
| `record [name] [seconds]` | Saves frames at 12 fps to `BepInEx/ccf-dev/shots/<name>/` for that many seconds (5 by default); other commands keep working meanwhile |
| `commit` | Writes the save now |
| `count` | Prints how many cookies and jars the player has |
| `shop [category] [pixels]` | Opens Kate's shop window; with a category number (5 is Other, 6 New Year, 8 Baking) opens that category, and with pixels scrolls the list that far down |
| `lang <code>` | Switches the language and prints the cookie's name |
| `state` | Prints the slot, save file and language |
| `load <slot>` | Loads a save from the main menu |
| `menu` | Returns to the main menu without saving |
| `new` | Starts a new game in slot 3, the test slot, replacing the save that is there |
| `dessert check <kind> <form>` | Asserts an installed pack dessert by its name in saves (`ccf_..._id`, shown in the report): place in the catalog, level lock, item, pack icon, the form's plate and hand pictures |
| `dessert orphan <kind> <form>` | Asserts a dessert whose pack is missing: it resolves, is in no list, and shows the form's icon and pictures |
| `dessert case <kind>` | Puts 3 pieces in the display case and asserts that the guest code sees them |
| `dessert bag <kind> [n]` | Adds pieces to the bag (2 by default) |
| `dessert seen <kind>` | Prints whether the game knows and lists the dessert, and how many pieces are in the case and the bag |
| `dessert window`, `select <kind>`, `close` | Opens Arti's order window, selects a card, closes the window |
| `dessert caseui`, `caseclose`, `resume` | Opens and closes the display case window; leaves the pause menu, for screenshots |
| `dessert awake` | Lets the world run while the game window is not focused, without changing the player's setting |
| `dessert live` | Opens the cafe for a live test in the test slot: marks Arti's deal as accepted, sets the clock to 10:00, makes passers-by want the cafe and seated guests want a dessert |
| `dessert guests` | Prints how many guests are in the cafe, their states and the desserts they wish for |
| `dessert cup` | Puts on the counter the drink that each guest at the front of the line ordered, so the game hands it over and the guest sits down |
| `dessert serve <kind>` | Takes one piece from the display case and serves it to a guest who wishes for that dessert; prints the sale |
| `dessert plates` | Prints the dessert plates on the tables and the picture each one shows |
| `dessert combo <kind>` | Mends the counter and makes a guest in the line order a drink and a dessert together; once one waits at the counter, serves the dessert |
| `dessert staff` | Mends the counter, hires the waiter and brings her in; prints the dessert she carries |
| `dessert furnish` | Places the dessert fridge and the baking oven |
| `dessert fill <kind>` | Puts the dessert in the fridge, a chest, the shelf, two boxes, an order and the oven, sets a price, a player's recipe and a perk, and asserts each, with the festive catalogs and the spoiled picture |
| `dessert kept <kind>` | After a reload, asserts that everything `fill` left is still there and usable. Run `dessert live` first: boxes and perks expire with the clock |
| `dessert open fridge`, `oven`, `prices`, `none`; `scroll`; `season halloween`, `newyear`, `auto` | Opens a dessert window, scrolls the open lists to the end, forces the festive season |
| `dessert speed <factor>` | Sets the game speed |
| `achievements` | Prints the achievements unlocked on Steam and on this machine, with the time of each, and checks that the harness refuses an unlock |
| `stash` | Puts 3 cookies in slot 2 of a test chest, the jar as its label, 2 jars on shelf slot 1 and 1 cookie in the waiter's storage |
| `storages` | Prints the saved text of the chests, the shelf and the waiter's storage, and what the game sees in them |
| `touch` | Adds wood to free slots, so the game rewrites each storage |
| `clash` | Puts wood in the slots and the label the pack items used |
| `clear` | Empties the test chest and the shelf slots used above |
| `ledger` | Prints the save guard file of the current slot |

Each line of output goes to the BepInEx log and to `BepInEx/ccf-dev/results.txt` as PASS or FAIL. The harness turns on `Application.runInBackground`, so the game keeps running while its window is not focused. Remove the harness folder from `BepInEx/plugins` when done; it never ships.

The game sends achievements to Steam and keeps them on the machine, outside the save, so restoring a save does not take them back. While the harness is loaded it refuses every achievement unlock, so a test cannot unlock one on the account of whoever runs it. If that guard cannot be installed, the harness runs no command except `achievements`.

Two things make `eat` fail that are not bugs. The game opens its pause menu when the window loses focus, and eating stops while it is open, so keep the game in front. And it does not let the player hold food during a cutscene, which includes the whole intro of a new save; `eat` lifts that flag for the test and puts it back afterwards.

Pictures and clips for the mod pages come from `shot` and `record`. For a clip of real play, keep the game in front, start `record` and press the keys yourself (a hotbar number, then E). A save that never finished its intro replays it on every load; `skip` leaves it. Wait for `SKIP done` before opening the shop: the shop pauses the world, and an intro paused halfway leaves a black screen.

Started by its `.exe`, the game hands itself to Steam and that first process ends. From a script, start it with `steam://rungameid/3672660`.

### Hot reload

Set `HotReload = true` under `[Dev]` in `BepInEx/config/com.tiagolauer.caramelcontentframework.cfg`. A full check takes a minute and no clicks:

1. Start the game, `load 3`, `skip`.
2. `dotnet run --project tools/Cli -- new-pack tester.hotcheck --out "<game>/BepInEx/plugins"`. The log says `Hot reload: 4 file(s), 0 item(s) changed, 1 added, 1 image(s), 0 error(s)` and `probe ccf:tester.hotcheck/caramel_candy` prints the item.
3. Change the price in `content/items.json`: `1 item(s) changed`, and `probe` shows the new price.
4. Copy another PNG over the icon: `1 image(s)`, and the centre colour in `probe` changes.
5. Cut the file in half: one error with line and column, a warning that the pack keeps its last good version, and `probe` unchanged.
6. `shop 5 2000` before and after an edit shows the card following.

Delete the test pack afterwards and set `HotReload` back to `false`.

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
   - `ccf-<version>-win-x64.zip`: `ccf.exe` for pack authors, compiled ahead of time so it runs without .NET. The script creates a pack with it and validates that pack before zipping. This step needs Visual Studio's C++ build tools and an up-to-date .NET SDK: when the SDK's compiler package has a known security advisory, `dotnet publish` stops with NU1903, and the fix is to update the SDK, not to silence the warning.
   - `<Pack>-<pack version>.zip` for each folder in `packs/`, such as `WinterTreats-1.0.0.zip`. These are content packs published on their own, with the version from their `ccf-pack.json`.
   - `SHA256SUMS.txt`
3. Every zip holds the folder tree of the game folder, so players extract it straight there. Entry names use `/`; mod managers and Linux reject the `\` that Windows PowerShell's built-in zipping writes.
4. Extract the framework zip into the game, start it and check the log before publishing. Check the BepInEx bundle on a clean folder too: move `BepInEx`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` and `changelog.txt` out of the game folder, extract the bundle, start, then put the originals back.
5. Tag and publish: `git tag v<version>`, push the tag, then `gh release create v<version>` with the zips and `SHA256SUMS.txt`.

Builds are reproducible: `EnableSourceControlManagerQueries` is off, so the commit hash does not end up in the DLL or PDB, and the same source gives the same binaries.

## Reading the game's code

`ilspycmd -p -o <out> -r <Managed> <Managed>/Assembly-CSharp.dll` decompiles the game. Never commit decompiled code.
