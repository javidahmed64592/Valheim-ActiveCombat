using UnityEngine;

namespace ActiveCombat.Movesets;

/// <summary>
/// <para>
/// How a moveset attack's animation plays, past which animation it is: how fast its wind-up and swing run, and
/// holding a plunge in the air until you land.
/// </para>
/// <para>
/// An attack has two parts, split where its weapon trail starts: the wind-up, then the swing and recovery. Each part
/// plays at its own speed from the entry (<see cref="MovesetEntry.Windup"/> and <see cref="MovesetEntry.Speed"/>),
/// scaling the animation's own speed changes so it keeps its rhythm. A jump or roll attack's wind-up instead takes
/// <see cref="QuickWindup"/> seconds when its animation is slower than that, so a slow overhead reaches the top of its
/// swing as quickly as a light slash, and a quick one isn't sped up at all. A plunge freezes at the top of its wind-up
/// while you're in the air, holds that pose as you fall, and swings when you land, like a plunging attack in Dark
/// Souls. If the swing reaches its hit while you're somehow still in the air, the hit waits for the landing too.
/// </para>
/// <para>
/// Both reach other players: the animation speed is synced with the player, and the freeze goes out the way the
/// game's own hit freeze does.
/// </para>
/// </summary>
internal static class MovesetMotion
{
    /// <summary>How long one freeze lasts; renewed while the hold goes on, so a lost update can't freeze anyone for long.</summary>
    private const float FreezeLength = 0.5f;
    private const float FreezeRenew = 0.25f;

    /// <summary>A hold never lasts longer than this, in case the landing is never seen.</summary>
    private const float MaxHold = 6f;

    /// <summary>
    /// Seconds to the top of a jump or roll attack's swing, so it flows straight out of the jump or roll. The jump
    /// attacks tuned by hand all came out at about this, from 1.8 times on the knife's leap to none on a quick sword slash.
    /// </summary>
    private const float QuickWindup = 0.4f;

    /// <summary>The fastest a jump or roll attack's wind-up plays, so a very slow animation doesn't snap to its peak.</summary>
    private const float MaxQuickWindupFactor = 3f;

    private static Attack _attack;
    private static MovesetEntry _entry;
    private static bool _hold;

    /// <summary>A jump or roll attack, and its wind-up speed worked out from its animation once it plays; 0 until then.</summary>
    private static bool _quick;
    private static float _quickWindup;

    /// <summary>The speed the animation itself asks for, before the entry's factor.</summary>
    private static float _clipSpeed = 1f;
    private static bool _started;
    private static bool _swinging;

    private static bool _frozen;
    private static bool _hitHeld;
    private static bool _holdUsed;
    private static float _holdTime;
    private static float _renewTime;
    private static bool _releasing;

    /// <summary>The moveset attack the local player just started; a plunge holds until landing, other attacks never do.</summary>
    public static void Started(Attack attack, MovesetEntry entry, bool plunge = false, bool quick = false)
    {
        _hold = plunge;
        _quick = quick;
        _quickWindup = 0f;
        Unfreeze();
        _attack = attack;
        _entry = entry;
        _clipSpeed = 1f;
        _started = false;
        _swinging = false;
        _hitHeld = false;
        _holdUsed = false;
    }

    private static bool IsActive(Character character, out Player player)
    {
        player = character as Player;
        return _attack != null && player != null && player == Player.m_localPlayer && player.m_currentAttack == _attack
            && !_attack.IsDone();
    }

    /// <summary>The character is the local player in a moveset or stance attack, whose animation speed this mod sets.</summary>
    public static bool IsRunning(Character character)
    {
        return IsActive(character, out _);
    }

    private static float Factor => _swinging ? _entry.Speed : WindupFactor;

    private static float WindupFactor => _quick ? QuickWindupFactor() : _entry.Windup;

    /// <summary>
    /// A jump or roll attack's wind-up speed: how much faster than its own the animation must play to reach the top of its
    /// swing in <see cref="QuickWindup"/> seconds, never slower than its own. Read from the playing animation's events,
    /// so it fits any animation, other mods' too; one without a weapon trail keeps the entry's wind-up.
    /// </summary>
    private static float QuickWindupFactor()
    {
        if (_quickWindup > 0f)
        {
            return _quickWindup;
        }

        float seconds = WindupSeconds(Player.m_localPlayer?.m_animator);
        _quickWindup = seconds > 0f ? Mathf.Clamp(seconds / QuickWindup, 1f, MaxQuickWindupFactor) : _entry.Windup;
        return _quickWindup;
    }

