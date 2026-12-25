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
    public const string PluginVersion = "0.9.1";

    internal static BepInEx.Logging.ManualLogSource Log { get; private set; }

    private Harmony _harmony;

    private void Awake()
    {
        Log = Logger;
        ConfigMigration.ReadSavedDefaults(Config);
        CombatConfig.Bind(Config);
        CommandManager.Instance.AddConsoleCommand(new TestKitCommand());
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

    /// <summary>
    /// Binds the movesets and stances once every plugin's Awake has run, so the weapon classes and animations other
    /// mods add through <see cref="Api.ActiveCombatApi"/> are part of them. The config is watched from then on; a mod
    /// that adds a weapon class watches its own file.
    /// </summary>
    private void Start()
    {
        Movesets.Movesets.BindConfig(Config);
        Stances.BindConfig(Config);
        Movesets.Movesets.RemoveOldEntries(Config);
        ConfigMigration.MoveOldDefaults(Config);
        ConfigReload.Watch(this, Logger);
    }

    private void OnDestroy()
    {
        ConfigReload.Stop();
        CharacterContacts.Unsubscribe();
        WeightClasses.Unsubscribe();
        _harmony?.UnpatchSelf();
    }
}
