using System.Collections.Generic;

using ActiveCombat.Core;
using ActiveCombat.Movesets;

using BepInEx.Configuration;

namespace ActiveCombat.DualWield;

/// <summary>
/// <para>
/// Power stances: with a weapon in each hand, the primary attack becomes the stance's combo and the secondary attack
/// its heavy, both made from the game's own dual-weapon animations. Each hit uses the weapon in the hand that strikes,
/// for its damage, skill experience, durability and effects; a hit with both hands strikes once with each weapon at
/// half the damage. The combo's last step gets the weapon's finisher bonus, as a vanilla combo does.
/// </para>
/// <para>
/// The steps chain like a vanilla combo: the next attack can cut in at the animation's chain point, and the combo
/// starts again if you wait. Context attacks (sprinting, rolling, jumping and so on) still use the main-hand weapon's
/// moveset.
/// </para>
/// </summary>
internal static class Stances
{
    private const int MaxSteps = 4;

    /// <summary>One stance's starting combo and heavy: animation, hands, damage and stamina per step.</summary>
    private sealed class Defaults((string Animation, StanceHands Hands, float Damage, float Stamina)[] steps,
        (string Animation, StanceHands Hands, float Damage, float Stamina) heavy)
    {
        public readonly (string Animation, StanceHands Hands, float Damage, float Stamina)[] Steps = steps;
        public readonly (string Animation, StanceHands Hands, float Damage, float Stamina) Heavy = heavy;
    }

