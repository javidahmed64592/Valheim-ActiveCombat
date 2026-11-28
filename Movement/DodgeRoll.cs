using ActiveCombat.Core;

using UnityEngine;

namespace ActiveCombat.Movement;

/// <summary>
/// The roll's timing. Vanilla's roll is invulnerable for about its first 0.4 seconds and its tumble ends at about 0.53
/// seconds, but you can't attack until its recovery is over too, at about 0.9 seconds. Here an attack can start a
/// short while after the tumble, and that wait shrinks with Dodge skill until, at 100, you can attack as it ends.
/// </summary>
internal static class DodgeRoll
{
    /// <summary>Without it, you wait for the whole roll to finish before attacking, as in vanilla.</summary>
    public const string Feature = "Attack out of a roll";

    /// <summary>Without it, a roll can start just after an attack and be cut short by that attack, as in vanilla.</summary>
    public const string StartedAttackFeature = "Roll waits for a started attack";

    /// <summary>
    /// How long a started attack can wait for its animation before a roll goes ahead anyway, so a swing that never
    /// plays can't stop you rolling.
    /// </summary>
    private const float StartedAttackWait = 0.5f;

    /// <summary>
    /// Seconds into the roll when the tumble ends and you're back on your feet. The invulnerability ends at about 0.41.
    /// </summary>
    private const float TumbleEnd = 0.53f;

    /// <summary>The roll animation's length in seconds: its 1.5 second clip plays at 1.7 times speed.</summary>
    private const float RollLength = 1.5f / 1.7f;

    private static readonly int DodgeTag = Animator.StringToHash("dodge");

    /// <summary>
    /// In place of <c>InDodge()</c> where an attack checks it: the roll only blocks an attack until the wait after its
    /// tumble is over. That is read from the roll animation itself, so an attack can't slip in early while it's only
    /// starting or after an earlier roll was cut short.
    /// </summary>
    public static bool BlocksAttack(Character character)
    {
        if (!character.InDodge())
        {
            return false;
        }

        if (character is not Player player
            || player != Player.m_localPlayer
            || !CombatConfig.AttackOutOfRoll.Value
            || !SafePatcher.IsOn(Feature)
            || player.m_dodgeInvincible)
        {
            return true;
        }

        Animator animator = player.m_animator;
        if (animator == null || animator.IsInTransition(0))
        {
            return true;
        }

        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.tagHash != DodgeTag)
        {
            return true;
        }

        float ready = TumbleEnd + (CombatConfig.RollAttackDelay.Value * (1f - player.GetSkillFactor(Skills.SkillType.Dodge)));
        return state.normalizedTime * RollLength < ready;
    }

    /// <summary>
    /// In place of <c>InAttack()</c> where a roll checks it. The game counts you as attacking only once the swing's
    /// animation has begun, but an attack started in the last moments of another animation waits for it to finish.
    /// A roll started in that gap plays first, then the waiting swing cuts it short and you lose its invulnerability.
    /// So a roll also waits for an attack that has started but not begun to play, and comes straight after it.
    /// </summary>
    public static bool BlocksRoll(Character character)
    {
        return character.InAttack()
            || (character is Humanoid humanoid
            && SafePatcher.IsOn(StartedAttackFeature)
            && humanoid.m_currentAttack is Attack attack
            && !attack.IsDone()
            && !attack.m_wasInAttack
            && attack.m_time < StartedAttackWait);
    }
}
