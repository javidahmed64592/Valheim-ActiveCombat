namespace ActiveCombat.Movesets;

/// <summary>The animations a moveset attack can use: every melee attack in the player's animator.</summary>
internal static class MovesetAnimations
{
    /// <summary>In a moveset's Animation setting: no moveset attack, the weapon's own attack plays.</summary>
    public const string Weapon = "Weapon";

    /// <summary>Every melee attack animation, combo steps included.</summary>
    public static readonly string[] All =
    [
        "unarmed_attack0", "unarmed_attack1", "unarmed_kick",
        "knife_stab0", "knife_stab1", "knife_stab2", "knife_secondary",
        "dual_knives0", "dual_knives1", "dual_knives2", "dual_knives_secondary",
        "swing_longsword0", "swing_longsword1", "swing_longsword2", "sword_secondary",
        "greatsword0", "greatsword1", "greatsword2", "greatsword_secondary",
        "swing_axe0", "swing_axe1", "swing_axe2", "axe_secondary",
        "dualaxes0", "dualaxes1", "dualaxes2", "dualaxes3", "dualaxes_secondary",
        "battleaxe_attack0", "battleaxe_attack1", "battleaxe_attack2", "battleaxe_secondary",
        "mace_secondary", "swing_sledge",
        "spear_poke", "spear_throw",
        "atgeir_attack0", "atgeir_attack1", "atgeir_attack2", "atgeir_secondary",
        "swing_pickaxe", "scything", "shovel_secondary",
    ];
}
