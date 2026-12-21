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

## Versioning

The version lives in `Directory.Build.props` and `src/CaramelContentFramework/PluginInfo.cs` (BepInEx needs a constant). Change both. Pack format changes bump `PackRules.CurrentFormat`.

## Reading the game's code

`ilspycmd -p -o <out> -r <Managed> <Managed>/Assembly-CSharp.dll` decompiles the game. Never commit decompiled code.
