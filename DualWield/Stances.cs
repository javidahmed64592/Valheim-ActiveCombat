using System.Collections.Generic;

using ActiveCombat.Core;
using ActiveCombat.Movesets;

using BepInEx.Configuration;

using UnityEngine;

namespace ActiveCombat.DualWield;

/// <summary>
/// <para>
/// Power stances: with a weapon in each hand, the primary attack becomes the stance's combo and the secondary attack
/// its heavy, both made from the game's own dual-weapon animations. With an empty main hand and an off-hand weapon,
/// an off-hand stance: the weapon's own one-handed combo, mirrored to swing from the left hand, and the kick as heavy.
/// The game has no left-hand spear poke, so a spear in the left hand pokes mirrored.
/// Each hit uses the weapon in the hand that strikes, for its damage, skill experience, durability and effects; a hit
/// with both hands strikes once with each weapon at half the damage. The combo's last step gets the weapon's finisher bonus, as a vanilla combo does.
/// </para>
/// <para>
/// The steps chain like a vanilla combo: the next attack can cut in at the animation's chain point, and the combo
/// starts again if you wait. Each stance has its own sprint, roll, jump and counter attacks too.
/// </para>
/// </summary>
internal static class Stances
{
    private const int MaxSteps = 4;

    /// <summary>One stance's starting combo and heavy: animation, hands, damage, stamina and mirroring per step.</summary>
    private sealed class Defaults((string Animation, StanceHands Hands, float Damage, float Stamina, bool Mirror)[] steps,
        (string Animation, StanceHands Hands, float Damage, float Stamina, bool Mirror) heavy)
    {
        public readonly (string Animation, StanceHands Hands, float Damage, float Stamina, bool Mirror)[] Steps = steps;
        public readonly (string Animation, StanceHands Hands, float Damage, float Stamina, bool Mirror) Heavy = heavy;
    }

    /// <summary>
    /// The starting stances. Which hand each animation strikes with was read from the animations' arm motion; the
    /// knife stab in Main-gauche is the unarmed left jab. A heavy strikes with both weapons at full damage each.
    /// </summary>
    private static readonly Dictionary<DualStance, Defaults> Starting = new()
    {
        [DualStance.TwinBlades] = new(
        [
            ("dual_knives0", StanceHands.Right, 1f, 1f, false),
            ("dual_knives1", StanceHands.Left, 1f, 1f, false),
            ("dual_knives2", StanceHands.Both, 1f, 1.2f, false),
        ], ("dual_knives_secondary", StanceHands.Both, 2f, 2f, false)),
        [DualStance.TwinChops] = new(
        [
            ("dualaxes0", StanceHands.Left, 1f, 1f, false),
            ("dualaxes1", StanceHands.Left, 1f, 1f, false),
            ("dualaxes2", StanceHands.LeftThenRight, 0.75f, 1.2f, false),
            ("dualaxes3", StanceHands.RightThenLeft, 0.6f, 1.4f, false),
        ], ("dualaxes_secondary", StanceHands.Both, 2f, 2f, false)),
        [DualStance.SwordPair] = new(
        [
            ("swing_longsword0", StanceHands.Right, 1f, 1f, false),
            ("dualaxes1", StanceHands.Left, 1f, 1f, false),
            ("dualaxes2", StanceHands.LeftThenRight, 0.6f, 1.4f, false),
        ], ("dualaxes_secondary", StanceHands.Both, 2f, 2f, false)),
        [DualStance.MainGauche] = new(
        [
            ("WeaponStep1", StanceHands.Right, 1f, 1f, false),
            ("dual_knives1", StanceHands.Left, 1f, 1f, false),
            ("WeaponStep3", StanceHands.Right, 1f, 1f, false),
        ], ("dual_knives_secondary", StanceHands.Both, 2f, 2f, false)),

        // Off-hand stances: the off-hand weapon's own combo, played mirrored (see StanceMirror). No heavy of their
        // own, so the fists' kick plays.
        [DualStance.OffHandKnife] = OffHandCombo(),
        [DualStance.OffHandSword] = OffHandCombo(),
        [DualStance.OffHandAxe] = OffHandCombo(),
        [DualStance.OffHandMace] = OffHandCombo(),
        [DualStance.OffHandSpear] = OffHandCombo(),

        // Spear stances: the game has no left-hand poke, so the left spear pokes mirrored. No heavy of their own, so the
        // main-hand weapon's own secondary plays: a spear is thrown. The game's two-handed thrusts (atgeir) hold
        // one-handed spears the wrong way round. Every step is a step of the striking weapon's own combo: a spear's
        // single poke, or the steps of a spear-like weapon from another mod with a combo of its own (Warfare's
        // warpikes, which a spear's poke holds the wrong way round). Two steps in a row are never the same one, as
        // such combos' steps often can't restart themselves.
        [DualStance.SpearPair] = new(
        [
            ("WeaponStep1", StanceHands.Right, 1f, 1f, false),
            ("OffHandStep2", StanceHands.Left, 1f, 1f, true),
            ("WeaponStep3", StanceHands.Right, 1f, 1f, false),
        ], (StanceStepSettings.None, StanceHands.Right, 1f, 1f, false)),
        [DualStance.SpearAndBlade] = new(
        [
            ("WeaponStep1", StanceHands.Right, 1f, 1f, false),
            ("OffHandStep1", StanceHands.Left, 1f, 1f, true),
            ("WeaponStep3", StanceHands.Right, 1f, 1f, false),
        ], (StanceStepSettings.None, StanceHands.Right, 1f, 1f, false)),
        [DualStance.BladeAndSpear] = new(
        [
            ("WeaponStep1", StanceHands.Right, 1f, 1f, false),
            ("OffHandStep1", StanceHands.Left, 1f, 1f, true),
            ("WeaponStep3", StanceHands.Right, 1f, 1f, false),
        ], (StanceStepSettings.None, StanceHands.Right, 1f, 1f, false)),
    };

