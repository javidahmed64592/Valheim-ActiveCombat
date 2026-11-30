using System;
using System.Collections.Generic;
using System.Linq;

using ActiveCombat.Core;

using BepInEx.Configuration;

using HarmonyLib;

using UnityEngine;

namespace ActiveCombat.Movesets;

/// <summary>
/// <para>
/// Context attacks: what you were doing when you attacked picks a different attack from your weapon class's moveset.
/// Sprinting, rolling, jumping, plunging from a height and countering a perfect block each have their own. Each one is
/// the weapon's primary attack with another of the game's attack animations and its own damage, stamina and reach,
/// set per weapon class and context in its own config section (see <see cref="MovesetSettings"/>), so combinations can be tried in
/// game and reloaded without a rebuild.
/// </para>
/// <para>
/// Only the local player's primary attack changes; the secondary attack stays the weapon's own. Sprint and roll
/// attacks cost more stamina in heavy armour and less in light: see <see cref="CombatConfig.ArmourStaminaScale"/>.
/// </para>
/// </summary>
internal static class Movesets
{
    /// <summary>Without it, every attack is the weapon's own, as in vanilla.</summary>
    public const string Feature = "Movesets";

    private static readonly AttackContext[] Contexts =
        [AttackContext.Sprint, AttackContext.Roll, AttackContext.Jump, AttackContext.Plunge, AttackContext.Counter];

