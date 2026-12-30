# Wobbly Life mod template

A small working mod to start from. Press H in the world and a message shows; a page under Mods has a switch and the key. It's built on [ModdingToolkit](https://github.com/Wobbly-CWAN/ModdingToolkit) and installs through [CWAN](https://github.com/Wobbly-CWAN/CWAN). One project builds both editions of the game: Steam and PC Game Pass.

## Quick start

You need:

- the [.NET SDK](https://dotnet.microsoft.com/download) (8 or newer), on Windows or Linux, and git. No game files are needed to build;
- to try the mod: Wobbly Life on Steam, and [CWAN](https://github.com/Wobbly-CWAN/CWAN/releases), the mod manager.

1. Click **Use this template** on GitHub, then clone your new repo.
2. Build it as it is, in the repo's folder:
   ```
   dotnet build -c Release
   ```
3. Make it yours. Close your editor first, and use your own mod name, GitHub name and repo:
   ```
   dotnet msbuild tools/rename.proj -p:ModName=HelloWobbly -p:ModRepo=jo/HelloWobbly
   ```
4. Build again, commit, then [put it in the game](#put-it-in-the-game).

From here on, read your own mod's name wherever this page says `ExampleMod`. After the rename this page is only on [GitHub](https://github.com/Wobbly-CWAN/mod-template#readme).

The code is in `ExampleMod/Plugin.cs`, one commented file. If you use an AI assistant, `AGENTS.md` tells it how to build the mod and which toolkit call does what; the table in there is handy for people too.

## Rename it

`tools/rename.proj` runs once, so commit your own changes first: going back to that commit is the way to undo it. It checks your values before it changes anything.

| Setting | What it is | Default |
|---|---|---|
| `ModName` | Letters and digits. The DLL, namespace, folder, and the mod's id in the catalog | required |
| `ModRepo` | Your GitHub owner (you or an organisation) and repo | required |
| `ModTitle` | The name players see | `ModName` with spaces: Hello Wobbly |
| `ModAuthor` | For the catalog and `LICENSE` | the owner in `ModRepo` |
| `ModGuid` | The BepInEx plugin id. Never change it after your first release | `jo.hellowobbly` |

Put quotes around a setting with spaces: `"-p:ModAuthor=Jo Smith"`. Commas and semicolons don't work in a setting; add them to the files afterwards. The script also replaces this README with a short one for your mod (unless you've edited it), puts your name in `LICENSE`, and removes the template's own files (`template-ci.yml` and the three it came with in `tools/`). Afterwards, write your one-line description in the `.netkan` and the README.

## Put it in the game

1. In CWAN, pick the game and click **Create modded instance**. The instance is a separate copy of the game with its own saves, and it comes with BepInEx and ModdingToolkit. Your Steam game stays as it is.
2. Find the instance's folder: **File > Open instance folder** in CWAN.
3. Build and copy the mod into it:
   ```
   dotnet build ExampleMod/ExampleMod.csproj -c Release -t:Deploy -p:Edition=Steam -p:GameDir="<the instance's folder>"
   ```
4. Press Play in CWAN and load a world. A line at the left says "Press H to say hello." The switch and the key are under **Mods** in the main menu or the pause menu, on the "All worlds" tab.

If it doesn't, read `BepInEx/LogOutput.log` in the instance's folder: look for your mod's name, and for errors after it. If it says ModdingToolkit is missing or too old, update ModdingToolkit in CWAN. In the game, F6 opens the console and F3 the debug screen.

## Game Pass

CWAN installs mods on PC Game Pass too, and your builds and releases already include that edition. A clean build doesn't prove that a mod works there, so your mod is listed for Game Pass once somebody has tried its Game Pass zip in the game: see [Getting listed for Game Pass](https://wobbly-cwan.github.io/mod-development/bring-your-mod.html#getting-listed-for-game-pass).

Code that uses only the toolkit builds for both editions unchanged. Some code compiles for Game Pass and then fails there: a game field looked up by name, a patch on an RPC handler, a cast to a game interface. The SDK warns about those on both builds (`CWAN001` to `CWAN006`), and each warning names the fix; the [SDK's README](https://github.com/Wobbly-CWAN/WobblyCWAN.Sdk#analyzer) explains them.

To build only for Steam, add `<Editions>Steam</Editions>` to the csproj.

## The project file

The project uses [WobblyCWAN.Sdk](https://github.com/Wobbly-CWAN/WobblyCWAN.Sdk), named on the csproj's first line with its version. NuGet fetches it on the first build, along with BepInEx and Unity for each edition. The builds land in `ExampleMod/bin/Release/net472/` (Steam) and `ExampleMod/bin/Release/net6.0/` (Game Pass, where the `IL2CPP` symbol is defined).

`<ToolkitVersion>` is the oldest toolkit the mod needs. It must equal `min_version` in the `.netkan`: CWAN installs by the netkan, BepInEx refuses to load by the plugin, and the release build fails when they differ. The template comes with the latest one. CWAN updates the toolkit for your players, so stay on the latest when you make a release.

### Compile against the game's types

You can patch game code by name, as `Plugin.cs` does. To use the game's classes in your code, name the assemblies you need:

```xml
<ItemGroup>
  <GameReference Include="Game;HawkNetworking" />
</ItemGroup>
```

Steam builds compile against the `WobblyLife.GameLibs` package, Game Pass builds against `WobblyLife.Interop`. Private game members compile and run on Steam (the build adds `IgnoresAccessChecksTo`). To use a local install instead of the packages, pass `-p:WobblyLifeDir="<Steam install>"` or `-p:GamePassDir="<Game Pass install with BepInEx>"`.

To read the game's code, open `Wobbly Life_Data/Managed/Game.dll` from the game's folder in [ILSpy](https://github.com/icsharpcode/ILSpy).

## Self-test (optional)

`ExampleModSelfTest/` is a small in-game test: the game starts by itself, loads a save slot, checks that ExampleMod loaded, its patch ran and its hint reached the feed, then quits. It builds for both editions, like the mod. It is never released: the release workflow packs only `ExampleMod.csproj`.

Delete the folder if you don't want it, along with the `InternalsVisibleTo` line in `Plugin.cs`. It isn't in the solution file, because it needs the test kit to build.

It runs on Linux through the toolkit's runner. You need a clone of [ModdingToolkit](https://github.com/Wobbly-CWAN/ModdingToolkit) with its `local.env` filled in (a game copy to run on, the Steam library, a work folder; see `tools/README.md` there). The runner parks the copy's other plugins and puts its saves and config back afterwards, but use a copy, not your main install.

**Close Wobbly Life before you run this, and don't start it until the test has finished:** the test's cleanup can close your own game. Give your game copy's folder a name of its own, for example `wobbly-test`. If you run tests on a second Windows PC, nobody should play there meanwhile, because the test can put older saves back.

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

Commit, then push a tag like `v0.1.0`. Use plain numbers: BepInEx on Steam won't load a version such as `0.1.0-beta`. The repo has to be public for players and CWAN to download from it. The workflow in `.github/workflows/build.yml` takes the version from the tag and publishes a GitHub release with `ExampleMod-0.1.0.zip` (Steam) and `ExampleMod-IL2CPP-0.1.0.zip` (Game Pass), each containing `ExampleMod/ExampleMod.dll`. Its `catalog` job then runs CWAN's own `netkan` tool on your `.netkan` and that release, so you see problems before you submit. Plain pushes and pull requests only build.

To make the zips yourself, run `dotnet build ExampleMod/ExampleMod.csproj -c Release -t:CwanPack`. They land in `ExampleMod/bin/cwan/`.

## Icon and screenshots

CWAN shows an icon next to your mod in its list, and up to 5 screenshots in the mod's details.

- Put `icon.png` (square, at least 128 px) and a `screenshots/` folder in this repo's root. Screenshots can be PNG, JPEG, WebP or BMP; CWAN uses the first 5 by file name, so name them `01-...`, `02-...`. Neither goes into the release zip.
- Take screenshots at 16:9, for example with the game in a 1920×1080 window. Show what the mod does, in daylight, and leave out debug text and Steam or player names.
- Convert them before committing, so the repo stays small and carries no photo metadata: `python3 scripts/media.py prepare <your-images> <out>` from a clone of [CWAN-NetKAN](https://github.com/Wobbly-CWAN/CWAN-NetKAN) (it needs Pillow: `pip install -r scripts/requirements.txt`).
- Repos in the Wobbly-CWAN org are read automatically. For a repo anywhere else, add `media/<YourModId>/` to your CWAN-NetKAN pull request: either the images themselves, or a `links.yml` with their raw URLs (see CWAN-NetKAN's README).
- Only add images you're allowed to share. CWAN keeps converted copies in [Wobbly-CWAN/CWAN-media](https://github.com/Wobbly-CWAN/CWAN-media).

## A manual (optional)

Most mods don't need one: the short description and the screenshots are enough. If yours has more to explain, write a manual.

- Make a `docs/` folder in this repo. Put `README.md` in it as the start page, and more `.md` pages next to it if you need them.
- Each page starts with a `# Title`. On the start page, list the other pages as links, in the order you want them: `[Kick and ban](kick-and-ban.md)`.
- Pictures go in `docs/images/` and are linked like this: `![The Server window](images/server-window.png)`. PNG and JPEG work best.
- Write plain Markdown. HTML tags are shown as text, and pictures from other websites are left out.
- Tell CWAN where it is. In your `.netkan`, under `resources:`, add `manual: https://github.com/YOUR-GITHUB-NAME/YOUR-REPO/tree/HEAD/docs`.

Players then get a Manual link in CWAN, and the CWAN website shows your pages under your mod. The website uses the pages from your newest release, so a change to the manual shows up after your next release. Each page says that you wrote it and links back to your repo.

Write for players, not for programmers. Building and testing notes stay in this README.

## Submit to CWAN

`ExampleMod.netkan` is your mod's catalog entry, with a comment on each part you may want to change. When your first release's `catalog` job is green, open a pull request to [Wobbly-CWAN/CWAN-NetKAN](https://github.com/Wobbly-CWAN/CWAN-NetKAN) that adds the file under `NetKAN/`. Submit only your own mod, or one whose author agreed. On your first pull request a maintainer has to start the checks, so nothing happens until someone has seen it. After it's merged, new releases are picked up automatically.

If a later version needs a newer toolkit, change `min_version` in CWAN-NetKAN's copy of the file too. If you ever want your mod taken off CWAN, ask in CWAN-NetKAN's issues.

## This repo's own CI

`template-ci.yml` runs only in the template repository. It does what a new author does, on Windows and Linux: build, rename, build again, make the zips, and run `netkan` on them for a user's and an organisation's repo (`tools/fake_github.py` plays GitHub). It also builds the sample against the toolkit's current `main`.

## License

The template is [0BSD](LICENSE): do whatever you want with it, no attribution needed. Your mod can use any license. If you change it, update the `license` field in your `.netkan` too (CWAN accepts SPDX-style names such as `MIT`, `0BSD`, `LGPL-3.0`, `GPL-3.0`, and `restricted` for a closed license).

ModdingToolkit itself is LGPL-3.0. Referencing it from a mod with a different license is fine, because mods link to the toolkit's DLL rather than copying its code.