    private static Defaults OffHandCombo()
    {
        return new(
        [
            ("WeaponStep1", StanceHands.Left, 1f, 1f, true),
            ("WeaponStep2", StanceHands.Left, 1f, 1f, true),
            ("WeaponStep3", StanceHands.Left, 1f, 1f, true),
        ], (StanceStepSettings.None, StanceHands.Right, 1f, 1f, false));
    }

    private static readonly AttackContext[] Contexts =
        [AttackContext.Sprint, AttackContext.Roll, AttackContext.Jump, AttackContext.Counter];

    /// <summary>
    /// Each stance's context attacks, in the order Sprint, Roll, Jump, Counter. Damage follows the movesets: sprint and
    /// jump as a plain swing, a roll a little less, and a counter 1.75. From a height the jump attack is a plunge,
    /// stronger, hitting all around and held until landing (see Movesets.PlungeDamage).
    /// It's the attack's total, so a both-hand hit splits it between the weapons and a two-hit animation (dualaxes3)
    /// deals it per hit.
    /// </summary>
    private static readonly Dictionary<DualStance, (MovesetEntry Entry, StanceHands Hands)[]> ContextDefaults = new()
    {
        [DualStance.TwinBlades] =
        [
            (new("dual_knives2") { Damage = 1f, Stamina = 1f, Range = 1.2f, Windup = 1.25f, Speed = 1.25f }, StanceHands.Both),
            (new("dual_knives2") { Damage = 0.9f, Stamina = 0.8f, Speed = 1.3f }, StanceHands.Both),
            (new("dual_knives0") { Damage = 1f, Stamina = 1.2f }, StanceHands.Right),
            (new("dual_knives2") { Damage = 1.75f, Stamina = 1f }, StanceHands.Both),
        ],
        [DualStance.TwinChops] =
        [
            (new("dualaxes0") { Damage = 1f, Stamina = 1.2f, Windup = 1.8f }, StanceHands.Left),
            (new("dualaxes2") { Damage = 0.5f, Stamina = 1f, Speed = 1.25f }, StanceHands.LeftThenRight),
            (new("dualaxes0") { Damage = 1f, Stamina = 1.2f }, StanceHands.Left),
            (new("dualaxes3") { Damage = 0.9f, Stamina = 1f }, StanceHands.RightThenLeft),
        ],
        [DualStance.SwordPair] =
        [
            (new("swing_longsword1") { Damage = 1f, Stamina = 1.1f, Range = 1.2f, Windup = 1.2f, Speed = 1.2f }, StanceHands.Right),
            (new("dualaxes0") { Damage = 0.9f, Stamina = 1f, Speed = 1.25f }, StanceHands.Left),
            (new("dualaxes0") { Damage = 1f, Stamina = 1.2f }, StanceHands.Left),
            (new("dualaxes3") { Damage = 0.9f, Stamina = 1f }, StanceHands.RightThenLeft),
        ],
        [DualStance.MainGauche] =
        [
            (new("swing_longsword1") { Damage = 1f, Stamina = 1.1f, Range = 1.2f, Windup = 1.2f, Speed = 1.2f }, StanceHands.Right),
            (new("dualaxes0") { Damage = 0.9f, Stamina = 0.8f, Speed = 1.15f }, StanceHands.Left),
            (new("swing_longsword2") { Damage = 1f, Stamina = 1.2f, Type = MovesetAttackType.Vertical }, StanceHands.Right),
            (new("dual_knives1") { Damage = 1.75f, Stamina = 0.8f, Stagger = 2f, Windup = 1.2f, Speed = 1.2f }, StanceHands.Left),
        ],
        // Off-hand stances: the weapon's own one-handed animations, played mirrored.
        [DualStance.OffHandKnife] =
        [
            (new("knife_stab2") { Damage = 1f, Stamina = 1f, Range = 1.2f, Windup = 1.25f, Speed = 1.25f, Mirror = true }, StanceHands.Left),
            (new("knife_stab0") { Damage = 0.9f, Stamina = 0.8f, Speed = 1.3f, Mirror = true }, StanceHands.Left),
            (new("knife_secondary") { Damage = 1f, Stamina = 1.2f, Mirror = true }, StanceHands.Left),
            (new("knife_stab2") { Damage = 1.75f, Stamina = 0.8f, Stagger = 2f, Windup = 1.2f, Speed = 1.2f, Mirror = true }, StanceHands.Left),
        ],
        [DualStance.OffHandSword] =
        [
            (new("swing_longsword1") { Damage = 1f, Stamina = 1.1f, Range = 1.2f, Windup = 1.2f, Speed = 1.2f, Mirror = true }, StanceHands.Left),
            (new("swing_longsword1") { Damage = 0.9f, Stamina = 0.8f, Speed = 1.25f, Mirror = true }, StanceHands.Left),
            (new("swing_longsword2") { Damage = 1f, Stamina = 1.2f, Type = MovesetAttackType.Vertical, Mirror = true }, StanceHands.Left),
            (new("swing_longsword1") { Damage = 1.75f, Stamina = 0.8f, Stagger = 2f, Windup = 1.2f, Speed = 1.2f, Mirror = true }, StanceHands.Left),
        ],
        [DualStance.OffHandAxe] =
        [
            (new("swing_axe0") { Damage = 1f, Stamina = 1.2f, Windup = 1.2f, Mirror = true }, StanceHands.Left),
            (new("swing_axe1") { Damage = 0.9f, Stamina = 0.8f, Speed = 1.25f, Mirror = true }, StanceHands.Left),
            (new("axe_secondary") { Damage = 1f, Stamina = 1.2f, Type = MovesetAttackType.Vertical, Mirror = true }, StanceHands.Left),
            (new("swing_axe2") { Damage = 1.75f, Stamina = 0.8f, Stagger = 2f, Windup = 1.2f, Speed = 1.2f, Mirror = true }, StanceHands.Left),
        ],
        [DualStance.OffHandMace] =
        [
            (new("swing_longsword1") { Damage = 1f, Stamina = 1.2f, Windup = 1.2f, Mirror = true }, StanceHands.Left),
            (new("swing_longsword1") { Damage = 0.9f, Stamina = 0.8f, Speed = 1.25f, Mirror = true }, StanceHands.Left),
            (new("swing_longsword2") { Damage = 1f, Stamina = 1.2f, Type = MovesetAttackType.Vertical, Mirror = true }, StanceHands.Left),
            (new("swing_longsword2") { Damage = 1.75f, Stamina = 0.8f, Stagger = 2f, Windup = 1.2f, Speed = 1.2f, Mirror = true }, StanceHands.Left),
        ],
        // Off-hand spear: the weapon leads, so WeaponStep is its own combo (a spear's poke).
        [DualStance.OffHandSpear] =
        [
            (new("WeaponStep1") { Damage = 1f, Stamina = 1.2f, Range = 1.3f, Mirror = true }, StanceHands.Left),
            (new("WeaponStep3") { Damage = 0.9f, Stamina = 0.9f, Speed = 1.2f, Mirror = true }, StanceHands.Left),
            (new("WeaponStep1") { Damage = 1f, Stamina = 1f, Mirror = true }, StanceHands.Left),
            (new("WeaponStep1") { Damage = 1.75f, Stamina = 0.8f, Stagger = 2f, Windup = 1.2f, Speed = 1.2f, Mirror = true }, StanceHands.Left),
        ],

        // Spear stances: steps of the striking weapon's own combo, a spear's poke (see the combos above). The game's
        // two-handed thrusts (atgeir) hold one-handed spears the wrong way round, so there's no two-spear attack. With a
        // spear in the off-hand, it makes these attacks, as it makes the combos' follow-ups.
        [DualStance.SpearPair] =
        [
            (new("OffHandStep1") { Damage = 1f, Stamina = 1.2f, Range = 1.3f, Mirror = true }, StanceHands.Left),
            (new("OffHandStep3") { Damage = 0.9f, Stamina = 0.9f, Speed = 1.2f, Mirror = true }, StanceHands.Left),
            (new("OffHandStep1") { Damage = 1f, Stamina = 1f, Mirror = true }, StanceHands.Left),
            (new("OffHandStep1") { Damage = 1.75f, Stamina = 0.8f, Stagger = 2f, Windup = 1.2f, Speed = 1.2f, Mirror = true }, StanceHands.Left),
        ],
        [DualStance.SpearAndBlade] =
        [
            (new("WeaponStep1") { Damage = 1f, Stamina = 1.2f, Range = 1.3f }, StanceHands.Right),
            (new("WeaponStep3") { Damage = 0.9f, Stamina = 0.9f, Speed = 1.2f }, StanceHands.Right),
            (new("WeaponStep1") { Damage = 1f, Stamina = 1f }, StanceHands.Right),
            (new("WeaponStep1") { Damage = 1.75f, Stamina = 0.8f, Stagger = 2f, Windup = 1.2f, Speed = 1.2f }, StanceHands.Right),
        ],
        [DualStance.BladeAndSpear] =
        [
            (new("OffHandStep1") { Damage = 1f, Stamina = 1.2f, Range = 1.3f, Mirror = true }, StanceHands.Left),
            (new("OffHandStep3") { Damage = 0.9f, Stamina = 0.9f, Speed = 1.2f, Mirror = true }, StanceHands.Left),
            (new("OffHandStep1") { Damage = 1f, Stamina = 1f, Mirror = true }, StanceHands.Left),
            (new("OffHandStep1") { Damage = 1.75f, Stamina = 0.8f, Stagger = 2f, Windup = 1.2f, Speed = 1.2f, Mirror = true }, StanceHands.Left),
        ],
    };

