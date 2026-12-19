# Wobbly Life mod template

Starting point for a Wobbly Life mod that depends on [ModdingToolkit](https://github.com/Wobbly-CWAN/ModdingToolkit) and installs through CWAN. One project builds both editions of the game: Steam (BepInEx 5, Mono) and PC Game Pass (BepInEx 6, IL2CPP). Click **Use this template** on GitHub to get your own copy.

## Rename it

1. Rename the folder `ExampleMod/`, the `ExampleMod.csproj` file and the `ExampleMod.netkan` file to your mod's name.
2. In the csproj, set `AssemblyName` and `BepInExPluginGuid` (use something like `yourname.yourmod`). The DLL file name must equal the assembly name, or BepInEx will not load the mod. The namespace follows the project name unless you set `RootNamespace`.
3. In `Plugin.cs`, fix the namespace. `[BepInPlugin]`, `[BepInDependency(ModdingToolkitPlugin.PluginGuid, MyPluginInfo.TOOLKIT_MIN)]` and `[TestedGameVersions]` must sit on the concrete class that derives `ToolkitMod`, not on a base class.
4. In `.github/workflows/build.yml`, set `project:` and `mod-id:` to your names. `mod-id` must equal the assembly name.
5. In the `.netkan`, set `identifier`, `name`, `abstract`, the `$kref` (your GitHub owner and repo), the license, and `find` (your mod-id). The toolkit `min_version` must equal `<ToolkitVersion>` in the csproj: CWAN installs by the netkan, BepInEx refuses to load by the plugin, and the release build (`CwanPack`) fails when they differ. Write one netkan: the catalog makes the Game Pass entry (`<mod-id>-IL2CPP`) from it.
6. Put your own name in `LICENSE`, or swap in any license you like (see below). Keep the `.netkan` `license` field in step with it.

## Build

Needs the .NET SDK (8 or newer). The project uses [WobblyCWAN.Sdk](https://github.com/Wobbly-CWAN/WobblyCWAN.Sdk), named on the csproj's first line with its version; NuGet fetches it on the first build. Windows and Linux both build it.

```
dotnet build ExampleMod/ExampleMod.csproj -c Release
```

That builds both editions:

- `ExampleMod/bin/Release/net472/ExampleMod.dll` for Steam;
- `ExampleMod/bin/Release/net6.0/ExampleMod.dll` for PC Game Pass, where the `IL2CPP` symbol is defined.

No game files are needed: the SDK brings BepInEx and Unity for each edition, and you can patch game code by name (see `Plugin.cs`). Code that uses only the toolkit compiles for both editions unchanged. To build only the Steam edition, add `<Editions>Steam</Editions>` to the csproj.

Some code compiles for Game Pass and then fails there: a game field looked up by name, a patch on an RPC handler, a cast to a game interface. The SDK's analyzer flags those as warnings `CWAN001` to `CWAN006` on both builds, each naming the fix; the [SDK's README](https://github.com/Wobbly-CWAN/WobblyCWAN.Sdk#analyzer) explains them.

`<ToolkitVersion>` is the oldest toolkit the mod needs. It sets the toolkit package the mod builds against, `MyPluginInfo.TOOLKIT_MIN` for `[BepInDependency]`, and the `min_version` the release build expects in the netkan. Raise it only when you use something newer.

### Compile against the game's types

Name the game assemblies you need, on both editions:

```xml
<ItemGroup>
  <GameReference Include="Game;HawkNetworking" />
</ItemGroup>
```

Steam builds compile against the `WobblyLife.GameLibs` package, Game Pass builds against `WobblyLife.Interop`. Private game members compile and run on Steam (the build adds `IgnoresAccessChecksTo`). To use a local install instead of the packages, pass `-p:WobblyLifeDir="<Steam install>"` or `-p:GamePassDir="<Game Pass install with BepInEx>"`.

### Copy a build into the game

```
dotnet build ExampleMod/ExampleMod.csproj -c Release -t:Deploy -p:Edition=Steam -p:GameDir="<install>"
```

It builds that edition and copies it into `<install>/BepInEx/plugins/ExampleMod/`. Use `-p:Edition=GamePass` for a Game Pass install.

## Test in game

Install BepInEx and ModdingToolkit (through CWAN, or by hand), deploy the mod (above), start the game and read `BepInEx/LogOutput.log`. The toolkit prints a banner listing the game version and every ToolkitMod it found.

## Self-test (optional)

`ExampleModSelfTest/` is a small in-game test: the game starts by itself, loads a save slot, checks that ExampleMod loaded, its patch ran and its greeting reached the feed, then quits. It builds for both editions, like the mod. It is never released: the release workflow packs only `ExampleMod.csproj`.

Delete the folder if you don't want it. Its plugin GUID (`yourname.examplemod`) is written out in `SelfTest.cs`, so change it there when you rename your mod, and the same for the `InternalsVisibleTo` line in `Plugin.cs`.

It runs on Linux through the toolkit's runner. You need a clone of [ModdingToolkit](https://github.com/Wobbly-CWAN/ModdingToolkit) with its `local.env` filled in (a game copy to run on, the Steam library, a work folder; see `tools/README.md` there). The runner parks the copy's other plugins and puts its saves and config back afterwards, but use a copy, not your main install.

1. Build the test kit. The kit isn't on nuget.org yet, so it comes from the toolkit's source:
   ```
   dotnet build ModdingToolkit/src/ModdingToolkit.Testing -c Release
   ```
   That writes `net472/` (Steam) and `net6.0/` (Game Pass) builds under `ModdingToolkit/src/ModdingToolkit.Testing/bin/Release/`.
2. Build the test. It builds the mod too:
   ```
   dotnet build ExampleModSelfTest/ExampleModSelfTest.csproj -c Release -p:KitDir=<path to that bin/Release folder>
   ```
3. Run it. This starts the game:
   ```
   ModdingToolkit/tools/selftest/run $PWD/ExampleModSelfTest/bin/Release/net472/ExampleModSelfTest.dll \
     --plugin ExampleMod=$PWD/ExampleMod/bin/Release/net472/ExampleMod.dll
   ```
   `--help` lists the options, among them the Game Pass run (`--edition gp`, with the `net6.0` builds).

The runner prints the `PASS` and `FAIL` lines and exits 0 only when the log has `RESULT PASS`. Add `--tk <ModdingToolkit.dll>` if the copy's own toolkit is older than the mod's `ToolkitVersion`. The log of each run is kept under `$WORK/selftest-runs/`.

## Release

Push a tag like `v0.1.0`. The workflow in `.github/workflows/build.yml` calls the org build, takes the version from the tag, and publishes a GitHub release with `ExampleMod-0.1.0.zip` (Steam) and `ExampleMod-IL2CPP-0.1.0.zip` (Game Pass), each containing `ExampleMod/ExampleMod.dll`. Plain pushes and PRs only build.

The zips come from `dotnet build ExampleMod/ExampleMod.csproj -c Release -t:CwanPack`, which you can also run locally (they land in `ExampleMod/bin/cwan/`). It first checks that the netkan's toolkit `min_version` equals `<ToolkitVersion>`.

## Icon and screenshots

CWAN shows an icon next to your mod in its list, and up to 5 screenshots in the mod's details.

- Put `icon.png` (square, at least 128 px) and a `screenshots/` folder in this repo's root. Screenshots can be PNG, JPEG, WebP or BMP; CWAN uses the first 5 by file name, so name them `01-...`, `02-...`. Neither goes into the release zip.
- Take screenshots at 16:9, for example with the game in a 1920×1080 window. Show what the mod does, in daylight, and leave out debug text and Steam or player names.
- Convert them before committing, so the repo stays small and carries no photo metadata: `python3 scripts/media.py prepare <your-images> <out>` from a clone of [CWAN-NetKAN](https://github.com/Wobbly-CWAN/CWAN-NetKAN) (it needs Pillow: `pip install -r scripts/requirements.txt`).
- Repos in the Wobbly-CWAN org are read automatically. For a repo anywhere else, add `media/<YourModId>/` to your CWAN-NetKAN pull request: either the images themselves, or a `links.yml` with their raw URLs (see CWAN-NetKAN's README).
- Only add images you're allowed to share. CWAN keeps converted copies in [Wobbly-CWAN/CWAN-media](https://github.com/Wobbly-CWAN/CWAN-media).

## Submit to CWAN

Open a pull request to [Wobbly-CWAN/CWAN-NetKAN](https://github.com/Wobbly-CWAN/CWAN-NetKAN) that adds your `.netkan` under `NetKAN/`. The bot then picks up your releases automatically.

## This repo's own CI

`template-ci.yml` only runs in the template repository. It builds the sample against the toolkit's current `main` for both editions, runs `CwanPack`, and asserts that no GameLibs package gets restored. Generated repos only get `build.yml`.

## License

The template is [0BSD](LICENSE): do whatever you want with it, no attribution needed. Your mod can use any license. If you change it, update the `license` field in your `.netkan` too (CWAN accepts SPDX-style names such as `MIT`, `0BSD`, `LGPL-3.0`, `GPL-3.0`).

ModdingToolkit itself is LGPL-3.0. Referencing it from a mod with a different license is fine, because mods link to the toolkit's DLL rather than copying its code.