    /// <summary>
    /// <para>
    /// The starting movesets, tuned in game: combo steps where they fit the motion, sped up to flow out of a sprint,
    /// roll or jump, and plunges that hold the top of their wind-up until landing.
    /// </para>
    /// <para>
    /// Damage is relative to one swing of the weapon's own primary attack, and trades agility for power. Sprint, roll
    /// and jump attacks are quick but hit no harder than a plain swing (a roll a little less). Standing still is
    /// stronger: a combo's finisher does double, and secondaries up to triple. A plunge does 1.3 rising to about 2
    /// from a great height, and a counter after a perfect block 1.75, the reward for holding your ground. Attacks that
    /// hit twice (dual axes) do half per hit. Stamina is relative to the primary attack too.
    /// </para>
    /// </summary>
    private static readonly Dictionary<WeaponClass, MovesetEntry[]> Defaults = new()
    {
        // Sprint, Roll, Jump, Plunge, Counter
        [WeaponClass.Fists] =
        [
            new("dual_knives_secondary") { Damage = 1f, Stamina = 1f, Stagger = 2f, Force = 2f },
            new("unarmed_attack1") { Damage = 0.9f, Stamina = 0.8f, Windup = 1.15f, Speed = 1.15f },
            new("unarmed_kick") { Damage = 1f, Stamina = 1f, Stagger = 2f, Windup = 1.3f, Speed = 1.3f },
            new("unarmed_kick") { Damage = 1.3f, Stamina = 1.2f, Stagger = 3f, Force = 3f, Windup = 1.3f, Hold = true },
            new("unarmed_attack1") { Damage = 1.75f, Stamina = 0.8f, Stagger = 2f, Windup = 1.2f, Speed = 1.2f },
        ],
        [WeaponClass.Knives] =
        [
            new("knife_stab2") { Damage = 1f, Stamina = 1f, Range = 1.2f },
            new("knife_stab2") { Damage = 0.9f, Stamina = 0.8f, Windup = 1.25f, Speed = 1.25f },
            new("knife_secondary") { Damage = 1f, Stamina = 1f, Windup = 1.8f },
            new("knife_secondary") { Damage = 1.3f, Stamina = 1.2f, Windup = 1.8f, Hold = true },
            new("knife_stab2") { Damage = 1.75f, Stamina = 1f, Windup = 1.25f, Speed = 1.25f },
        ],
        [WeaponClass.DualKnives] =
        [
            new("dual_knives2") { Damage = 1f, Stamina = 1f, Range = 1.2f, Windup = 1.25f, Speed = 1.25f },
            new("dual_knives2") { Damage = 0.9f, Stamina = 0.8f, Windup = 1.3f, Speed = 1.3f },
            new("dual_knives_secondary") { Damage = 1f, Stamina = 1.2f },
            new("dual_knives_secondary") { Damage = 1.3f, Stamina = 1.4f, Hold = true },
            new("dual_knives2") { Damage = 1.75f, Stamina = 1f },
        ],
        [WeaponClass.Swords] =
        [
            new("swing_longsword1") { Damage = 1f, Stamina = 1.1f, Range = 1.2f, Windup = 1.2f, Speed = 1.2f },
            new("swing_longsword2") { Damage = 0.9f, Stamina = 1f },
            new("swing_longsword2") { Damage = 1f, Stamina = 1.2f, Type = MovesetAttackType.Vertical },
            new("swing_longsword2") { Damage = 1.3f, Stamina = 1.4f, Stagger = 2f, Type = MovesetAttackType.Area, Hold = true },
            new("swing_longsword1") { Damage = 1.75f, Stamina = 1f },
        ],
        [WeaponClass.Greatswords] =
        [
            new("greatsword0") { Damage = 1f, Stamina = 1.2f, Range = 1.1f, Windup = 1.3f, Speed = 1.3f },
            new("greatsword_secondary") { Damage = 0.9f, Stamina = 1.2f, Windup = 2f, Speed = 1.5f },
            new("greatsword2") { Damage = 1f, Stamina = 1.3f, Windup = 1.25f, Speed = 1.25f, Hold = true },
            new("greatsword2") { Damage = 1.3f, Stamina = 1.5f, Stagger = 2f, Type = MovesetAttackType.Area, Windup = 1.25f, Speed = 1.25f, Hold = true },
            new("greatsword2") { Damage = 1.75f, Stamina = 1f, Windup = 1.15f, Speed = 1.15f },
        ],
        [WeaponClass.Axes] =
        [
            new("swing_axe1") { Damage = 1f, Stamina = 1.1f, Range = 1.1f, Windup = 1.25f, Speed = 1.25f },
            new("swing_axe2") { Damage = 0.9f, Stamina = 1f, Windup = 1.25f, Speed = 1.25f },
            new("axe_secondary") { Damage = 1f, Stamina = 1.2f, Type = MovesetAttackType.Vertical, Windup = 2f },
            new("axe_secondary") { Damage = 1.3f, Stamina = 1.5f, Stagger = 1.5f, Type = MovesetAttackType.Vertical, Windup = 2f, Speed = 1.2f, Hold = true },
            new("swing_axe2") { Damage = 1.75f, Stamina = 1f, Windup = 1.15f, Speed = 1.15f },
        ],
        [WeaponClass.DualAxes] =
        [
            new("dualaxes_secondary") { Damage = 1f, Stamina = 1.2f, Windup = 1.8f },
            new("dualaxes2") { Damage = 0.5f, Stamina = 1f, Windup = 1.25f, Speed = 1.25f },
            new("swing_axe2") { Damage = 1f, Stamina = 1.2f, Type = MovesetAttackType.Vertical },
            new("swing_axe2") { Damage = 1.3f, Stamina = 1.5f, Stagger = 1.5f, Type = MovesetAttackType.Area, Hold = true },
            new("dualaxes3") { Damage = 1f, Stamina = 1f },
        ],
        [WeaponClass.Battleaxes] =
        [
            new("battleaxe_secondary") { Damage = 0.6f, Stamina = 1.3f, Stagger = 3f, Force = 2f, Angle = 30f, Windup = 1.2f, Speed = 1.2f },
            new("battleaxe_attack2") { Damage = 0.9f, Stamina = 1.1f },
            new("battleaxe_attack2") { Damage = 1f, Stamina = 1.3f, Hold = true },
            new("swing_sledge") { Damage = 1.3f, Stamina = 1.5f, Stagger = 2f, Type = MovesetAttackType.Area, Windup = 2f, Hold = true },
            new("battleaxe_attack1") { Damage = 1.75f, Stamina = 1f },
        ],
        [WeaponClass.Maces] =
        [
            new("swing_longsword2") { Damage = 1f, Stamina = 1.1f },
            new("swing_longsword2") { Damage = 0.9f, Stamina = 1f },
            new("swing_longsword2") { Damage = 1f, Stamina = 1.2f, Type = MovesetAttackType.Vertical, Hold = true },
            new("swing_sledge") { Damage = 1.3f, Stamina = 1.5f, Stagger = 2f, Type = MovesetAttackType.Area, Windup = 1.6f, Hold = true },
            new("swing_longsword1") { Damage = 1.75f, Stamina = 1f, Stagger = 2f },
        ],
        [WeaponClass.Sledges] =
        [
            new("battleaxe_secondary") { Damage = 0.5f, Stamina = 1.3f, Stagger = 3f, Force = 2f, Angle = 30f },
            new("battleaxe_secondary") { Damage = 0.5f, Stamina = 1.2f, Stagger = 3f, Force = 2f, Angle = 30f },
            new("swing_sledge") { Damage = 0.8f, Stamina = 1.2f, Type = MovesetAttackType.Area, Windup = 2.2f, Hold = true },
            new("swing_sledge") { Damage = 1.2f, Stamina = 1.4f, Stagger = 2f, Type = MovesetAttackType.Area, Windup = 2.2f, Hold = true },
            new("swing_sledge") { Damage = 1.75f, Stamina = 1f, Type = MovesetAttackType.Area, Windup = 1.4f },
        ],
        [WeaponClass.Spears] =
        [
            new("spear_poke") { Damage = 1f, Stamina = 1.2f, Range = 1.3f },
            new("spear_poke") { Damage = 0.9f, Stamina = 0.9f },
            new("spear_poke") { Damage = 1f, Stamina = 1f },
            new("spear_poke") { Damage = 1.3f, Stamina = 1.3f, Hold = true },
            new("spear_poke") { Damage = 1.75f, Stamina = 1f },
        ],
        [WeaponClass.Atgeirs] =
        [
            new("atgeir_attack1") { Damage = 1f, Stamina = 1.1f, Range = 1.1f, Windup = 1.15f, Speed = 1.15f },
            new("atgeir_attack1") { Damage = 0.9f, Stamina = 1f, Windup = 1.5f },
            new("atgeir_attack2") { Damage = 1f, Stamina = 1.2f },
            new("atgeir_attack2") { Damage = 1.3f, Stamina = 1.5f, Hold = true },
            new("atgeir_secondary") { Damage = 1.5f, Stamina = 1f, Windup = 1.5f, Speed = 1.2f },
        ],
    };

