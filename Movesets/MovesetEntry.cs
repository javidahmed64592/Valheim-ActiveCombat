using System;
using System.Collections.Generic;
using System.Globalization;

namespace ActiveCombat.Movesets;

/// <summary>
/// <para>
/// One attack in a moveset, read from a config value such as
/// <c>anim=sword_secondary; damage=1.5; stamina=1.2; angle=30</c>. Every key but <c>anim</c> is optional:
/// </para>
/// <list type="bullet">
/// <item><c>anim</c>: the animation trigger to play, e.g. <c>mace_secondary</c> or a combo step like
/// <c>swing_longsword2</c>. Any player attack animation works with any weapon.</item>
/// <item><c>damage</c>, <c>stamina</c>, <c>stagger</c>, <c>force</c>, <c>range</c>: multipliers on the weapon's own
/// primary attack.</item>
/// <item><c>angle</c>: the swing's arc in degrees (360 hits all around).</item>
/// <item><c>type</c>: <c>Horizontal</c>, <c>Vertical</c> or <c>Area</c> (hits everything around the impact, like a
/// sledge).</item>
/// <item><c>speed</c>: how fast the swing and recovery play, e.g. 1.3 for a quicker attack.</item>
/// <item><c>windup</c>: how fast the wind-up plays, up to where the weapon trail starts; the same as <c>speed</c>
/// unless set. A quick wind-up gets into the attack fast without rushing the swing.</item>
/// <item><c>hold</c> (no value): in the air, the attack holds the top of its wind-up as you fall and swings when you
/// land.</item>
/// </list>
/// <para>An empty value, or <c>none</c>, leaves the attack as the weapon's own.</para>
/// </summary>
internal sealed class MovesetEntry
{
    public string Animation;
    public float Damage = 1f;
    public float Stamina = 1f;
    public float Stagger = 1f;
    public float Force = 1f;
    public float Range = 1f;
    public float? Angle;
    public Attack.AttackType? Type;
    public float Speed = 1f;
    private float? _windup;

    /// <summary>The wind-up's speed, before the weapon trail starts; the swing's speed unless set.</summary>
    public float Windup => _windup ?? Speed;
    public bool Hold;

    private static readonly Dictionary<string, MovesetEntry> Cache = [];

    /// <summary>The entry for a config value, or null for none. Values are parsed once and remembered.</summary>
    public static MovesetEntry Parse(string text, out string error)
    {
        error = null;
        text = text?.Trim() ?? "";
        if (text.Length == 0 || text.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (Cache.TryGetValue(text, out MovesetEntry cached))
        {
            return cached;
        }

        MovesetEntry entry = new();
        foreach (string part in text.Split(';'))
        {
            string[] pair = part.Split('=');
            if (pair.Length == 1 && pair[0].Trim().Equals("hold", StringComparison.OrdinalIgnoreCase))
            {
                entry.Hold = true;
                continue;
            }

            if (pair.Length != 2)
            {
                if (part.Trim().Length > 0)
                {
                    error = $"'{part.Trim()}' isn't key=value";
                }

                continue;
            }

            string key = pair[0].Trim().ToLowerInvariant();
            string value = pair[1].Trim();
            if (key is "anim" or "animation")
            {
                entry.Animation = value;
            }
            else if (key == "type")
            {
                if (Enum.TryParse(value, ignoreCase: true, out Attack.AttackType type)
                    && type is Attack.AttackType.Horizontal or Attack.AttackType.Vertical or Attack.AttackType.Area)
                {
                    entry.Type = type;
                }
                else
                {
                    error = $"type '{value}' isn't Horizontal, Vertical or Area";
                }
            }
            else if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float number))
            {
                switch (key)
                {
                    case "damage": entry.Damage = number; break;
                    case "stamina": entry.Stamina = number; break;
                    case "stagger": entry.Stagger = number; break;
                    case "force": entry.Force = number; break;
                    case "range": entry.Range = number; break;
                    case "angle": entry.Angle = number; break;
                    case "speed": entry.Speed = UnityEngine.Mathf.Clamp(number, 0.25f, 4f); break;
                    case "windup": entry._windup = UnityEngine.Mathf.Clamp(number, 0.25f, 4f); break;
                    default: error = $"unknown key '{key}'"; break;
                }
            }
            else
            {
                error = $"'{value}' for {key} isn't a number";
            }
        }

        if (string.IsNullOrEmpty(entry.Animation))
        {
            error ??= "no anim";
            entry = null;
        }

        Cache[text] = entry;
        return entry;
    }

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
        if (Angle.HasValue)
        {
            attack.m_attackAngle = Angle.Value;
        }

        if (Type.HasValue)
        {
            attack.m_attackType = Type.Value;
        }
    }
}
