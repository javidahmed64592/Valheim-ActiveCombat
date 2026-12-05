using ActiveCombat.Movesets;

namespace ActiveCombat.DualWield;

/// <summary>How a pair of one-handed weapons fights together, picked from the weapon in each hand.</summary>
internal enum DualStance
{
    None = 0,

    /// <summary>A knife in the main hand: quick both-blade stabs and a leaping heavy.</summary>
    TwinBlades = 1,

    /// <summary>Axes and maces: alternating chops with double hits and a cleaving heavy.</summary>
    TwinChops = 2,

    /// <summary>A sword with a sword, axe or mace: sword swings woven with off-hand cuts.</summary>
    SwordPair = 3,

    /// <summary>A sword, axe or mace with an off-hand knife: the main weapon's own combo with a quick off-hand stab.</summary>
    MainGauche = 4,

    /// <summary>An empty main hand and an off-hand knife: the knife's own combo, mirrored, and a kick.</summary>
    OffHandKnife = 5,

    /// <summary>An empty main hand and an off-hand sword: the sword's own combo, mirrored, and a kick.</summary>
    OffHandSword = 6,

    /// <summary>An empty main hand and an off-hand axe: the axe's own combo, mirrored, and a kick.</summary>
    OffHandAxe = 7,

    /// <summary>An empty main hand and an off-hand mace: the mace's own combo, mirrored, and a kick.</summary>
    OffHandMace = 8,

    /// <summary>Two spears: alternating pokes, a two-spear thrust, and the main spear thrown as the heavy.</summary>
    SpearPair = 9,

    /// <summary>A spear with an off-hand sword, axe, mace or knife: pokes woven with the off-hand weapon's own strikes.</summary>
    SpearAndBlade = 10,

    /// <summary>A sword, axe, mace or knife with an off-hand spear: the main weapon's own combo with a left-hand poke.</summary>
    BladeAndSpear = 11,

    /// <summary>An empty main hand and an off-hand spear: mirrored pokes, and a kick.</summary>
    OffHandSpear = 12,
}

/// <summary>Which weapon each hit of a stance attack uses.</summary>
internal enum StanceHands
{
    /// <summary>Every hit with the main-hand weapon (a punch when the main hand is empty).</summary>
    Right = 0,

    /// <summary>Every hit with the off-hand weapon.</summary>
    Left = 1,

    /// <summary>Every hit with both weapons, each dealing half the attack's damage.</summary>
    Both = 2,

    /// <summary>The first hit with the main hand, the rest with the off-hand (animations that hit twice).</summary>
    RightThenLeft = 3,

    /// <summary>The first hit with the off-hand, the rest with the main hand.</summary>
    LeftThenRight = 4,
}

internal static class DualStances
{
    /// <summary>The stance for the weapons in hand, or None without an off-hand weapon.</summary>
    public static DualStance Of(Humanoid humanoid)
    {
        if (OffHand.IsOffHandOnly(humanoid))
        {
            WeaponClass off = WeaponClasses.DualWieldAs(humanoid.m_leftItem);
            return off switch
            {
                _ when off == WeaponClass.Spears => DualStance.OffHandSpear,
                _ when off == WeaponClass.Knives => DualStance.OffHandKnife,
                _ when off == WeaponClass.Axes => DualStance.OffHandAxe,
                _ when off == WeaponClass.Maces => DualStance.OffHandMace,
                _ => DualStance.OffHandSword,
            };
        }

        if (!OffHand.IsDualWielding(humanoid))
        {
            return DualStance.None;
        }

        WeaponClass right = WeaponClasses.DualWieldAs(humanoid.m_rightItem);
        WeaponClass left = WeaponClasses.DualWieldAs(humanoid.m_leftItem);
        return right switch
        {
            _ when right == WeaponClass.Spears && left == WeaponClass.Spears => DualStance.SpearPair,
            _ when right == WeaponClass.Spears => DualStance.SpearAndBlade,
            _ when left == WeaponClass.Spears => DualStance.BladeAndSpear,
            _ when right == WeaponClass.Knives => DualStance.TwinBlades,
            _ when left == WeaponClass.Knives => DualStance.MainGauche,
            _ when IsChopper(right) && IsChopper(left) => DualStance.TwinChops,
            _ => DualStance.SwordPair,
        };
    }

    /// <summary>A stance with an empty main hand: the off-hand weapon fights, and a right-hand hit would be a punch.</summary>
    public static bool IsOffHandOnly(DualStance stance)
    {
        return stance is DualStance.OffHandKnife or DualStance.OffHandSword or DualStance.OffHandAxe or DualStance.OffHandMace
            or DualStance.OffHandSpear;
    }

    private static bool IsChopper(WeaponClass weapon)
    {
        return weapon == WeaponClass.Axes || weapon == WeaponClass.Maces;
    }
}