    private static readonly Dictionary<(DualStance, AttackContext), MovesetSettings> ContextAttacks = [];

    private static readonly Dictionary<DualStance, StanceStepSettings[]> Combos = [];
    private static readonly Dictionary<DualStance, StanceStepSettings> Heavies = [];

    /// <summary>The attack and step of the last stance combo attack, to carry the combo on.</summary>
    private static Attack _lastAttack;
    private static int _lastStep;

    /// <summary>The stance attack being started, and the one in progress with its hits so far.</summary>
    private static StanceAttack _starting;
    private static StanceAttack _current;

    public static void BindConfig(ConfigFile config)
    {
        foreach (KeyValuePair<DualStance, Defaults> stance in Starting)
        {
            StanceStepSettings[] steps = new StanceStepSettings[MaxSteps];
            for (int i = 0; i < MaxSteps; i++)
            {
                (string animation, StanceHands hands, float damage, float stamina, bool mirror) = i < stance.Value.Steps.Length
                    ? stance.Value.Steps[i]
                    : (StanceStepSettings.None, StanceHands.Right, 1f, 1f, false);
                steps[i] = new StanceStepSettings(config, $"Stance.{stance.Key}.Step{i + 1}",
                    $"{stance.Key} combo's step {i + 1}", animation, hands, damage, stamina, mirror);
            }

            Combos[stance.Key] = steps;
            (string heavy, StanceHands heavyHands, float heavyDamage, float heavyStamina, bool heavyMirror) = stance.Value.Heavy;
            Heavies[stance.Key] = new StanceStepSettings(config, $"Stance.{stance.Key}.Heavy", $"{stance.Key} heavy attack",
                heavy, heavyHands, heavyDamage, heavyStamina, heavyMirror);

            for (int i = 0; i < Contexts.Length; i++)
            {
                (MovesetEntry entry, StanceHands hands) = ContextDefaults[stance.Key][i];
                ContextAttacks[(stance.Key, Contexts[i])] = new MovesetSettings(config, $"Stance.{stance.Key}.{Contexts[i]}",
                    $"{stance.Key} attack when {Movesets.Movesets.Describe(Contexts[i])}", entry, hands);
            }
        }
    }

