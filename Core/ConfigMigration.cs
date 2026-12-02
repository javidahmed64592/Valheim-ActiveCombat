using System;
using System.Collections.Generic;
using System.IO;

using BepInEx.Configuration;

namespace ActiveCombat.Core;

/// <summary>
/// <para>
/// Brings an existing config up to new defaults. BepInEx keeps every saved value, so a setting whose default changed
/// would otherwise keep the old default for anyone who already had the file. A setting someone changed is theirs and
/// stays as they set it; one still at the old default moves to the new one.
/// </para>
/// <para>
/// The old defaults come from the file itself: BepInEx writes each setting's default above it. They're read before
/// anything is bound, because binding saves the file with the new defaults.
/// </para>
/// </summary>
internal static class ConfigMigration
{
    private const string DefaultPrefix = "# Default value:";

    /// <summary>The default each setting had in the version that last wrote the file.</summary>
    private static Dictionary<ConfigDefinition, string> _savedDefaults;

    /// <summary>Before anything is bound: reads the defaults the file was written with.</summary>
    public static void ReadSavedDefaults(ConfigFile config)
    {
        _savedDefaults = [];
        if (!File.Exists(config.ConfigFilePath))
        {
            return;
        }

        string section = null;
        string savedDefault = null;
        foreach (string raw in File.ReadAllLines(config.ConfigFilePath))
        {
            string line = raw.Trim();
            if (line.StartsWith("[", StringComparison.Ordinal) && line.EndsWith("]", StringComparison.Ordinal))
            {
                section = line.Substring(1, line.Length - 2);
                savedDefault = null;
            }
            else if (line.StartsWith(DefaultPrefix, StringComparison.Ordinal))
            {
                savedDefault = line.Substring(DefaultPrefix.Length).Trim();
            }
            else if (line.Length > 0 && !line.StartsWith("#", StringComparison.Ordinal))
            {
                int equals = line.IndexOf('=');
                if (equals > 0 && section != null && savedDefault != null)
                {
                    _savedDefaults[new ConfigDefinition(section, line.Substring(0, equals).Trim())] = savedDefault;
                }

                savedDefault = null;
            }
        }
    }

    /// <summary>
    /// Once everything is bound: every setting still at the default it was saved with, where that default has since
    /// changed, takes the new default.
    /// </summary>
    public static void MoveOldDefaults(ConfigFile config)
    {
        if (_savedDefaults == null)
        {
            return;
        }

        List<ConfigEntryBase> moved = [];
        foreach (KeyValuePair<ConfigDefinition, ConfigEntryBase> pair in config)
        {
            ConfigEntryBase entry = pair.Value;
            if (_savedDefaults.TryGetValue(pair.Key, out string oldDefault)
                && !Same(entry, oldDefault, entry.DefaultValue) && Same(entry, oldDefault, entry.BoxedValue))
            {
                moved.Add(entry);
            }
        }

        _savedDefaults = null;
        if (moved.Count == 0)
        {
            return;
        }

        bool save = config.SaveOnConfigSet;
        config.SaveOnConfigSet = false;
        foreach (ConfigEntryBase entry in moved)
        {
            entry.BoxedValue = entry.DefaultValue;
        }

        config.SaveOnConfigSet = save;
        config.Save();
        ActiveCombatPlugin.Log.LogInfo($"Moved {moved.Count} {(moved.Count == 1 ? "setting" : "settings")} left at an old default to the new default.");
    }

    /// <summary>The saved text and the value are the same setting, compared as the entry's type.</summary>
    private static bool Same(ConfigEntryBase entry, string saved, object value)
    {
        string text = TomlTypeConverter.ConvertToString(value, entry.SettingType);
        if (string.Equals(saved, text, StringComparison.Ordinal))
        {
            return true;
        }

        try
        {
            return Equals(TomlTypeConverter.ConvertToValue(saved, entry.SettingType), value);
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }
}
