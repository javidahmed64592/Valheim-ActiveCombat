using ActiveCombat.Core;

using UnityEngine;

namespace ActiveCombat.Movesets;

/// <summary>What the player was doing when they attacked, which picks the attack from the weapon class's moveset.</summary>
internal enum AttackContext
{
    /// <summary>Standing or walking: the weapon's own attack and combo, as in vanilla.</summary>
    None = 0,

    /// <summary>Attacking while sprinting.</summary>
    Sprint = 1,

    /// <summary>Attacking out of a roll, or just after one.</summary>
    Roll = 2,

    /// <summary>Attacking in the air.</summary>
    Jump = 3,

    /// <summary>Attacking while falling from a height.</summary>
    Plunge = 4,

    /// <summary>Attacking just after a perfect block (parry).</summary>
    Counter = 5,
}

/// <summary>Works out the local player's attack context, and remembers their last roll and parry.</summary>
internal static class AttackContexts
{
    private static float _lastRoll = -100f;
    private static float _lastParry = -100f;

    /// <summary>Called every frame the local player is rolling.</summary>
    public static void Rolled()
    {
        _lastRoll = Time.time;
    }

    /// <summary>Called when the local player blocks a hit with a perfect block.</summary>
    public static void Parried()
    {
        _lastParry = Time.time;
    }

    /// <summary>The context of an attack the player starts now, and for a plunge how far they've fallen.</summary>
    /// <summary>The config attack for a context: a plunge is the jump attack, made stronger.</summary>
    public static AttackContext Setting(AttackContext context)
    {
        return context == AttackContext.Plunge ? AttackContext.Jump : context;
    }

    public static AttackContext Detect(Player player, out float fallen)
    {
        fallen = 0f;
        if (!player.IsOnGround() && !player.InWater())
        {
            fallen = Mathf.Max(0f, player.m_maxAirAltitude - player.transform.position.y);
            bool falling = player.m_body != null && player.m_body.linearVelocity.y < -1f;
            return falling && fallen >= CombatConfig.PlungeMinHeight.Value ? AttackContext.Plunge : AttackContext.Jump;
        }

        // After the air check, so jumping straight after a parry gives the jump attack.
        if (Time.time - _lastParry <= CombatConfig.CounterWindow.Value)
        {
            return AttackContext.Counter;
        }

        if (player.InDodge() || Time.time - _lastRoll <= CombatConfig.RollWindow.Value)
        {
            return AttackContext.Roll;
        }

        Vector3 velocity = player.m_body != null ? player.m_body.linearVelocity : Vector3.zero;
        velocity.y = 0f;
        return player.IsRunning() && velocity.magnitude > 3f ? AttackContext.Sprint : AttackContext.None;
    }
}