    /// <summary>
    /// Before StartAttack: the stance attack the player is about to make, or null to leave it to movesets and the
    /// weapon. A heavy is built on the main-hand weapon's primary attack, not its secondary, so its damage is the
    /// step's own. An attack only the off-hand weapon strikes is built on that weapon's.
    /// </summary>
    public static StanceAttack Begin(Player player, bool secondary)
    {
        _starting = null;
        DualStance stance = DualStances.Of(player);
        if (stance == DualStance.None)
        {
            return null;
        }

        // With an empty main hand, the fists are the main hand, and the stance's attacks are built on the off-hand weapon.
        ItemDrop.ItemData mainHand = MainHand(player, stance);
        ItemDrop.ItemData source = DualStances.IsOffHandOnly(stance) ? player.m_leftItem : mainHand;
        if (secondary)
        {
            StanceStep heavy = Heavies[stance].Step(mainHand, player.m_leftItem);
            _starting = heavy == null ? null : new StanceAttack(stance, heavy, -1, 0, BuiltOn(player, heavy.Hands, mainHand), "heavy");
            return _starting;
        }

        StanceStepSettings[] settings = Combos[stance];
        List<StanceStep> combo = [];
        foreach (StanceStepSettings step in settings)
        {
            StanceStep resolved = step.Step(source, player.m_leftItem);
            if (resolved == null)
            {
                break;
            }

            combo.Add(resolved);
        }

        if (combo.Count == 0)
        {
            return null;
        }

        // Carries on from the last stance attack while it's still running or just ended, as a vanilla combo does.
        Attack previous = player.m_currentAttack ?? player.m_previousAttack;
        int next = previous != null && previous == _lastAttack && player.m_timeSinceLastAttack <= 0.2f ? _lastStep + 1 : 0;
        if (next >= combo.Count)
        {
            next = 0;
        }

        _starting = new StanceAttack(stance, combo[next], next, combo.Count, BuiltOn(player, combo[next].Hands, source), $"step {next + 1}");
        return _starting;
    }

