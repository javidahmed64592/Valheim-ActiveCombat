using System.IO;

using ActiveCombat.Core;

using BepInEx.Configuration;
using BepInEx.Logging;

using Xunit;

namespace ActiveCombat.Tests;

public class ConfigMigrationTests
{
    private const string OldFile = """
        [Skills]

        ## How steep it is.
        # Setting type: Single
        # Default value: 1.5
        Untouched = 1.5

        # Setting type: Single
        # Default value: 1.5
        Changed = 1.2

        # Setting type: Single
        # Default value: 1.50
        SameDefault = 1.5

        # Setting type: String
        # Default value: Weapon
        Renamed = Weapon
        """;

    static ConfigMigrationTests()
    {
        _ = typeof(ActiveCombatPlugin).GetProperty("Log", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
            .GetSetMethod(nonPublic: true).Invoke(null, [new ManualLogSource("ActiveCombat.Tests")]);
    }

    [Fact]
    public void ASettingLeftAtTheOldDefaultTakesTheNewOne()
    {
        ConfigFile config = Migrate(out ConfigEntry<float> untouched, out _, out _);

        Assert.Equal(1.4f, untouched.Value);
        Assert.Contains("Untouched = 1.4", File.ReadAllText(config.ConfigFilePath));
    }

    [Fact]
    public void ASettingSomeoneChangedStaysTheirs()
    {
        _ = Migrate(out _, out ConfigEntry<float> changed, out _);

        Assert.Equal(1.2f, changed.Value);
    }

    [Fact]
    public void ADefaultOnlyWrittenDifferentlyHasNotChanged()
    {
        _ = Migrate(out _, out _, out ConfigEntry<float> sameDefault);

        Assert.Equal(1.5f, sameDefault.Value);
    }

    [Fact]
    public void ANewFileHasNothingToMove()
    {
        ConfigFile config = TestEnvironment.NewConfig();
        ConfigMigration.ReadSavedDefaults(config);
        ConfigEntry<float> setting = config.Bind("Skills", "Untouched", 1.4f);

        ConfigMigration.MoveOldDefaults(config);

        Assert.Equal(1.4f, setting.Value);
    }

    /// <summary>Loads the old file the way the plugin does, with new defaults of 1.4 for the first two settings.</summary>
    private static ConfigFile Migrate(out ConfigEntry<float> untouched, out ConfigEntry<float> changed, out ConfigEntry<float> sameDefault)
    {
        string path = TestEnvironment.NewConfig().ConfigFilePath;
        File.WriteAllText(path, OldFile);
        ConfigFile config = new(path, saveOnInit: false);

        ConfigMigration.ReadSavedDefaults(config);
        untouched = config.Bind("Skills", "Untouched", 1.4f);
        changed = config.Bind("Skills", "Changed", 1.4f);
        sameDefault = config.Bind("Skills", "SameDefault", 1.5f);
        ConfigMigration.MoveOldDefaults(config);
        return config;
    }
}