    private static readonly Dictionary<(WeaponClass, AttackContext), MovesetSettings> Entries = [];

    /// <summary>The attack the next <c>Attack.Clone()</c> in StartAttack should become, set by its prefix.</summary>
    private static MovesetEntry _pending;

    /// <summary>The attack to clone in place of the one StartAttack picked: a stance heavy is built on the primary.</summary>
    private static Attack _pendingBase;

    /// <summary>The attack the last Clone made from a pending attack.</summary>
    private static Attack _lastClone;
    private static float _pendingDamage = 1f;
    private static float _pendingStamina = 1f;

    /// <summary>
    /// Binds every moveset attack in its own section, <c>[Moveset.&lt;Class&gt;.&lt;Context&gt;]</c>, and drops the
    /// single-line entries earlier test builds wrote under <c>[Moveset.&lt;Class&gt;]</c>.
    /// </summary>
    public static void BindConfig(ConfigFile config)
    {
        foreach (KeyValuePair<WeaponClass, MovesetEntry[]> moveset in Defaults)
        {
            for (int i = 0; i < Contexts.Length; i++)
            {
                AttackContext context = Contexts[i];
                Entries[(moveset.Key, context)] = new MovesetSettings(config, $"Moveset.{moveset.Key}.{context}",
                    $"{moveset.Key} attack when {Describe(context)}", moveset.Value[i]);
            }
        }

        RemoveOldEntries(config);
    }