    /// <summary>
    /// Before StartAttack, for an attack made sprinting, rolling, jumping, plunging or countering: the stance's own
    /// attack for it, or null when not dual wielding or when it's set to Weapon (the main-hand weapon's moveset then
    /// plays).
    /// </summary>
    public static StanceAttack BeginContext(Player player, AttackContext context)
    {
        _starting = null;
        DualStance stance = DualStances.Of(player);
        if (stance == DualStance.None || !ContextAttacks.TryGetValue((stance, AttackContexts.Setting(context)), out MovesetSettings settings))
        {
            return null;
        }

        MovesetEntry entry = settings.Entry();
        if (entry == null)
        {
            return null;
        }

        ItemDrop.ItemData source = DualStances.IsOffHandOnly(stance) ? player.m_leftItem : player.m_rightItem;
        entry.Animation = StanceStepSettings.Resolve(entry.Animation, source, player.m_leftItem);
        if (entry.Animation == null)
        {
            return null;
        }

        _starting = new StanceAttack(stance, new StanceStep(entry, settings.Hands), -1, 0, BuiltOn(player, settings.Hands, source), context.ToString());
        return _starting;
    }

    /// <summary>The main-hand weapon: the fists in an off-hand stance.</summary>
    private static ItemDrop.ItemData MainHand(Humanoid humanoid, DualStance stance)
    {
        return DualStances.IsOffHandOnly(stance) ? humanoid.m_unarmedWeapon?.m_itemData : humanoid.m_rightItem;
    }

