using System.Collections.Generic;
using System.Linq;

namespace ActiveCombat.Movesets;

/// <summary>
/// The animations a moveset attack can use: every melee attack in the player's animator, and the attacks other mods
/// add to it (through <see cref="Api.ActiveCombatApi.AddAnimations"/>).
/// </summary>
internal static class MovesetAnimations
{
    /// <summary>In a moveset's Animation setting: no moveset attack, the weapon's own attack plays.</summary>
    public const string Weapon = "Weapon";

    /// <summary>Every melee attack animation in the game, combo steps included.</summary>
    private static readonly string[] Vanilla =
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

    /// <summary>Attack animations other mods play their own way, which the player's animator has no trigger for.</summary>
    private static readonly List<string> Added = [];

    /// <summary>Every attack animation a moveset can use: the game's, then other mods'.</summary>
    public static IEnumerable<string> All => Vanilla.Concat(Added);

    /// <summary>Adds attack animations from another mod; returns how many were new.</summary>
    public static int Add(IEnumerable<string> animations)
    {
        int added = 0;
        foreach (string animation in animations)
        {
            if (!string.IsNullOrWhiteSpace(animation) && !Vanilla.Contains(animation) && !Added.Contains(animation))
            {
                Added.Add(animation);
                added++;
            }
        }

        return added;
    }

    /// <summary>An animation another mod added.</summary>
    public static bool IsAdded(string animation)
    {
        return Added.Contains(animation);
    }

    /// <summary>The animations some item swings all the way round, and the item database they were read from.</summary>
    private static HashSet<string> _spins;
    private static ObjectDB _spinsFrom;

    /// <summary>
    /// An animation that some item (the game's or another mod's) uses as an attack hitting all around, such as the
    /// atgeir's spin. A moveset attack with it hits all around too, whatever arc the weapon's own attack has.
    /// </summary>
    public static bool IsSpin(string animation)
    {
        ObjectDB db = ObjectDB.instance;
        if (animation == null || db == null)
        {
            return false;
        }

        if (_spins == null || _spinsFrom != db)
        {
            _spins = [];
            _spinsFrom = db;
            foreach (UnityEngine.GameObject prefab in db.m_items)
            {
                ItemDrop.ItemData.SharedData shared = prefab != null ? prefab.GetComponent<ItemDrop>()?.m_itemData.m_shared : null;
                if (shared != null)
                {
                    AddSpin(shared.m_attack);
                    AddSpin(shared.m_secondaryAttack);
                }
            }
        }

        return _spins.Contains(animation);
    }

    private static void AddSpin(Attack attack)
    {
        if (attack == null || string.IsNullOrEmpty(attack.m_attackAnimation) || attack.m_attackAngle < 360f
            || attack.m_attackType is not (Attack.AttackType.Horizontal or Attack.AttackType.Area))
        {
            return;
        }

        _ = _spins.Add(attack.m_attackAnimation);
        for (int i = 0; i < attack.m_attackChainLevels; i++)
        {
            _ = _spins.Add(attack.m_attackAnimation + i);
        }
    }
}
