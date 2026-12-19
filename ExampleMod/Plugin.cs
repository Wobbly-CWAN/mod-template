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
    // The attributes go on the concrete class (BepInEx does not read them from a base class).
    // TOOLKIT_MIN comes from <ToolkitVersion> in the csproj, written the way each edition's BepInEx reads a minimum.
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    [BepInDependency(ModdingToolkitPlugin.PluginGuid, MyPluginInfo.TOOLKIT_MIN)]
    [TestedGameVersions("1.2.0.0")] // one to four parts; a warning is logged when the game differs
    public class Plugin : ToolkitMod
    {
        internal static Plugin Instance { get; private set; }

        // What the example did, so ExampleModSelfTest can check it.
        internal static int MainMenuStarts { get; private set; }
        internal static bool MenuPatchOn => Instance?._menuPatch != null && Instance._menuPatch.Active;
        internal static ModSendResult? Greeting { get; private set; }

        private ConfigEntry<bool> _greet;
        private PatchGroup _menuPatch;

        // The toolkit sets up logging in the constructor, so you can use Awake freely.
        private void Awake()
        {
            Instance = this;
            _greet = BindConfig("General", "Greet", true, "Show a greeting in the feed when you enter the island.");
            // A patch group: its own Harmony instance. If the game no longer has what it patches, only this
            // group is off (the toolkit shows it on the mod's settings page) and the rest of the mod runs.
            // Types are looked up by name, so you need no game references.
            _menuPatch = ModPatches.Group(this, "MainMenu", g =>
                g.Harmony.Patch(g.Method("UIMainMenu", "Start"),
                    postfix: new HarmonyMethod(typeof(Plugin), nameof(AfterMainMenuStart))));
            if (!_menuPatch.Active) Log.LogWarning("Main menu patch is off: " + _menuPatch.Error);

            Log.LogInfo($"Running on game {GameInfo.Version} ({GameInfo.Flavour})");
        }

        protected override void OnModLoaded()
        {
            // World lifecycle: Loaded fires once a world's scenes are in; Unloading before it goes.
            ModWorld.Loaded += kind =>
            {
                if (ModWorld.IsFreeRoam && _greet.Value) StartCoroutine(Greet());
            };
        }

        private static void AfterMainMenuStart() => MainMenuStarts++;

        // The local players' characters can appear a moment after Loaded, so wait for one.
        private IEnumerator Greet()
        {
            for (float t = 0f; Net.LocalPlayers.Count == 0 && t < 30f; t += Time.unscaledDeltaTime)
                yield return null;
            if (Net.LocalPlayers.Count == 0) yield break;
            Greeting = ModNotify.Show(this, Net.LocalPlayers[0], ModNotifyPlace.Feed, "Hello from ExampleMod!");
            Log.LogInfo("Greeting: " + Greeting);
        }
    }
}