    /// <summary>
    /// The weapon a stance attack is built on: the off-hand weapon for one only it strikes, so the swing's sound,
    /// effects and stamina are the weapon that swings; otherwise the lead weapon.
    /// </summary>
    private static ItemDrop.ItemData BuiltOn(Humanoid humanoid, StanceHands hands, ItemDrop.ItemData lead)
    {
        return hands == StanceHands.Left && OffHand.IsEligible(humanoid.m_leftItem) ? humanoid.m_leftItem : lead;
    }

    /// <summary>
    /// The stance attack about to start: whether its animation plays mirrored, and which hands' weapons swing in it.
    /// False when it isn't a stance attack.
    /// </summary>
    public static bool StartingAttack(out bool mirrored, out bool left, out bool right)
    {
        StanceAttack stance = _starting;
        mirrored = stance?.Entry is { Animation: not null, Mirror: true };
        left = stance != null && stance.Hands != StanceHands.Right;
        right = stance != null && stance.Hands != StanceHands.Left;
        return stance != null;
    }

    /// <summary>The stance attack about to start won't, e.g. its animation is missing.</summary>
    public static void Abandon()
    {
        _starting = null;
    }

    /// <summary>
    /// After StartAttack made the attack: sets its combo position, so the next step can cut in at the animation's
    /// chain point and the last step gets the finisher bonus. Start itself saw no combo, so it played the step's
    /// animation as it is.
    /// </summary>
    public static void Started(Humanoid humanoid, Attack attack)
    {
        StanceAttack stance = _starting;
        _starting = null;
        if (stance == null || attack == null || humanoid.m_currentAttack != attack)
        {
            return;
        }

        stance.Attack = attack;
        _current = stance;

        // An attack only the off-hand weapon strikes is that weapon's, for the swing's sound and stamina.
        if (stance.Hands == StanceHands.Left && stance.Source == humanoid.m_leftItem)
        {
            attack.m_weapon = stance.Source;
        }

        if (stance.Step < 0)
        {
            return;
        }

        attack.m_attackChainLevels = stance.ComboLength;
        attack.m_currentAttackCainLevel = stance.Step;
        _lastAttack = attack;
        _lastStep = stance.Step;
    }

    /// <summary>
    /// Before a hit of a stance attack: puts the striking hand's weapon in the attack. A hit with both hands strikes
    /// once with the off-hand weapon here, then with the main-hand weapon as the hit itself, each at half damage.
    /// Returns what to restore afterwards.
    /// </summary>
    public static HitState BeforeHit(Humanoid humanoid)
    {
        StanceAttack stance = InProgress(humanoid);
        if (stance == null)
        {
            return null;
        }

        Attack attack = humanoid.m_currentAttack;
        return Strike(humanoid, stance, stance.Hits++, attack.OnAttackTrigger);
    }

