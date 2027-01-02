# Working on this mod

<!-- template-only:start -->
This is still the unrenamed template. Before you write any code, ask the person for a mod name and their GitHub owner and repo, then run `dotnet msbuild tools/rename.proj -p:ModName=<Name> -p:ModRepo=<owner>/<repo>` (README, "Rename it"). It works once, so check the name with them first.
<!-- template-only:end -->

ExampleMod is a mod for the game Wobbly Life (Unity 2022.3). It's a BepInEx plugin built on [ModdingToolkit](https://github.com/Wobbly-CWAN/ModdingToolkit), a library that wraps the game: worlds, players, menus, settings, messages, networking. One project builds two editions: Steam (Mono, `net472`) and PC Game Pass (IL2CPP, `net6.0`).

## Commands

| To | Run, from the repo root |
|---|---|
| Build both editions | `dotnet build -c Release` |
| Copy it into a modded game | `dotnet build ExampleMod/ExampleMod.csproj -c Release -t:Deploy -p:Edition=Steam -p:GameDir="<modded instance>"` |
| Make the release zips and check the `.netkan` | `dotnet build ExampleMod/ExampleMod.csproj -c Release -t:CwanPack` |

A build needs the .NET SDK 8 or newer and no game files. A change is ready when `dotnet build -c Release` gives no errors and no `CWAN` warnings. You can't see the game from here: say what the person should do in the game to test it, and which line to look for in `<modded instance>/BepInEx/LogOutput.log`.

## Rules