    /// <summary>
    /// The starting stances. Which hand each animation strikes with was read from the animations' arm motion; the
    /// knife stab in Main-gauche is the unarmed left jab. A heavy strikes with both weapons at full damage each.
    /// </summary>
    private static readonly Dictionary<DualStance, Defaults> Starting = new()
    {
        [DualStance.TwinBlades] = new(
        [
            ("dual_knives0", StanceHands.Right, 1f, 1f),
            ("dual_knives1", StanceHands.Left, 1f, 1f),
            ("dual_knives2", StanceHands.Both, 1f, 1.2f),
        ], ("dual_knives_secondary", StanceHands.Both, 2f, 2f)),
        [DualStance.TwinChops] = new(
        [
            ("dualaxes0", StanceHands.Left, 1f, 1f),
            ("dualaxes1", StanceHands.Left, 1f, 1f),
            ("dualaxes2", StanceHands.LeftThenRight, 0.75f, 1.2f),
            ("dualaxes3", StanceHands.RightThenLeft, 0.6f, 1.4f),
        ], ("dualaxes_secondary", StanceHands.Both, 2f, 2f)),
        [DualStance.SwordPair] = new(
        [
            ("swing_longsword0", StanceHands.Right, 1f, 1f),
            ("dualaxes1", StanceHands.Left, 1f, 1f),
            ("swing_longsword2", StanceHands.Right, 1f, 1f),
            ("dualaxes2", StanceHands.LeftThenRight, 0.6f, 1.4f),
        ], ("dualaxes_secondary", StanceHands.Both, 2f, 2f)),
        [DualStance.MainGauche] = new(
        [
            ("WeaponStep1", StanceHands.Right, 1f, 1f),
            ("unarmed_attack1", StanceHands.Left, 1f, 0.8f),
            ("WeaponStep3", StanceHands.Right, 1f, 1f),
        ], ("dual_knives_secondary", StanceHands.Both, 2f, 2f)),
    };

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
                (string animation, StanceHands hands, float damage, float stamina) = i < stance.Value.Steps.Length
                    ? stance.Value.Steps[i]
                    : (StanceStepSettings.None, StanceHands.Right, 1f, 1f);
                steps[i] = new StanceStepSettings(config, $"Stance.{stance.Key}.Step{i + 1}",
                    $"{stance.Key} combo's step {i + 1}", animation, hands, damage, stamina);
            }

            Combos[stance.Key] = steps;
            (string heavy, StanceHands heavyHands, float heavyDamage, float heavyStamina) = stance.Value.Heavy;
            Heavies[stance.Key] = new StanceStepSettings(config, $"Stance.{stance.Key}.Heavy", $"{stance.Key} heavy attack",
                heavy, heavyHands, heavyDamage, heavyStamina);
        }
    }

    /// <summary>
    /// Before StartAttack: the stance attack the player is about to make, or null to leave it to movesets and the
    /// weapon. A heavy is built on the main-hand weapon's primary attack, not its secondary, so its damage is the
    /// step's own.
    /// </summary>
    public static StanceAttack Begin(Player player, bool secondary)
    {
        _starting = null;
        DualStance stance = DualStances.Of(player);
        if (stance == DualStance.None)
        {
            return null;
        }

        ItemDrop.ItemData mainHand = player.m_rightItem;
        if (secondary)
        {
            StanceStep heavy = Heavies[stance].Step(mainHand);
            _starting = heavy == null ? null : new StanceAttack(stance, heavy, -1, 0, mainHand);
            return _starting;
        }

        StanceStepSettings[] settings = Combos[stance];
        List<StanceStep> combo = [];
        foreach (StanceStepSettings step in settings)
        {
            StanceStep resolved = step.Step(mainHand);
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

        _starting = new StanceAttack(stance, combo[next], next, combo.Count, mainHand);
        return _starting;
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
        StanceAttack stance = _current;
        Attack attack = humanoid.m_currentAttack;
        if (stance == null || attack == null || stance.Attack != attack || !CombatConfig.DualWield.Value)
        {
            return null;
        }

        ItemDrop.ItemData right = humanoid.m_rightItem;
        ItemDrop.ItemData left = OffHand.IsEligible(humanoid.m_leftItem) ? humanoid.m_leftItem : right;
        int hit = stance.Hits++;
        HitState state = new(attack);
        switch (stance.Hands)
        {
            case StanceHands.Left:
                attack.m_weapon = left;
                break;
            case StanceHands.RightThenLeft:
                attack.m_weapon = hit == 0 ? right : left;
                break;
            case StanceHands.LeftThenRight:
                attack.m_weapon = hit == 0 ? left : right;
                break;
            case StanceHands.Both:
                attack.m_damageMultiplier *= 0.5f;
                attack.m_staggerMultiplier *= 0.5f;
                attack.m_forceMultiplier *= 0.5f;
                attack.m_weapon = left;
                attack.OnAttackTrigger();
                attack.m_weapon = right;
                break;
            default:
                attack.m_weapon = right;
                break;
        }

        return state;
    }

    public static void AfterHit(HitState state)
    {
        state?.Restore();
    }

    /// <summary>A stance attack: which step of which stance, the hands it hits with, and its hits so far.</summary>
    internal sealed class StanceAttack(DualStance stance, StanceStep step, int index, int combo, ItemDrop.ItemData mainHand)
    {
        public readonly DualStance Stance = stance;
        public readonly MovesetEntry Entry = step.Entry;
        public readonly StanceHands Hands = step.Hands;

        /// <summary>The combo step, from 0; -1 for the heavy.</summary>
        public readonly int Step = index;
        public readonly int ComboLength = combo;

        /// <summary>The weapon whose primary attack the stance attack is built on.</summary>
        public readonly ItemDrop.ItemData MainHand = mainHand;

        public Attack Attack;
        public int Hits;

        public string Describe()
        {
            return Step < 0 ? $"{Stance} heavy: {Entry.Animation}" : $"{Stance} step {Step + 1}: {Entry.Animation}";
        }
    }

    /// <summary>The attack's weapon and multipliers before a hit, put back after it.</summary>
    internal sealed class HitState(Attack attack)
    {
        private readonly Attack _attack = attack;
        private readonly ItemDrop.ItemData _weapon = attack.m_weapon;
        private readonly float _damage = attack.m_damageMultiplier;
        private readonly float _stagger = attack.m_staggerMultiplier;
        private readonly float _force = attack.m_forceMultiplier;

        public void Restore()
        {
            _attack.m_weapon = _weapon;
            _attack.m_damageMultiplier = _damage;
            _attack.m_staggerMultiplier = _stagger;
            _attack.m_forceMultiplier = _force;
        }
    }
}
