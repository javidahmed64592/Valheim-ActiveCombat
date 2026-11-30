using ActiveCombat.Core;
using ActiveCombat.DualWield;
using ActiveCombat.Movement;
using ActiveCombat.Movesets;

using BepInEx;

using HarmonyLib;

using Jotunn.Managers;
using Jotunn.Utils;

namespace ActiveCombat;

[BepInPlugin(PluginGUID, PluginName, PluginVersion)]
[BepInDependency(Jotunn.Main.ModGuid)]
[NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
public class ActiveCombatPlugin : BaseUnityPlugin
{
    public const string PluginGUID = "javidahmed64592.activecombat";
    public const string PluginName = "Active Combat";
    public const string PluginVersion = "0.5.0";

    internal static BepInEx.Logging.ManualLogSource Log { get; private set; }

    private Harmony _harmony;

    private void Awake()
    {
        Log = Logger;
        CombatConfig.Bind(Config);
        Movesets.Movesets.BindConfig(Config);
        Stances.BindConfig(Config);
        CommandManager.Instance.AddConsoleCommand(new TestKitCommand());
        CommandManager.Instance.AddConsoleCommand(new ReloadConfigCommand(Config));
        CommandManager.Instance.AddConsoleCommand(new PlayAnimationCommand());
        Translations.Load();

        // Every part of the mod can turn off on its own, so there is no core for PatchAll to fail on.
        _harmony = new Harmony(PluginGUID);
        _ = SafePatcher.PatchAll(_harmony, Config, Logger);
        if (SafePatcher.IsOn(CharacterContacts.Feature))
        {
            CharacterContacts.Subscribe();
        }

        WeightClasses.Subscribe();
    }

    private void OnDestroy()
    {
        CharacterContacts.Unsubscribe();
        WeightClasses.Unsubscribe();
        _harmony?.UnpatchSelf();
    }
}