    /// <summary>
    /// The index of the next hit of the stance attack in progress, for <see cref="RepeatHit"/>; -1 when it isn't one.
    /// </summary>
    public static int NextHit(Humanoid humanoid)
    {
        StanceAttack stance = InProgress(humanoid);
        return stance == null ? -1 : stance.Hits;
    }

    /// <summary>
    /// Runs <paramref name="hit"/> again with the weapons of the stance attack's hit number <paramref name="index"/>
    /// (twice, with each weapon at half damage, for a hit with both hands), without counting it as a new hit. Outside a
    /// stance attack, or with dual wielding off, it runs once with the attack's own weapon.
    /// </summary>
    public static void RepeatHit(Humanoid humanoid, int index, System.Action hit)
    {
        StanceAttack stance = index < 0 || !SafePatcher.IsOn(OffHand.Feature) ? null : InProgress(humanoid);
        if (stance == null)
        {
            hit();
            return;
        }

        HitState state = Strike(humanoid, stance, index, hit);
        try
        {
            hit();
        }
        finally
        {
            state.Restore();
        }
    }

    private static StanceAttack InProgress(Humanoid humanoid)
    {
        StanceAttack stance = _current;
        Attack attack = humanoid.m_currentAttack;
        return stance == null || attack == null || stance.Attack != attack || !CombatConfig.DualWield.Value ? null : stance;
    }

    /// <summary>
    /// Puts the weapon of hit number <paramref name="hit"/> in the attack. A hit with both hands halves the attack,
    /// strikes with the off-hand weapon through <paramref name="offHandHit"/>, then leaves the main-hand weapon in.
    /// </summary>
    private static HitState Strike(Humanoid humanoid, StanceAttack stance, int hit, System.Action offHandHit)
    {
        Attack attack = humanoid.m_currentAttack;
        ItemDrop.ItemData right = MainHand(humanoid, stance.Stance) ?? humanoid.m_rightItem;
        ItemDrop.ItemData left = OffHand.IsEligible(humanoid.m_leftItem) ? humanoid.m_leftItem : right;
        HitState state = new(attack, stance.Source);
        switch (stance.Hands)
        {
            case StanceHands.Left:
                state.Strike(left);
                break;
            case StanceHands.RightThenLeft:
                state.Strike(hit == 0 ? right : left);
                break;
            case StanceHands.LeftThenRight:
                state.Strike(hit == 0 ? left : right);
                break;
            case StanceHands.Both:
                attack.m_damageMultiplier *= 0.5f;
                attack.m_staggerMultiplier *= 0.5f;
                attack.m_forceMultiplier *= 0.5f;
                state.Strike(left);
                offHandHit();
                state.Strike(right);
                break;
            default:
                state.Strike(right);
                break;
        }

        return state;
    }

    public static void AfterHit(HitState state)
    {
        state?.Restore();
    }

    /// <summary>
    /// Which hands swing the next hit of the stance attack in progress: false for both when it isn't one.
    /// </summary>
    public static void NextHitHands(Humanoid humanoid, out bool left, out bool right)
    {
        left = false;
        right = false;
        StanceAttack stance = _current;
        if (stance == null || stance.Attack == null || stance.Attack != humanoid.m_currentAttack || !CombatConfig.DualWield.Value)
        {
            return;
        }

        int hit = stance.Hits;
        switch (stance.Hands)
        {
            case StanceHands.Left:
                left = true;
                break;
            case StanceHands.Both:
                left = true;
                right = true;
                break;
            case StanceHands.RightThenLeft:
                left = hit > 0;
                right = hit == 0;
                break;
            case StanceHands.LeftThenRight:
                left = hit == 0;
                right = hit > 0;
                break;
            default:
                right = true;
                break;
        }
    }

