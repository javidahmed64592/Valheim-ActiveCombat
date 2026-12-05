using System;
using System.Collections.Generic;

namespace ActiveCombat.Movesets;

/// <summary>
/// A class of melee weapon with its own moveset. The built-in classes cover the game's weapons, told apart by skill,
/// hands and primary attack; other mods add their own through <see cref="Api.ActiveCombatApi"/>. Bows, crossbows,
/// staffs, tools and torches have none.
/// </summary>
internal sealed class WeaponClass
{
    /// <summary>
    /// Every class by its name in upper case, so names differing only in case are the same class. Declared before the
    /// built-in classes, which add themselves to it.
    /// </summary>
    private static readonly Dictionary<string, WeaponClass> ByName = [];

    public static readonly WeaponClass None = new("None");
    public static readonly WeaponClass Fists = new("Fists");
    public static readonly WeaponClass Knives = new("Knives");
    public static readonly WeaponClass DualKnives = new("DualKnives");
    public static readonly WeaponClass Swords = new("Swords");
    public static readonly WeaponClass Greatswords = new("Greatswords");
    public static readonly WeaponClass Axes = new("Axes");
    public static readonly WeaponClass DualAxes = new("DualAxes");
    public static readonly WeaponClass Battleaxes = new("Battleaxes");
    public static readonly WeaponClass Maces = new("Maces");
    public static readonly WeaponClass Sledges = new("Sledges");
    public static readonly WeaponClass Spears = new("Spears");
    public static readonly WeaponClass Atgeirs = new("Atgeirs");

    /// <summary>The built-in classes a weapon can be dual wielded as.</summary>
    public static readonly WeaponClass[] OneHanded = [Swords, Axes, Maces, Knives, Spears];

    private WeaponClass(string name)
    {
        Name = name;
        ByName[name.ToUpperInvariant()] = this;
    }

    /// <summary>The class's name, as in its config sections, such as <c>[Moveset.Swords.Sprint]</c>.</summary>
    public string Name { get; }

    /// <summary>
    /// How much the class's weapons slow you, in place of their own movement modifier (−0.1 is 10% slower), or null
    /// to keep each weapon's own. Only for classes added by other mods; see <see cref="Movement.WeightClasses"/>.
    /// </summary>
    public float? MovementModifier { get; private set; }

    /// <summary>
    /// The built-in one-handed class whose stances, pose and sheath the class's one-handed weapons use when dual
    /// wielded: itself for swords, axes, maces, knives and spears, the class another mod chose for its own, or null when
    /// the class can't be dual wielded.
    /// </summary>
    public WeaponClass DualWieldAs { get; private set; }

    public override string ToString()
    {
        return Name;
    }

    /// <summary>The class with this name, ignoring case, or null.</summary>
    public static WeaponClass Named(string name)
    {
        return name != null && ByName.TryGetValue(name.ToUpperInvariant(), out WeaponClass found) ? found : null;
    }

    /// <summary>Adds a class from another mod. The name must be new.</summary>
    /// <exception cref="ArgumentException">There's already a class with this name.</exception>
    public static WeaponClass Add(string name, float? movementModifier, WeaponClass dualWieldAs)
    {
        return Named(name) != null
            ? throw new ArgumentException($"There's already a weapon class named {name}.", nameof(name))
            : new WeaponClass(name) { MovementModifier = movementModifier, DualWieldAs = dualWieldAs };
    }

    static WeaponClass()
    {
        foreach (WeaponClass weapon in OneHanded)
        {
            weapon.DualWieldAs = weapon;
        }
    }
}

internal static class WeaponClasses
{
    /// <summary>Classes other mods gave to items, by item prefab name.</summary>
    private static readonly Dictionary<string, string> ByPrefab = [];

    /// <summary>Class names given to items that turned out not to exist, so each is warned about once.</summary>
    private static readonly HashSet<string> Unknown = [];

    /// <summary>Gives every item made from this prefab the class with this name, whatever its skill and attack.</summary>
    public static void Set(string prefab, string className)
    {
        ByPrefab[prefab] = className;
    }

    /// <summary>
    /// The item's class: the one another mod gave its prefab if any, or else the built-in class its skill, hands and
    /// primary attack match. <paramref name="prefab"/> names the prefab for items not made from one yet (in ObjectDB).
    /// </summary>
    public static WeaponClass Of(ItemDrop.ItemData weapon, string prefab = null)
    {
        if (weapon == null)
        {
            return WeaponClass.None;
        }

        prefab ??= weapon.m_dropPrefab != null ? weapon.m_dropPrefab.name : null;
        if (prefab != null && ByPrefab.TryGetValue(prefab, out string name))
        {
            WeaponClass given = WeaponClass.Named(name);
            if (given != null)
            {
                return given;
            }

            if (Unknown.Add(name))
            {
                ActiveCombatPlugin.Log.LogWarning($"{prefab} was given the weapon class {name}, which no mod has added.");
            }
        }

        ItemDrop.ItemData.SharedData shared = weapon.m_shared;
        ItemDrop.ItemData.ItemType type = shared.m_itemType;
        if (type is ItemDrop.ItemData.ItemType.Torch or ItemDrop.ItemData.ItemType.Tool)
        {
            return WeaponClass.None;
        }

        bool twoHanded = type is ItemDrop.ItemData.ItemType.TwoHandedWeapon or ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft;
        string attack = shared.m_attack?.m_attackAnimation ?? "";
        return shared.m_skillType switch
        {
            Skills.SkillType.Unarmed => WeaponClass.Fists,
            Skills.SkillType.Knives => twoHanded ? WeaponClass.DualKnives : WeaponClass.Knives,
            Skills.SkillType.Swords when attack == "greatsword" => WeaponClass.Greatswords,
            Skills.SkillType.Swords when attack == "swing_longsword" => WeaponClass.Swords,
            Skills.SkillType.Axes when attack == "dualaxes" => WeaponClass.DualAxes,
            Skills.SkillType.Axes when attack == "battleaxe_attack" => WeaponClass.Battleaxes,
            Skills.SkillType.Axes when attack == "swing_axe" => WeaponClass.Axes,
            Skills.SkillType.Clubs when attack == "swing_sledge" => WeaponClass.Sledges,
            Skills.SkillType.Clubs when attack == "swing_longsword" => WeaponClass.Maces,
            Skills.SkillType.Spears when attack == "spear_poke" => WeaponClass.Spears,
            Skills.SkillType.Polearms => WeaponClass.Atgeirs,
            _ => WeaponClass.None,
        };
    }

    /// <summary>
    /// The built-in one-handed class the item fights as when dual wielded (see <see cref="WeaponClass.DualWieldAs"/>),
    /// or null.
    /// </summary>
    public static WeaponClass DualWieldAs(ItemDrop.ItemData item)
    {
        return Of(item).DualWieldAs;
    }
}
