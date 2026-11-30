namespace ActiveCombat.Movesets;

/// <summary>How a moveset attack hits: <see cref="Weapon"/> keeps the weapon's own.</summary>
internal enum MovesetAttackType
{
    Weapon = 0,
    Horizontal = 1,
    Vertical = 2,
    Area = 3,
}

/// <summary>
/// One attack in a moveset: an animation and how it changes the weapon's own primary attack. Built from its config
/// fields (<see cref="MovesetSettings"/>); the starting movesets are written as these.
/// </summary>
internal sealed class MovesetEntry(string animation)
{
    /// <summary>The animation trigger to play, e.g. <c>mace_secondary</c> or a combo step like <c>swing_longsword2</c>.</summary>
    public string Animation = animation;

    /// <summary>Multipliers on the weapon's own primary attack.</summary>
    public float Damage = 1f;
    public float Stamina = 1f;
    public float Stagger = 1f;
    public float Force = 1f;
    public float Range = 1f;

    /// <summary>The swing's arc in degrees (360 hits all around); 0 keeps the weapon's own.</summary>
    public float Angle;

    /// <summary>Horizontal, Vertical or Area (hits everything around the impact, like a sledge).</summary>
    public MovesetAttackType Type;

    /// <summary>How fast the wind-up plays, up to where the weapon trail starts.</summary>
    public float Windup = 1f;

    /// <summary>How fast the swing and recovery play.</summary>
    public float Speed = 1f;

    /// <summary>In the air, the attack holds the top of its wind-up as you fall and swings when you land.</summary>
    public bool Hold;

    /// <summary>Turns the clone of the weapon's primary attack into this one.</summary>
    public void ApplyTo(Attack attack, float damage, float stamina)
    {
        attack.m_attackAnimation = Animation;
        attack.m_attackChainLevels = 0;
        attack.m_attackRandomAnimations = 0;
        attack.m_damageMultiplier *= Damage * damage;
        attack.m_attackStamina *= Stamina * stamina;
        attack.m_staggerMultiplier *= Stagger;
        attack.m_forceMultiplier *= Force;
        attack.m_attackRange *= Range;
        if (Angle > 0f)
        {
            attack.m_attackAngle = Angle;
        }

        if (Type == MovesetAttackType.Area)
        {
            MakeArea(attack);
        }
        else
        {
            attack.m_attackType = Type switch
            {
                MovesetAttackType.Horizontal => Attack.AttackType.Horizontal,
                MovesetAttackType.Vertical => Attack.AttackType.Vertical,
                _ => attack.m_attackType,
            };
        }
    }

    /// <summary>
    /// Makes the attack hit everything around its impact. The game's area hit is a sphere the attack's reach ahead with
    /// the attack's ray width as its radius: 4 metres for a sledge, but 0.2 to 0.5 for other weapons, which would be
    /// smaller than their swing. So an attack that isn't an area attack already gets
    /// <see cref="Core.CombatConfig.AreaRadius"/> as its radius, centred a metre and a half ahead.
    /// </summary>
    public static void MakeArea(Attack attack)
    {
        if (attack.m_attackType == Attack.AttackType.Area)
        {
            return;
        }

        attack.m_attackType = Attack.AttackType.Area;
        attack.m_attackRayWidth = UnityEngine.Mathf.Max(attack.m_attackRayWidth, Core.CombatConfig.AreaRadius.Value);
        attack.m_attackRange = UnityEngine.Mathf.Min(attack.m_attackRange, 1.5f);
    }
}