    /// <summary>Forgets the old one-line moveset entries still in the file, so they aren't written back.</summary>
    private static void RemoveOldEntries(ConfigFile config)
    {
        if (AccessTools.Property(typeof(ConfigFile), "OrphanedEntries")?.GetValue(config) is not Dictionary<ConfigDefinition, string> orphans)
        {
            return;
        }

        List<ConfigDefinition> old = [.. orphans.Keys.Where(key => key.Section.StartsWith("Moveset.", StringComparison.Ordinal)
            && key.Section.IndexOf('.', "Moveset.".Length) < 0)];
        if (old.Count == 0)
        {
            return;
        }

        foreach (ConfigDefinition key in old)
        {
            _ = orphans.Remove(key);
        }

        config.Save();
    }

    internal static string Describe(AttackContext context)
    {
        return context switch
        {
            AttackContext.Sprint => "sprinting",
            AttackContext.Roll => "rolling or just after a roll",
            AttackContext.Jump => "in the air",
            AttackContext.Plunge => "falling from a height (see Movesets.PlungeMinHeight)",
            _ => "just after a perfect block",
        };
    }

    /// <summary>
    /// Before <c>Humanoid.StartAttack</c>: for the local player's primary attack, works out the context and picks the
    /// moveset's attack, which the clone made in StartAttack becomes.
    /// </summary>
    public static void BeforeStartAttack(Humanoid humanoid, bool secondaryAttack)
    {
        _pending = null;
        _pendingBase = null;
        if (humanoid is not Player player || player != Player.m_localPlayer)
        {
            return;
        }

        AttackContext context = AttackContexts.Detect(player, out float fallen);
        bool movesets = CombatConfig.MovesetsEnabled.Value;

        // With a weapon in each hand, attacks on the move are the stance's own.
        if (movesets && !secondaryAttack && context != AttackContext.None)
        {
            DualWield.Stances.StanceAttack stance = DualWield.Stances.BeginContext(player, context);
            if (stance != null && HasAnimation(player, stance.Entry.Animation))
            {
                _pending = stance.Entry;
                _pendingDamage = context == AttackContext.Plunge ? PlungeBonus(fallen) : 1f;
                _pendingStamina = context is AttackContext.Sprint or AttackContext.Roll ? ArmourStamina(player) : 1f;
                if (CombatConfig.ShowMovesetMessages.Value)
                {
                    player.Message(MessageHud.MessageType.TopLeft, stance.Describe());
                }

                return;
            }

            DualWield.Stances.Abandon();
        }

        // With a weapon in each hand, the heavy and the plain combo are the stance's.
        if (secondaryAttack || context == AttackContext.None || !movesets)
        {
            DualWield.Stances.StanceAttack stance = DualWield.Stances.Begin(player, secondaryAttack);
            if (stance != null && HasAnimation(player, stance.Entry.Animation))
            {
                _pending = stance.Entry;
                _pendingBase = secondaryAttack ? stance.MainHand.m_shared.m_attack : null;
                _pendingDamage = 1f;
                _pendingStamina = 1f;
                if (CombatConfig.ShowMovesetMessages.Value)
                {
                    player.Message(MessageHud.MessageType.TopLeft, stance.Describe());
                }

                return;
            }

            DualWield.Stances.Abandon();
        }

        if (secondaryAttack || !movesets)
        {
            return;
        }

        WeaponClass weapon = WeaponClasses.Of(player.GetCurrentWeapon());
        if (weapon == WeaponClass.None || context == AttackContext.None
            || !Entries.TryGetValue((weapon, context), out MovesetSettings settings))
        {
            return;
        }

        // Weapon, or an animation the animator doesn't have: the weapon's own attack, as in vanilla.
        MovesetEntry entry = settings.Entry();
        if (entry != null && !HasAnimation(player, entry.Animation))
        {
            if (Warned.Add(entry.Animation))
            {
                ActiveCombatPlugin.Log.LogWarning($"Moveset.{weapon}.{context}: there's no attack animation "
                    + $"'{entry.Animation}', so the weapon's own attack plays");
            }

            entry = null;
        }

        if (entry == null)
        {
            return;
        }

        _pending = entry;
        _pendingDamage = context == AttackContext.Plunge ? PlungeBonus(fallen) : 1f;
        _pendingStamina = context is AttackContext.Sprint or AttackContext.Roll ? ArmourStamina(player) : 1f;
        if (CombatConfig.ShowMovesetMessages.Value)
        {
            player.Message(MessageHud.MessageType.TopLeft, $"{weapon} {context}: {entry.Animation}");
        }
    }

