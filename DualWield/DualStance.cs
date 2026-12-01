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
}

/// <summary>Which weapon each hit of a stance attack uses.</summary>
internal enum StanceHands
{
    /// <summary>Every hit with the main-hand weapon.</summary>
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
    /// <summary>The stance for the weapons in hand, or None when not dual wielding.</summary>
    public static DualStance Of(Humanoid humanoid)
    {
        if (!OffHand.IsDualWielding(humanoid))
        {
            return DualStance.None;
        }

        WeaponClass right = WeaponClasses.DualWieldAs(humanoid.m_rightItem);
        WeaponClass left = WeaponClasses.DualWieldAs(humanoid.m_leftItem);
        return right switch
        {
            _ when right == WeaponClass.Knives => DualStance.TwinBlades,
            _ when left == WeaponClass.Knives => DualStance.MainGauche,
            _ when IsChopper(right) && IsChopper(left) => DualStance.TwinChops,
            _ => DualStance.SwordPair,
        };
    }

    private static bool IsChopper(WeaponClass weapon)
    {
        return weapon == WeaponClass.Axes || weapon == WeaponClass.Maces;
    }
}
