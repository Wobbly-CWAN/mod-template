using System.Collections;
using BepInEx;
using BepInEx.Bootstrap;
using ExampleMod;
using ModdingToolkit;
using ModdingToolkit.Testing;

namespace ExampleModSelfTest
{
    // Never released. The toolkit's runner starts the game, loads a save slot, runs WorldChecks and quits.
    [BepInPlugin("yourname.examplemodselftest", "ExampleModSelfTest", "0.0.1")]
    [BepInDependency("cwan.moddingtoolkit")]
    // Soft, so a mod that failed to load is a FAIL line below instead of a silent skip of the whole test.
    [BepInDependency("yourname.examplemod", BepInDependency.DependencyFlags.SoftDependency)]
    public class SelfTest : SelfTestPlugin
    {
        protected override IEnumerator WorldChecks()
        {
            bool loaded = Chainloader.PluginInfos.ContainsKey("yourname.examplemod");
            Check("ExampleMod is loaded", loaded);
            if (!loaded) yield break;

            Check("its main menu patch group is on and the patch ran", Plugin.MenuPatchOn && Plugin.MainMenuStarts > 0,
                $"on={Plugin.MenuPatchOn}, menu starts={Plugin.MainMenuStarts}");

            // The greeting goes out once a local player exists after the island loads.
            yield return WaitFor(() => Plugin.Greeting != null, 30f);
            Check("the greeting reached the player's feed", Plugin.Greeting == ModSendResult.RanHere, $"result={Plugin.Greeting}");
        }
    }
}
