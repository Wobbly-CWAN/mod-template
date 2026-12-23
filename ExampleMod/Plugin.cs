using System.Collections;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using ModdingToolkit;
using UnityEngine;

// Lets the self-test project read the internal members below. Delete it if you drop the self-test.
[assembly: InternalsVisibleTo("ExampleModSelfTest")]

namespace ExampleMod
{
    // Press H in the world to see a message. The mod's page under Mods has a switch and the key.
    //
    // The attributes go on the concrete class (BepInEx does not read them from a base class).
    // TOOLKIT_MIN comes from <ToolkitVersion> in the csproj, written the way each edition's BepInEx reads a minimum.
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    [BepInDependency(ModdingToolkitPlugin.PluginGuid, MyPluginInfo.TOOLKIT_MIN)]
    [TestedGameVersions("1.2.0.0")] // one to four parts; a warning is logged when the game differs
    [ModNetwork(NetworkSide.Local)] // who needs the mod online; keep x_cwan_network in the netkan the same
    public class Plugin : ToolkitMod
    {
        // Letters the game, the toolkit and the CWAN mods leave free (checked on game 1.2).
        private static readonly KeyCode[] FreeKeys = { KeyCode.G, KeyCode.H, KeyCode.J, KeyCode.K, KeyCode.L, KeyCode.N, KeyCode.U };

        internal static Plugin Instance { get; private set; }

        // What the example did, so ExampleModSelfTest can check it.
        internal static int MainMenuStarts { get; private set; }
        internal static bool MenuPatchOn => Instance?._menuPatch != null && Instance._menuPatch.Active;
        internal static ModSendResult? Greeting { get; private set; }

        private ConfigEntry<bool> _sayHello;
        private ConfigEntry<KeyCode> _key;
        private PatchGroup _menuPatch;

        // The toolkit sets up logging in the constructor, so you can use Awake freely.
        private void Awake()
        {
            Instance = this;

            // Settings live in BepInEx/config/<your GUID>.cfg. The page puts them in the game: Mods, "All worlds".
            _sayHello = BindConfig("General", "SayHello", true, "Say hello when the key is pressed.");
            _key = BindConfig("General", "Key", KeyCode.H, "The key that says hello.");
            ModSettings.AddPage(this, MyPluginInfo.PLUGIN_NAME, page =>
            {
                page.Toggle("Say hello", _sayHello);
                page.Choice("Key", _key, FreeKeys);
            });

            // A patch group: its own Harmony instance. If the game no longer has what it patches, only this
            // group is off (the toolkit shows it on the mod's settings page) and the rest of the mod runs.
            // Types are looked up by name, so you need no game references.
            _menuPatch = ModPatches.Group(this, "MainMenu", g =>
                g.Patch(g.Method("UIMainMenu", "Start"),
                    postfix: new HarmonyMethod(typeof(Plugin), nameof(AfterMainMenuStart))));
            if (!_menuPatch.Active) Log.LogWarning("Main menu patch is off: " + _menuPatch.Error);

            Log.LogInfo($"Running on game {GameInfo.Version} ({GameInfo.Flavour})");
        }

        protected override void OnModLoaded()
        {
            // World lifecycle: Loaded fires once a world's scenes are in; Unloading before it goes.
            ModWorld.Loaded += kind =>
            {
                if (ModWorld.IsFreeRoam && _sayHello.Value) StartCoroutine(ShowHint());
            };
        }

        private void Update()
        {
            // Input.GetKeyDown, not BepInEx's KeyboardShortcut.IsDown(): that one ignores the press while any other
            // key is held, so it fails while the player walks. IsTyping: the toolkit's
            // console or a toolkit text box has the keyboard. It doesn't know about other mods' text boxes.
            if (!_sayHello.Value || !Input.GetKeyDown(_key.Value) || ModNotify.IsTyping || !ModWorld.IsFreeRoam) return;
            Say("Hello from " + MyPluginInfo.PLUGIN_NAME + "!");
        }

        private static void AfterMainMenuStart() => MainMenuStarts++;

        // The local players' characters can appear a moment after Loaded, so wait for one.
        private IEnumerator ShowHint()
        {
            for (float t = 0f; Net.LocalPlayers.Count == 0 && t < 30f; t += Time.unscaledDeltaTime)
                yield return null;
            Say("Press " + _key.Value + " to say hello.");
        }

        // Local player 1: the game gives the keyboard to no one else in split screen.
        private void Say(string text)
        {
            if (Net.LocalPlayers.Count == 0) return;
            Greeting = ModNotify.Show(this, Net.LocalPlayers[0], ModNotifyPlace.Feed, text);
            Log.LogInfo($"\"{text}\": {Greeting}");
        }
    }
}
