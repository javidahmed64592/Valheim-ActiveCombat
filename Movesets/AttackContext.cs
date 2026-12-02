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

    /// <summary>Attacking in the air high above the ground.</summary>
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

    /// <summary>A plunge never measures more than this, so a bottomless drop still gets the full height bonus.</summary>
    private const float MaxHeight = 100f;

    /// <summary>The config attack for a context: a plunge is the jump attack, made stronger.</summary>
    public static AttackContext Setting(AttackContext context)
    {
        return context == AttackContext.Plunge ? AttackContext.Jump : context;
    }

    /// <summary>
    /// The context of an attack the player starts now, and in the air how high above the ground they are. An attack
    /// at least PlungeMinHeight above the ground (or water) is a plunge, rising or falling.
    /// </summary>
    public static AttackContext Detect(Player player, out float height)
    {
        height = 0f;
        if (!player.IsOnGround() && !player.InWater())
        {
            height = HeightAboveGround(player);
            return height >= CombatConfig.PlungeMinHeight.Value ? AttackContext.Plunge : AttackContext.Jump;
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

    /// <summary>How far the ground (terrain, a building, a ship) or the water below the player is.</summary>
    private static float HeightAboveGround(Player player)
    {
        Vector3 position = player.transform.position;
        float ground = Physics.Raycast(position + (Vector3.up * 0.1f), Vector3.down, out RaycastHit hit, MaxHeight, Character.s_groundRayMask)
            ? hit.point.y
            : position.y - MaxHeight;
        float surface = Mathf.Max(ground, Floating.GetLiquidLevel(position));
        return Mathf.Clamp(position.y - surface, 0f, MaxHeight);
    }
}
