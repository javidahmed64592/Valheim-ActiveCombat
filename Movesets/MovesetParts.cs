using ActiveCombat.Core;

namespace ActiveCombat.Movesets;

/// <summary>
/// The four parts of a moveset attack, each switched on or off under [Movesets], so one part can be kept with the
/// rest left as the weapon's own: the animation, damage and stamina, the weapon modifiers (stagger, knockback, reach,
/// arc, hit type) and the animation modifiers (wind-up and swing speed, holding until landing).
/// </summary>
internal static class MovesetParts
{
    public static bool Animations => CombatConfig.MovesetAnimations.Value;

    public static bool DamageAndStamina => CombatConfig.MovesetDamageAndStamina.Value;

    public static bool WeaponModifiers => CombatConfig.MovesetWeaponModifiers.Value;

    public static bool AnimationModifiers => CombatConfig.MovesetAnimationModifiers.Value;

    /// <summary>At least one part is on; with none, a moveset attack would be the weapon's own.</summary>
    public static bool Any => Animations || DamageAndStamina || WeaponModifiers || AnimationModifiers;

    /// <summary>
    /// The attack with the parts that are off put back to the weapon's own: no animation (null) keeps the weapon's.
    /// Null when every part is off, so the attack is the weapon's own.
    /// </summary>
    public static MovesetEntry Apply(MovesetEntry entry)
    {
        if (entry == null || !Any)
        {
            return null;
        }

        bool damage = DamageAndStamina;
        bool weapon = WeaponModifiers;
        bool motion = AnimationModifiers;
        return new MovesetEntry(Animations ? entry.Animation : null)
        {
            Damage = damage ? entry.Damage : 1f,
            Stamina = damage ? entry.Stamina : 1f,
            Stagger = weapon ? entry.Stagger : 1f,
            Force = weapon ? entry.Force : 1f,
            Range = weapon ? entry.Range : 1f,
            Angle = weapon ? entry.Angle : 0f,
            Type = weapon ? entry.Type : MovesetAttackType.Weapon,
            Windup = motion ? entry.Windup : 1f,
            Speed = motion ? entry.Speed : 1f,
            Hold = motion && entry.Hold,
        };
    }
}