    /// <summary>
    /// Seconds from the start of the attack animation to its weapon trail at its own speed, following its Speed events
    /// and its state's speed; 0 when the animation isn't playing yet or has no trail.
    /// </summary>
    private static float WindupSeconds(Animator animator)
    {
        if (animator == null)
        {
            return 0f;
        }

        bool next = animator.IsInTransition(0);
        AnimatorStateInfo state = next ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
        AnimatorClipInfo[] clips = next ? animator.GetNextAnimatorClipInfo(0) : animator.GetCurrentAnimatorClipInfo(0);
        AnimationClip clip = null;
        float weight = 0f;
        foreach (AnimatorClipInfo info in clips)
        {
            if (info.clip != null && info.weight > weight)
            {
                clip = info.clip;
                weight = info.weight;
            }
        }

        if (clip == null)
        {
            return 0f;
        }

        AnimationEvent[] events = clip.events;
        float trail = -1f;
        foreach (AnimationEvent animationEvent in events)
        {
            if (animationEvent.functionName == "TrailOn")
            {
                trail = animationEvent.time;
                break;
            }
        }

        if (trail < 0f)
        {
            return 0f;
        }

        float seconds = 0f;
        float time = 0f;
        float speed = 1f;
        foreach (AnimationEvent animationEvent in events)
        {
            if (animationEvent.functionName != "Speed" || animationEvent.time >= trail)
            {
                continue;
            }

            seconds += (animationEvent.time - time) / speed;
            time = animationEvent.time;
            speed = Mathf.Max(animationEvent.floatParameter, 0.05f);
        }

        seconds += (trail - time) / speed;
        return state.speed > 0f ? seconds / state.speed : seconds;
    }

    /// <summary>The animation's own speed changes during a moveset attack, scaled for the part it's in.</summary>
    public static float ScaleSpeed(Character character, float speed)
    {
        if (!IsActive(character, out _))
        {
            return speed;
        }

        _clipSpeed = speed;
        _started = true;
        return speed * Factor;
    }

    /// <summary>
    /// When the weapon trail starts: the wind-up is over. The swing takes its own speed, and a held attack in the air
    /// freezes here until the landing.
    /// </summary>
    public static void SwingStarts(Character character, Animator animator)
    {
        if (!IsActive(character, out Player player) || _swinging)
        {
            return;
        }

        _swinging = true;
        animator.speed = _clipSpeed * Factor;
        if (_hold && !_holdUsed && !player.IsOnGround())
        {
            _holdUsed = true;
            Freeze(player);
        }
    }

    /// <summary>
    /// When the attack would hit: false to hold the hit, for a held attack still in the air. The hit then comes on
    /// landing, from <see cref="FixedUpdate"/>.
    /// </summary>
    public static bool AllowHit(Character character)
    {
        if (_releasing || !IsActive(character, out Player player) || !_hold || _hitHeld || player.IsOnGround())
        {
            return true;
        }

        _hitHeld = true;
        _holdUsed = true;
        Freeze(player);
        return false;
    }

    /// <summary>Each physics step of the local player's animation: starts the entry's speed, and ends holds.</summary>
    public static void FixedUpdate(Character character, Animator animator, float dt)
    {
        if (_attack == null || character != Player.m_localPlayer)
        {
            return;
        }

        if (!IsActive(character, out Player player))
        {
            Unfreeze();
            _attack = null;
            _entry = null;
            return;
        }

        // Clips that don't set their own speed straight away start at the wind-up's.
        if (!_started && !_frozen && player.InAttack())
        {
            _started = true;
            animator.speed = _clipSpeed * Factor;
        }

        if (!_frozen)
        {
            return;
        }

        _holdTime += dt;
        if (player.IsStaggering())
        {
            Unfreeze();
            _hitHeld = false;
            return;
        }

        if (player.IsOnGround() || _holdTime > MaxHold)
        {
            Unfreeze();
            if (_hitHeld)
            {
                _releasing = true;
                try
                {
                    player.OnAttackTrigger();
                }
                finally
                {
                    _releasing = false;
                }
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

    private static void Freeze(Player player)
    {
        _frozen = true;
        _holdTime = 0f;
        _renewTime = 0f;
        player.FreezeFrame(FreezeLength);
    }

    /// <summary>Ends a hold: a freeze that's already running ends at the next step for everyone.</summary>
    private static void Unfreeze()
    {
        if (!_frozen)
        {
            return;
        }

        _frozen = false;
        Player.m_localPlayer?.FreezeFrame(0.001f);
    }
}
