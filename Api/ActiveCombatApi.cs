using System;
using System.Text.RegularExpressions;

using ActiveCombat.Movesets;
using ActiveCombat.Progression;

using BepInEx.Configuration;

namespace ActiveCombat.Api;

/// <summary>
/// <para>
/// For other mods that make ActiveCombat work with the weapons a gear mod adds: give its weapons a moveset class, add
/// classes of their own, let movesets use the gear mod's attack animations, and give its skills ActiveCombat's
/// progression.
/// </para>
/// <para>
/// Call it from your plugin's Awake, with <c>[BepInDependency(ActiveCombatPlugin.PluginGUID)]</c> on the plugin.
/// ActiveCombat binds every moveset in its own Start, after all plugins' Awake, so the animations you add are offered
/// in every moveset's Animation setting, built-in classes included. Your plugin also needs
/// <c>[BepInDependency(Jotunn.Main.ModGuid)]</c>, since Jotunn only syncs the settings of plugins that depend on it.
/// </para>
/// </summary>
public static class ActiveCombatApi
{
    /// <summary>The names of the built-in weapon classes, for <see cref="SetWeaponClass"/>.</summary>
    public static readonly string[] BuiltInClasses =
    [
        "Fists", "Knives", "DualKnives", "Swords", "Greatswords", "Axes", "DualAxes", "Battleaxes", "Maces", "Sledges",
        "Spears", "Atgeirs",
    ];

    private static readonly Regex ClassName = new("^[A-Za-z][A-Za-z0-9]*$");

    /// <summary>
    /// <para>
    /// Adds a weapon class with its own moveset. Its attacks get config sections in <paramref name="config"/> (your
    /// plugin's Config), named like the built-in ones: <c>[Moveset.&lt;name&gt;.Sprint]</c>, <c>.Roll</c>,
    /// <c>.Jump</c> and <c>.Counter</c>. Jump attacks become plunges from a height, as for every class. Weapons join
    /// the class through <see cref="SetWeaponClass"/>.
    /// </para>
    /// </summary>
    /// <param name="config">The config file the moveset is saved in, normally your plugin's Config.</param>
    /// <param name="definition">The class: its name, starting moveset, weight and dual wielding.</param>
    /// <exception cref="ArgumentNullException">No config file or definition given.</exception>
    /// <exception cref="ArgumentException">
    /// The name isn't valid or a class with it exists already, or <see cref="WeaponClassDefinition.DualWieldAs"/>
    /// isn't one of Swords, Axes, Maces, Knives or Spears.
    /// </exception>
    public static void AddWeaponClass(ConfigFile config, WeaponClassDefinition definition)
    {
        if (config == null)
        {
            throw new ArgumentNullException(nameof(config));
        }

        if (definition == null)
        {
            throw new ArgumentNullException(nameof(definition));
        }

        string name = definition.Name;
        if (name == null || !ClassName.IsMatch(name) || name.Equals(WeaponClass.None.Name, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"'{name}' isn't a valid weapon class name: use letters and digits, starting with a letter.", nameof(definition));
        }

        WeaponClass dualWieldAs = null;
        if (!string.IsNullOrEmpty(definition.DualWieldAs))
        {
            dualWieldAs = Array.Find(WeaponClass.OneHanded, weapon => weapon == WeaponClass.Named(definition.DualWieldAs))
                ?? throw new ArgumentException($"{name} can't be dual wielded as '{definition.DualWieldAs}': use Swords, Axes, Maces, Knives or Spears.", nameof(definition));
        }

        WeaponClass added = WeaponClass.Add(name, definition.MovementModifier, dualWieldAs);
        Movesets.Movesets.AddClass(config, added, [definition.Sprint, definition.Roll, definition.Jump, definition.Counter],
            definition.TestKitPrefab);
    }

    /// <summary>
    /// Gives every item made from the prefab the weapon class with this name, built-in (see
    /// <see cref="BuiltInClasses"/>) or added with <see cref="AddWeaponClass"/>, in place of the class its skill and
    /// attack would get. The class may be added later; a name no mod adds is logged once and ignored.
    /// </summary>
    /// <param name="prefab">The item's prefab name, such as <c>SledgeIron</c>.</param>
    /// <param name="className">The weapon class's name.</param>
    /// <exception cref="ArgumentException">No prefab or class name given.</exception>
    public static void SetWeaponClass(string prefab, string className)
    {
        if (string.IsNullOrEmpty(prefab))
        {
            throw new ArgumentException("No prefab name given.", nameof(prefab));
        }

        if (string.IsNullOrEmpty(className))
        {
            throw new ArgumentException("No weapon class given.", nameof(className));
        }

        WeaponClasses.Set(prefab, className);
    }

    /// <summary>
    /// <para>
    /// Lets movesets use attack animations another mod plays itself, such as a gear mod that swaps the player's
    /// animator when it sees its own trigger names. Without this, ActiveCombat only accepts triggers the player's
    /// animator has, and an attack with any other animation falls back to the weapon's own.
    /// </para>
    /// <para>
    /// Only add triggers the other mod really handles: ActiveCombat can't check them, so a wrong one is an attack
    /// whose animation never plays.
    /// </para>
    /// </summary>
    public static void AddAnimations(params string[] triggers)
    {
        if (triggers == null)
        {
            return;
        }

        if (MovesetAnimations.Add(triggers) > 0 && Movesets.Movesets.IsBound)
        {
            ActiveCombatPlugin.Log.LogWarning("Animations were added after ActiveCombat's movesets were bound, so the "
                + "Animation settings don't offer them. Add them in your plugin's Awake.");
        }
    }

    /// <summary>
    /// Gives a skill another mod added ActiveCombat's progression: experience scaled by the damage dealt, the level
    /// curve and the death penalty that combat skills get.
    /// </summary>
    public static void AddCombatSkill(Skills.SkillType skill)
    {
        CombatSkills.Add(skill);
    }

    /// <summary>
    /// Whether the character is the local player in one of ActiveCombat's moveset or dual-wield stance attacks.
    /// ActiveCombat sets the animation speed of those, so a mod that changes attack speed should leave them alone.
    /// </summary>
    public static bool IsMovesetAttack(Character character)
    {
        return MovesetMotion.IsRunning(character);
    }
}
