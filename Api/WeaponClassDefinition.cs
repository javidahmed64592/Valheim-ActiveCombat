using ActiveCombat.Movesets;

namespace ActiveCombat.Api;

/// <summary>A weapon class another mod adds with <see cref="ActiveCombatApi.AddWeaponClass"/>.</summary>
/// <param name="name">Letters and digits, starting with a letter, and not a class that exists already.</param>
public sealed class WeaponClassDefinition(string name)
{
    /// <summary>The class's name, used in its config sections, such as <c>[Moveset.&lt;Name&gt;.Sprint]</c>.</summary>
    public string Name { get; } = name;

    /// <summary>The attack when sprinting, or null for the weapon's own.</summary>
    public MovesetEntry Sprint { get; set; }

    /// <summary>The attack out of a roll, or null for the weapon's own.</summary>
    public MovesetEntry Roll { get; set; }

    /// <summary>The attack in the air, which is a plunge from a height, or null for the weapon's own.</summary>
    public MovesetEntry Jump { get; set; }

    /// <summary>The attack just after a perfect block, or null for the weapon's own.</summary>
    public MovesetEntry Counter { get; set; }

    /// <summary>
    /// How much every weapon in the class slows you while ActiveCombat's weight classes are on, replacing its own
    /// movement modifier: −0.1 is 10% slower. Null keeps each weapon's own.
    /// </summary>
    public float? MovementModifier { get; set; }

    /// <summary>
    /// <para>
    /// For one-handed weapons that can go in the off-hand: the built-in class they fight as when dual wielded,
    /// Swords, Axes, Maces, Knives or Spears. That class picks the stance of each pair, the idle pose, and where the off-hand
    /// weapon is sheathed (knives at the hip, the rest across the back). Null keeps the class main-hand only.
    /// </para>
    /// <para>
    /// The class's own moveset still applies when it isn't dual wielded; with a weapon in each hand, the stance's
    /// attacks are used, and steps that play the weapon's own combo play this weapon's.
    /// </para>
    /// </summary>
    public string DualWieldAs { get; set; }

    /// <summary>A weapon of the class for <c>activecombat_testkit</c> to give, or null.</summary>
    public string TestKitPrefab { get; set; }
}