1. **Toolkit first.** Look in the table below before writing a Harmony patch or searching the scene. Patch the game only when the toolkit has nothing for it.
2. **Don't guess game members.** Class, method and field names of the game come from its own DLLs, not from memory or from other games. Look them up (next section). If you can't, stop and ask the person to look, and say what you need.
3. **Don't guess toolkit members either.** The names are in the package's XML docs: `~/.nuget/packages/wobblycwan.moddingtoolkit/<ToolkitVersion>/lib/net472/ModdingToolkit.xml` (on Windows, under `%USERPROFILE%\.nuget\packages`).
4. **Keep the plugin class's shape.** It derives from `ToolkitMod`, and `[BepInPlugin]`, `[BepInDependency]`, `[TestedGameVersions]` and `[ModNetwork]` stay on that class. Set things up in `Awake`. Log with `Log`.
5. **Patch inside `ModPatches.Group`**, one group per feature, with `g.Method(...)` and `g.Patch(...)`. If a game update renames the target, only that group switches off. No transpilers: they can't work on Game Pass.
6. **Write code that runs on both editions.** Fix the `CWAN001` to `CWAN006` warnings, don't silence them; each one names the fix ([list](https://github.com/Wobbly-CWAN/WobblyCWAN.Sdk#analyzer)). Edition-only files go in a folder named `Mono/` or `Il2Cpp/`.
7. **Split screen and online are normal.** There can be several local players (`Net.LocalPlayers`), so don't assume one. Game rules are decided on the host (`Net.IsAuthority`); clients ask it over a channel.
8. **Read keys with `Input.GetKeyDown`** and skip them while `ModNotify.IsTyping` (the toolkit's console and text boxes; it doesn't cover other mods' text boxes). The keyboard belongs to local player 1, `player.IsPrimary`. BepInEx's `KeyboardShortcut.IsDown()` ignores the press while any other key is held, such as W.
9. **Text on screen is ASCII or Latin-1.** The game's font shows anything else, emoji included, as `?`.
10. **Clean up what you add to the world.** Put objects in a `ModScope`, or remove them in `ModWorld.Unloading`.

These have to match, and a mismatch often builds fine and fails later:

- The name `ExampleMod`: the project folder and file, `AssemblyName`, the namespace, `project` and `mod-id` in `.github/workflows/build.yml`, and `identifier`, `find` and `asset_match` in `ExampleMod.netkan`.
- `<ToolkitVersion>` in the csproj and `min_version` in the `.netkan`. Keep both at the latest toolkit, with the same number in both, and never add a maximum.
- `[ModNetwork]` in `Plugin.cs` and `x_cwan_network` in the `.netkan`.

Don't change `BepInExPluginGuid` after the first release: players' settings files are named after it. Never commit game DLLs or decompiled game code.

## Finding game members

Reference the assembly in the csproj, then the compiler checks every name:

```xml
<ItemGroup>
  <GameReference Include="Game;HawkNetworking" />
</ItemGroup>
```

After a build, the Steam edition's assemblies are in `~/.nuget/packages/wobblylife.gamelibs/`. They have the members and no method bodies. To read what a method does, open `<modded instance>/Wobbly Life_Data/Managed/Game.dll` in ILSpy (`dotnet tool install -g ilspycmd`, then `ilspycmd -t <TypeName> <path to Game.dll>`).

## What to use for what

Everything is in the `ModdingToolkit` namespace, and `this` is the plugin.

| Task | Use |
|---|---|
| Show a message | `ModNotify.Show(this, player, ModNotifyPlace.Feed, "text")`; also `ModNotifyPlace.Center` and `ModNotifyPlace.UpperCenter` |
| Ask the player to choose | `ModNotify.Prompt(this, player, "Title", "Text", new[] { "Yes", "No" }, answer => { })` |
| Ask the player to type | `ModNotify.Input(this, player, "Name> ", answer => { })` |
| A setting for this PC | `BindConfig("Section", "Key", defaultValue, "What it does")` |
| Show settings in the game | `ModSettings.AddPage(this, "Title", page => page.Toggle("Label", entry))`, or `ModSettings.AddConfig(this)` for all of them |
| A setting per world | `WorldConfig.For(this).Bind("Section", "Key", defaultValue, "What it does")` and `ModSettings.AddWorldPage` |
| Off until switched on in a world | `WorldConfig.For(this).UseActivation()`, then check `ActiveHere` |
| React to a key | `Input.GetKeyDown(key)` in `Update`, with `!ModNotify.IsTyping` |
| An entry in the in-game Mods menu (Tab) | `ModMenu.Add(this, "Title", page => page.AddButton("Label", () => { }))` |
| A window of your own | `ModUI.OpenWindow(this, player, "Title", page => { })` |
| Show which keys work | `ModHints.Set(this, player, "Title", new[] { new ModHint(KeyCode.G, "Drop") }, false)`, and `ModHints.Clear(this, player)` when they stop working. It only shows them |
| Know when a world loads or goes | `ModWorld.Loaded`, `ModWorld.Unloading`, `ModWorld.IsFreeRoam`, `ModWorld.Kind` |
| Run a game mode | On the host: `var hold = ModGameMode.Begin(this, new ModGameModeOptions { Name = "Race" }, out var whyNot)`, and `hold.Dispose()` ends it. Cheats are off while it runs |
| Step back while another mod's game mode runs | `StepBackInGameModes("my-feature")` on your per-world file, or ask `ModGameMode.Allows("my-feature")` and listen to `ModGameMode.Changed` |
| A clock and text at the top of the screen | `ModHud.Show(this, player, new ModHudCard { Text = "Sprint", SecondsLeft = 60 })` and `ModHud.Clear(this, player)`. `ModHud.CanShow(player)` answers `Yes`, `No` or `NotYet` (ask again in a second) for that player's PC. Vanilla players (who play without mods) see nothing |
| The players | `Net.LocalPlayers` (this PC), `Net.Players` (everyone); `player.Name`, `player.Position`, `player.IsLocal` |
| The game's own player object | `player.GameController`, typed `object`; cast it with `ModInterop.As<PlayerController>(...)` and a reference to `Game` |
| Move a player | On the host: `player.Teleport(this, position, null, landOnFeet: true, done: result => { })`. `position` is where the feet go |
| Put a player into a vehicle, or swap vehicles | On the host: `player.EnterVehicle(this, vehicle, ModVehicleSeat.Any, result => { })`, `ModVehicles.MovePlayers(this, oldVehicle, newVehicle, result => { })`. Go on with `result.Vehicle`, because the game may replace the one you passed |
| Take everyone to the empty world and back | On the host: `ModEmptyWorld.Go(this)` and `ModEmptyWorld.Leave(this)`, if `ModEmptyWorld.Available`. The returned `ModWorldTrip` says why not. `ModEmptyWorld.OfferStart(this, player => null)` picks where players start there |
| Something to press F on | `ModInteract.Add(this, "name", gameObject, player => { }, new ModInteractOptions { Prompt = p => "Open" })` |
| An icon on the map | `ModMap.Add(this, "name", position, ModMap.GameSprite("spriteName"))` |
| Time of day | `ModTime.TimeOfDay`, `ModTime.IsDay`, `ModTime.DayChanged` |
| Talk to other players' copies of the mod | `var channel = Net.Channel(this)`, `channel.On(1, message => { })`, `channel.ToHost(1, w => w.Write(5))`, `channel.ToClients(1, w => w.Write(5))` |
| Check or refuse a game RPC | `ModRpc.Guard<TBehaviour>("HandlerName", (behaviour, call) => true)` |
| Patch a game method | `ModPatches.Group(this, "Name", g => g.Patch(g.Method("TypeName", "MethodName"), postfix: new HarmonyMethod(typeof(Plugin), nameof(After))))` |
| Listen to a game event | `ModInterop.Hook(this, owner, "eventName", handler)` |
| Add your own component | `ModInterop.AddComponent<T>(gameObject)`, not `gameObject.AddComponent<T>()` |
| Use a shader of your own | `ModAssets.LoadShader(this, "MyMod/Name")`, from `shaders.2022.3.bundle` built into the DLL ([how to make it](https://wobbly-cwan.github.io/mod-development/shaders.html)). It can be null |
| Objects that go away with the world | `ModScope.Begin(this, "name")`, then `scope.Add(gameObject)` and `scope.OnEnd(() => { })` |
| Run code that may throw | `ModSafe.Run(this, "what", () => { })`; it logs each failure once |
| A console command (F6) | `ModConsole.Add(this, "name", "help text", call => call.Reply("done"))` |
| Lines on the debug screen (F3) | `DebugScreen.AddSection(this, "Title", () => new[] { "line" })` |
| Give or take money | `player.AddMoney(this, 100)`, for this PC's players only (`player.IsLocal`). Giving money switches achievements off for good in that world, so ask the player first |
| Make a player pay | On the host, if `player.CanTakeMoney`: `player.TakeMoney(this, 50, result => { })` takes all of it or nothing. Only `ModMoneyStatus.Done` means paid. A player on another PC needs ModdingToolkit 0.8.0 or later there |
| Save now, or back up the world | `ModSaves.SaveNow(this, saved => { })`, `ModSaves.BackupMyWorld(this, "reason")` |
| A mod that makes progress easier | `Achievements.SwitchOffInThisWorld(this, "reason")` on the host. It's permanent for that world, so ask the player first |

More on each: [ModdingToolkit's README](https://github.com/Wobbly-CWAN/ModdingToolkit#readme).

## Keys already taken

- **The game, on foot:** W A S D, Space, Shift, X, F, Q, E, M, Tab, 1, 2, 3, Esc, Home.
- **The game, in vehicles and the free camera:** R, C, V, B, Ctrl, F1. F5 is its debug overlay.
- **ModdingToolkit:** F2, F3, F6. F1 is also BepInEx's ConfigurationManager.
- **Free letters:** G H I J K L N O P T U Y Z.
