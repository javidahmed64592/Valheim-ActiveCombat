namespace ActiveCombat.Movesets;

/// <summary>
/// <para>
/// How a moveset attack's animation plays, past which animation it is: its speed, and holding its pose until you land.
/// </para>
/// <para>
/// Speed scales the animation's own speed changes (its wind-up, swing and recovery each run at their own speed), so
/// the attack keeps its rhythm, just faster or slower. A held attack freezes at the moment it would hit while you're
/// still in the air and hits when you land, like a plunging attack in Dark Souls. Both reach other players: the
/// animation speed is synced with the player, and the freeze goes out the same way the game's own hit freeze does.
/// </para>
/// </summary>
internal static class MovesetMotion
{
    /// <summary>How long one freeze lasts; renewed while the hold goes on, so a lost update can't freeze anyone for long.</summary>
    private const float FreezeLength = 0.5f;
    private const float FreezeRenew = 0.25f;

    /// <summary>A hold never lasts longer than this, in case the landing is never seen.</summary>
    private const float MaxHold = 6f;

    private static Attack _attack;
    private static MovesetEntry _entry;
    private static bool _speedSet;
    private static bool _held;
    private static bool _holdUsed;
    private static float _holdTime;
    private static float _renewTime;
    private static bool _releasing;

    /// <summary>The moveset attack the local player just started.</summary>
    public static void Started(Attack attack, MovesetEntry entry)
    {
        Release();
        _attack = attack;
        _entry = entry;
        _speedSet = false;
        _holdUsed = false;
    }

    private static bool IsActive(Character character, out Player player)
    {
        player = character as Player;
        return _attack != null && player != null && player == Player.m_localPlayer && player.m_currentAttack == _attack
            && !_attack.IsDone();
    }

    /// <summary>The animation's own speed changes during a moveset attack, scaled by the entry's speed.</summary>
    public static float ScaleSpeed(Character character, float speed)
    {
        if (!IsActive(character, out _) || _entry.Speed == 1f)
        {
            return speed;
        }

        _speedSet = true;
        return speed * _entry.Speed;
    }

    /// <summary>
    /// When the attack would hit: false to hold it, while a held attack is still in the air. The hit then comes on
    /// landing, from <see cref="FixedUpdate"/>.
    /// </summary>
    public static bool AllowHit(Character character)
    {
        if (_releasing || !IsActive(character, out Player player) || !_entry.Hold || _holdUsed || player.IsOnGround())
        {
            return true;
        }

        _held = true;
        _holdUsed = true;
        _holdTime = 0f;
        _renewTime = 0f;
        player.FreezeFrame(FreezeLength);
        return false;
    }

    /// <summary>Each physics step of the local player's animation: starts the entry's speed, and ends holds.</summary>
    public static void FixedUpdate(Character character, UnityEngine.Animator animator, float dt)
    {
        if (_attack == null || character != Player.m_localPlayer)
        {
            return;
        }

        bool active = IsActive(character, out Player player);
        if (!active)
        {
            Release();
            _attack = null;
            _entry = null;
            return;
        }

        // Clips that don't set their own speed straight away start at the entry's.
        if (!_speedSet && !_held && player.InAttack())
        {
            _speedSet = true;
            if (_entry.Speed != 1f)
            {
                animator.speed = _entry.Speed;
            }
        }

        if (!_held)
        {
            return;
        }

        _holdTime += dt;
        if (player.IsStaggering())
        {
            Release();
            return;
        }

        if (player.IsOnGround() || _holdTime > MaxHold)
        {
            Release();
            _releasing = true;
            try
            {
                player.OnAttackTrigger();
            }
            finally
            {
                _releasing = false;
            }

            return;
        }

        _renewTime += dt;
        if (_renewTime >= FreezeRenew)
        {
            _renewTime = 0f;
            player.FreezeFrame(FreezeLength);
        }
    }

    /// <summary>Ends a hold: a freeze that's already running ends at the next step for everyone.</summary>
    private static void Release()
    {
        if (!_held)
        {
            return;
        }

        _held = false;
        Player.m_localPlayer?.FreezeFrame(0.001f);
    }
}
