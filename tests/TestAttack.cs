using System.Runtime.CompilerServices;

namespace ActiveCombat.Tests;

internal static class TestAttack
{
    /// <summary>
    /// An attack with every field empty. Its constructor makes an animation curve, which only works in the game, so it's
    /// made without running it.
    /// </summary>
    public static Attack New(string animation = "", Attack.AttackType type = Attack.AttackType.Horizontal, float rayWidth = 0f, float range = 0f)
    {
        Attack attack = (Attack)RuntimeHelpers.GetUninitializedObject(typeof(Attack));
        attack.m_attackAnimation = animation;
        attack.m_attackType = type;
        attack.m_attackRayWidth = rayWidth;
        attack.m_attackRange = range;
        return attack;
    }
}