    /// <summary>Animations already warned about, so a missing one is logged once rather than on every attack.</summary>
    private static readonly HashSet<string> Warned = [];

    /// <summary>The player animator's triggers, so a misspelt animation falls back instead of freezing the attack.</summary>
    private static HashSet<int> _triggers;

    private static bool HasAnimation(Player player, string animation)
    {
        if (_triggers == null)
        {
            if (player.m_animator == null)
            {
                return true;
            }

            _triggers = [];
            foreach (AnimatorControllerParameter parameter in player.m_animator.parameters)
            {
                if (parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    _ = _triggers.Add(parameter.nameHash);
                }
            }
        }

        return _triggers.Contains(Animator.StringToHash(animation));
    }

    /// <summary>In place of <c>Attack.Clone()</c> in StartAttack: the clone, turned into the pending moveset attack.</summary>
    public static Attack Clone(Attack attack)
    {
        Attack clone = (_pending != null && _pendingBase != null ? _pendingBase : attack).Clone();
        _lastClone = null;
        if (_pending != null)
        {
            _pending.ApplyTo(clone, _pendingDamage, _pendingStamina);
            MovesetMotion.Started(clone, _pending);
            _lastClone = clone;
        }

        return clone;
    }

    /// <summary>After StartAttack, so nothing else picks up the pending attack.</summary>
    public static void AfterStartAttack(Humanoid humanoid)
    {
        if (_pending != null)
        {
            DualWield.Stances.Started(humanoid, _lastClone);
        }

        _pending = null;
        _pendingBase = null;
        _lastClone = null;
    }

    /// <summary>
    /// Extra plunge damage for the height fallen: none at the minimum height, the full bonus 10 metres above it.
    /// </summary>
    private static float PlungeBonus(float fallen)
    {
        float extra = Mathf.Clamp01((fallen - CombatConfig.PlungeMinHeight.Value) / 10f);
        return 1f + (CombatConfig.PlungeHeightBonus.Value * extra);
    }

    /// <summary>
    /// The stamina factor for sprint and roll attacks from the armour worn (not the weapons in hand): heavy armour's
    /// movement penalty makes them cost more, and light armour's bonus less.
    /// </summary>
    private static float ArmourStamina(Player player)
    {
        float modifier = 0f;
        foreach (ItemDrop.ItemData item in new[] { player.m_chestItem, player.m_legItem, player.m_helmetItem, player.m_shoulderItem, player.m_utilityItem })
        {
            modifier += item?.m_shared.m_movementModifier ?? 0f;
        }

        return Mathf.Clamp(1f - (CombatConfig.ArmourStaminaScale.Value * modifier), 0.5f, 2f);
    }

    /// <summary>Every weapon class with a moveset, for the test kit.</summary>
    public static IEnumerable<WeaponClass> Classes => Defaults.Keys;
}
