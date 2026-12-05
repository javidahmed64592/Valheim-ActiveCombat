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
        [AttackContext.Sprint, AttackContext.Roll, AttackContext.Jump, AttackContext.Counter];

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
        // Sprint, Roll, Jump (a plunge when falling far enough), Counter
        [WeaponClass.Fists] =
        [
            new("unarmed_attack0") { Damage = 1f, Stamina = 1f, Stagger = 2f, Force = 2f },
            new("unarmed_attack1") { Damage = 0.9f, Stamina = 0.8f, Speed = 1.15f },
            new("unarmed_attack0") { Damage = 1f, Stamina = 1f, Stagger = 2f, Speed = 1.3f },
            new("unarmed_attack1") { Damage = 1.75f, Stamina = 0.8f, Stagger = 2f, Windup = 1.2f, Speed = 1.2f },
        ],
        [WeaponClass.Knives] =
        [
            new("knife_stab2") { Damage = 1f, Stamina = 1f, Range = 1.2f },
            new("knife_stab2") { Damage = 0.9f, Stamina = 0.8f, Speed = 1.25f },
            new("knife_stab0") { Damage = 1f, Stamina = 1f },
            new("knife_stab2") { Damage = 1.75f, Stamina = 1f, Windup = 1.25f, Speed = 1.25f },
        ],
        [WeaponClass.DualKnives] =
        [
            new("dual_knives2") { Damage = 1f, Stamina = 1f, Range = 1.2f, Windup = 1.25f, Speed = 1.25f },
            new("dual_knives2") { Damage = 0.9f, Stamina = 0.8f, Speed = 1.3f },
            new("dual_knives1") { Damage = 1f, Stamina = 1.2f },
            new("dual_knives2") { Damage = 1.75f, Stamina = 1f },
        ],
        [WeaponClass.Swords] =
        [
            new("swing_longsword1") { Damage = 1f, Stamina = 1.1f, Range = 1.2f, Windup = 1.2f, Speed = 1.2f },
            new("swing_longsword2") { Damage = 0.9f, Stamina = 1f },
            new("swing_longsword2") { Damage = 1f, Stamina = 1.2f, Type = MovesetAttackType.Vertical },
            new("swing_longsword1") { Damage = 1.75f, Stamina = 1f },
        ],
        [WeaponClass.Greatswords] =
        [
            new("greatsword0") { Damage = 1f, Stamina = 1.2f, Range = 1.1f, Windup = 1.3f, Speed = 1.3f },
            new("greatsword_secondary") { Damage = 0.9f, Stamina = 1.2f, Speed = 1.5f },
            new("greatsword2") { Damage = 1f, Stamina = 1.3f, Speed = 1.25f },
            new("greatsword2") { Damage = 1.75f, Stamina = 1f, Windup = 1.15f, Speed = 1.15f },
        ],
        [WeaponClass.Axes] =
        [
            new("swing_axe1") { Damage = 1f, Stamina = 1.1f, Range = 1.1f, Windup = 1.25f, Speed = 1.25f },
            new("swing_axe2") { Damage = 0.9f, Stamina = 1f, Speed = 1.25f },
            new("swing_axe1") { Damage = 1f, Stamina = 1.2f, Type = MovesetAttackType.Vertical },
            new("swing_axe1") { Damage = 1.75f, Stamina = 1f, Windup = 1.15f, Speed = 1.15f },
        ],
        [WeaponClass.DualAxes] =
        [
            new("dualaxes2") { Damage = 1f, Stamina = 1.2f, Windup = 1.8f },
            new("dualaxes2") { Damage = 0.5f, Stamina = 1f, Speed = 1.25f },
            new("swing_axe2") { Damage = 1f, Stamina = 1.2f, Type = MovesetAttackType.Vertical },
            new("dualaxes3") { Damage = 1f, Stamina = 1f },
        ],
        [WeaponClass.Battleaxes] =
        [
            new("battleaxe_attack1") { Damage = 0.6f, Stamina = 1.3f, Stagger = 3f, Force = 2f, Angle = 30f, Windup = 1.2f, Speed = 1.2f },
            new("battleaxe_attack2") { Damage = 0.9f, Stamina = 1.1f },
            new("battleaxe_attack2") { Damage = 1f, Stamina = 1.3f },
            new("battleaxe_attack1") { Damage = 1.75f, Stamina = 1f },
        ],
        [WeaponClass.Maces] =
        [
            new("swing_longsword1") { Damage = 1f, Stamina = 1.1f },
            new("swing_longsword1") { Damage = 0.9f, Stamina = 1f },
            new("swing_longsword2") { Damage = 1f, Stamina = 1.2f, Type = MovesetAttackType.Vertical },
            new("swing_longsword1") { Damage = 1.75f, Stamina = 1f, Stagger = 2f },
        ],
        [WeaponClass.Sledges] =
        [
            new("battleaxe_attack1") { Damage = 0.5f, Stamina = 1.3f, Stagger = 3f, Force = 2f, Angle = 30f },
            new("battleaxe_secondary") { Damage = 0.5f, Stamina = 1.2f, Stagger = 3f, Force = 2f, Angle = 30f },
            new("swing_sledge") { Damage = 0.8f, Stamina = 1.2f, Type = MovesetAttackType.Area },
            new("swing_sledge") { Damage = 1.75f, Stamina = 1f, Type = MovesetAttackType.Area, Windup = 1.4f },
        ],
        [WeaponClass.Spears] =
        [
            new("spear_poke") { Damage = 1f, Stamina = 1.2f, Range = 1.3f },
            new("spear_poke") { Damage = 0.9f, Stamina = 0.9f },
            new("spear_poke") { Damage = 1f, Stamina = 1f },
            new("spear_poke") { Damage = 1.75f, Stamina = 1f },
        ],
        [WeaponClass.Atgeirs] =
        [
            new("battleaxe_attack1") { Damage = 1f, Stamina = 1.1f, Range = 1.1f, Windup = 1.15f, Speed = 1.15f },
            new("battleaxe_attack0") { Damage = 0.9f, Stamina = 1f },
            new("atgeir_attack2") { Damage = 1f, Stamina = 1.2f },
            new("battleaxe_attack1") { Damage = 1.5f, Stamina = 1f, Windup = 1.5f, Speed = 1.2f },
        ],
    };

    private static readonly Dictionary<(WeaponClass, AttackContext), MovesetSettings> Entries = [];

    /// <summary>The attack the next <c>Attack.Clone()</c> in StartAttack should become, set by its prefix.</summary>
    private static MovesetEntry _pending;

    /// <summary>The attack to clone in place of the one StartAttack picked: a stance heavy is built on the primary.</summary>
    private static Attack _pendingBase;

    /// <summary>The pending attack is a plunge that hits everything around the landing.</summary>
    private static bool _pendingArea;

    /// <summary>The pending attack is a plunge, which always holds until landing.</summary>
    private static bool _pendingPlunge;

    /// <summary>The pending attack is a jump or roll attack, so its wind-up takes their common length.</summary>
    private static bool _pendingQuick;

    /// <summary>The attack the last Clone made from a pending attack.</summary>
    private static Attack _lastClone;
    private static float _pendingDamage = 1f;
    private static float _pendingStamina = 1f;

    /// <summary>
    /// Binds every moveset attack in its own section, <c>[Moveset.&lt;Class&gt;.&lt;Context&gt;]</c>, and drops the
    /// single-line entries earlier test builds wrote under <c>[Moveset.&lt;Class&gt;]</c> and the old plunge sections.
    /// </summary>
    /// <remarks>
    /// Runs in the plugin's Start, after every plugin's Awake, so the animation lists offered in each section include
    /// those other mods add, and their weapon classes are bound with the built-in ones.
    /// </remarks>
    public static void BindConfig(ConfigFile config)
    {
        foreach (KeyValuePair<WeaponClass, MovesetEntry[]> moveset in Defaults)
        {
            Bind(config, moveset.Key, moveset.Value);
        }

        IsBound = true;
        foreach (AddedClass added in Added)
        {
            Bind(added.Config, added.Class, added.Defaults);
        }
    }

    private static void Bind(ConfigFile config, WeaponClass weapon, MovesetEntry[] defaults)
    {
        for (int i = 0; i < Contexts.Length; i++)
        {
            AttackContext context = Contexts[i];
            Entries[(weapon, context)] = new MovesetSettings(config, $"Moveset.{weapon}.{context}",
                $"{weapon} attack when {Describe(context)}", defaults[i]);
        }
    }

    /// <summary>A weapon class another mod added, with its starting moveset and the config file it lives in.</summary>
    private sealed class AddedClass(ConfigFile config, WeaponClass weapon, MovesetEntry[] defaults, string testKitPrefab)
    {
        public ConfigFile Config { get; } = config;
        public WeaponClass Class { get; } = weapon;
        public MovesetEntry[] Defaults { get; } = defaults;
        public string TestKitPrefab { get; } = testKitPrefab;
    }

    private static readonly List<AddedClass> Added = [];

    /// <summary>The built-in movesets are bound, so classes added from now on are bound straight away.</summary>
    public static bool IsBound { get; private set; }

    /// <summary>
    /// Adds another mod's weapon class, with its sprint, roll, jump and counter attacks in that order (null for the
    /// weapon's own), bound in that mod's config file.
    /// </summary>
    public static void AddClass(ConfigFile config, WeaponClass weapon, MovesetEntry[] defaults, string testKitPrefab)
    {
        AddedClass added = new(config, weapon, defaults, testKitPrefab);
        Added.Add(added);
        if (IsBound)
        {
            Bind(config, weapon, defaults);
        }
    }

    /// <summary>The config files other mods' weapon classes live in, so reloading the config reloads them too.</summary>
    public static IEnumerable<ConfigFile> AddedConfigs => Added.Select(added => added.Config).Distinct();

    /// <summary>A weapon of each class other mods added for the test kit, and a second of those that can be dual wielded.</summary>
    public static IEnumerable<string> AddedTestKit()
    {
        foreach (AddedClass added in Added)
        {
            if (string.IsNullOrEmpty(added.TestKitPrefab))
            {
                continue;
            }

            yield return added.TestKitPrefab;
            if (added.Class.DualWieldAs != null)
            {
                yield return added.TestKitPrefab;
            }
        }
    }

    /// <summary>
    /// Per-attack fields that were settings before 0.6.0 and now keep the attack's own values. HoldUntilLanding is gone:
    /// a plunge always holds until landing and other attacks never do.
    /// </summary>
    private static readonly HashSet<string> RemovedFields =
        ["Stagger", "Knockback", "Reach", "Arc", "HitType", "WindupSpeed", "SwingSpeed", "HoldUntilLanding"];

    private static bool IsAttackSection(string section)
    {
        return section.StartsWith("Moveset.", StringComparison.Ordinal) || section.StartsWith("Stance.", StringComparison.Ordinal);
    }

    /// <summary>
    /// Forgets old moveset and stance entries still in the file, so they aren't written back. Runs after both are
    /// bound, so only entries no longer used are left as orphans.
    /// </summary>
    public static void RemoveOldEntries(ConfigFile config)
    {
        if (AccessTools.Property(typeof(ConfigFile), "OrphanedEntries")?.GetValue(config) is not Dictionary<ConfigDefinition, string> orphans)
        {
            return;
        }

        // The one-line entries of early test builds, the plunge sections from before plunges became jump attacks, and
        // the per-attack fields that are no longer settings.
        List<ConfigDefinition> old = [.. orphans.Keys.Where(key =>
            (key.Section.StartsWith("Moveset.", StringComparison.Ordinal) && key.Section.IndexOf('.', "Moveset.".Length) < 0)
            || (IsAttackSection(key.Section)
                && (key.Section.EndsWith(".Plunge", StringComparison.Ordinal) || RemovedFields.Contains(key.Key))))];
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
            AttackContext.Jump or AttackContext.Plunge => "in the air (a plunge when falling far enough, see Movesets.PlungeDamage)",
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
        _pendingArea = false;
        _pendingPlunge = false;
        _pendingQuick = false;
        if (humanoid is not Player player || player != Player.m_localPlayer)
        {
            return;
        }

        AttackContext context = AttackContexts.Detect(player, out float height);
        // With every part switched off, movesets are off.
        bool movesets = CombatConfig.MovesetsEnabled.Value && MovesetParts.Any;

        // With a weapon in each hand, attacks on the move are the stance's own.
        if (movesets && !secondaryAttack && context != AttackContext.None)
        {
            DualWield.Stances.StanceAttack stance = DualWield.Stances.BeginContext(player, context);
            MovesetEntry parts = MovesetParts.Apply(stance?.Entry);
            if (parts != null && HasAnimation(player, parts.Animation))
            {
                SetPending(player, parts, context, height);
                _pendingBase = stance.Source?.m_shared.m_attack;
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
                _pendingBase = stance.Source?.m_shared.m_attack;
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
            || !Entries.TryGetValue((weapon, AttackContexts.Setting(context)), out MovesetSettings settings))
        {
            return;
        }

        // Weapon, or an animation the animator doesn't have: the weapon's own attack, as in vanilla.
        MovesetEntry entry = MovesetParts.Apply(settings.Entry());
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

        SetPending(player, entry, context, height);
        if (CombatConfig.ShowMovesetMessages.Value)
        {
            player.Message(MessageHud.MessageType.TopLeft, $"{weapon} {context}: {entry.Animation ?? "weapon's own animation"}");
        }
    }

    /// <summary>
    /// Makes the moveset attack the one StartAttack's clone becomes. A plunge's extra damage, area hit and hold, and
    /// the armour's stamina factor, follow the same switches as the attack's own parts.
    /// </summary>
    private static void SetPending(Player player, MovesetEntry entry, AttackContext context, float height)
    {
        bool plunge = context == AttackContext.Plunge;
        _pending = entry;
        _pendingDamage = plunge && MovesetParts.DamageAndStamina ? PlungeBonus(height) : 1f;
        _pendingArea = plunge && CombatConfig.PlungeHitsArea.Value && MovesetParts.WeaponModifiers;
        _pendingPlunge = plunge && MovesetParts.AnimationModifiers;
        _pendingQuick = context is AttackContext.Jump or AttackContext.Plunge or AttackContext.Roll && MovesetParts.AnimationModifiers;
        _pendingStamina = context is AttackContext.Sprint or AttackContext.Roll && MovesetParts.DamageAndStamina
            ? ArmourStamina(player)
            : 1f;
    }

    /// <summary>Animations already warned about, so a missing one is logged once rather than on every attack.</summary>
    private static readonly HashSet<string> Warned = [];

    /// <summary>The player animator's triggers, so a misspelt animation falls back instead of freezing the attack.</summary>
    private static HashSet<int> _triggers;

    private static bool HasAnimation(Player player, string animation)
    {
        // No animation: the weapon's own plays.
        if (animation == null)
        {
            return true;
        }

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

        // Other mods' animations are played by those mods, so the animator has no trigger for them.
        return _triggers.Contains(Animator.StringToHash(animation)) || MovesetAnimations.IsAdded(animation);
    }

    /// <summary>In place of <c>Attack.Clone()</c> in StartAttack: the clone, turned into the pending moveset attack.</summary>
    public static Attack Clone(Attack attack)
    {
        Attack clone = (_pending != null && _pendingBase != null ? _pendingBase : attack).Clone();
        _lastClone = null;
        if (_pending != null)
        {
            _pending.ApplyTo(clone, _pendingDamage, _pendingStamina);
            if (_pendingArea)
            {
                MovesetEntry.MakeArea(clone);
            }

            MovesetMotion.Started(clone, _pending, _pendingPlunge, _pendingQuick);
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
    /// A plunge's damage: the jump attack's times PlungeDamage, rising by the height bonus over the 10 metres above
    /// the minimum height, measured to the ground below when the attack starts.
    /// </summary>
    private static float PlungeBonus(float height)
    {
        float extra = Mathf.Clamp01((height - CombatConfig.PlungeMinHeight.Value) / 10f);
        return CombatConfig.PlungeDamage.Value * (1f + (CombatConfig.PlungeHeightBonus.Value * extra));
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
}