    /// <summary>A stance attack: which step of which stance, the hands it hits with, and its hits so far.</summary>
    internal sealed class StanceAttack(DualStance stance, StanceStep step, int index, int combo, ItemDrop.ItemData source, string label)
    {
        public readonly DualStance Stance = stance;
        public readonly MovesetEntry Entry = step.Entry;
        public readonly StanceHands Hands = step.Hands;

        /// <summary>The combo step, from 0; -1 for the heavy and context attacks, which don't chain.</summary>
        public readonly int Step = index;
        public readonly int ComboLength = combo;

        /// <summary>
        /// The weapon whose primary attack the stance attack is built on, for its stamina and effects: the off-hand
        /// weapon when only it strikes or in an off-hand stance, else the main-hand weapon.
        /// </summary>
        public readonly ItemDrop.ItemData Source = source;

        public Attack Attack;
        public int Hits;

        public string Describe()
        {
            return $"{Stance} {label}: {Entry.Animation}" + (Entry.Mirror ? " (mirrored)" : "");
        }
    }

    /// <summary>
    /// The attack's weapon, multipliers and on-hit effects before a hit, put back after it. Some weapons' on-hit
    /// effects belong to their attack rather than the weapon (the Ashlands lightning weapons' chain lightning, the
    /// blood weapons' extra damage at low health, health and eitr gained on hit), and the attack is the main-hand
    /// weapon's, so a hit with the other hand takes them from that weapon's own attack.
    /// </summary>
    internal sealed class HitState(Attack attack, ItemDrop.ItemData source)
    {
        private readonly Attack _attack = attack;
        private readonly ItemDrop.ItemData _weapon = attack.m_weapon;

        /// <summary>The weapon whose attack this one was built on, so it already has that weapon's on-hit effects.</summary>
        private readonly ItemDrop.ItemData _source = source;
        private readonly float _damage = attack.m_damageMultiplier;
        private readonly float _stagger = attack.m_staggerMultiplier;
        private readonly float _force = attack.m_forceMultiplier;
        private readonly GameObject _spawnOnHit = attack.m_spawnOnHit;
        private readonly float _spawnOnHitChance = attack.m_spawnOnHitChance;
        private readonly float _damagePerMissingHealth = attack.m_damageMultiplierPerMissingHP;
        private readonly float _damageByHealthMissing = attack.m_damageMultiplierByTotalHealthMissing;
        private readonly float _healthReturn = attack.m_attackHealthReturnHit;
        private readonly float _eitrAdd = attack.m_attackEitrAdd;

        /// <summary>The next hit is with this weapon, and with its on-hit effects.</summary>
        public void Strike(ItemDrop.ItemData weapon)
        {
            _attack.m_weapon = weapon;
            Attack own = weapon == _source ? null : weapon?.m_shared.m_attack;
            if (own == null)
            {
                RestoreEffects();
                return;
            }

            _attack.m_spawnOnHit = own.m_spawnOnHit;
            _attack.m_spawnOnHitChance = own.m_spawnOnHitChance;
            _attack.m_damageMultiplierPerMissingHP = own.m_damageMultiplierPerMissingHP;
            _attack.m_damageMultiplierByTotalHealthMissing = own.m_damageMultiplierByTotalHealthMissing;
            _attack.m_attackHealthReturnHit = own.m_attackHealthReturnHit;
            _attack.m_attackEitrAdd = own.m_attackEitrAdd;
        }

        public void Restore()
        {
            _attack.m_weapon = _weapon;
            _attack.m_damageMultiplier = _damage;
            _attack.m_staggerMultiplier = _stagger;
            _attack.m_forceMultiplier = _force;
            RestoreEffects();
        }

        private void RestoreEffects()
        {
            _attack.m_spawnOnHit = _spawnOnHit;
            _attack.m_spawnOnHitChance = _spawnOnHitChance;
            _attack.m_damageMultiplierPerMissingHP = _damagePerMissingHealth;
            _attack.m_damageMultiplierByTotalHealthMissing = _damageByHealthMissing;
            _attack.m_attackHealthReturnHit = _healthReturn;
            _attack.m_attackEitrAdd = _eitrAdd;
        }
    }
}
