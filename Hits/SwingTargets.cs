using System.Collections.Generic;

using ActiveCombat.Core;
using ActiveCombat.DualWield;
using ActiveCombat.Progression;

using UnityEngine;

namespace ActiveCombat.Hits;

/// <summary>
/// <para>
/// Whole-swing hits: every creature the blade touches during the swing is hit, once per hit of the attack. The game's
/// hit checks a cone in front of you at one moment, so a sweep missed creatures its blade passed before or after that
/// moment, such as those at the ends of the arc. <see cref="WeaponContact"/> traces the blade; here, creatures it
/// touched before the hit are added to the hit's targets, and creatures it reaches after the hit, until the trail ends,
/// are hit as it gets there: a follow-up.
/// </para>
/// <para>
/// A follow-up is the same hit again, aimed only at the new creatures: the same weapon and hand (both weapons at half
/// damage for a both-hands stance hit), damage, effects and adrenaline. What the game gives once per swing isn't given
/// again once the hit has landed on something: the swing's sound, durability, the hit pause, the weapon's spawn on hit,
/// and skill experience in full (each further creature earns the share for extra targets, as in one hit). The game
/// splits a swing's damage between the creatures it hits, so follow-ups count every creature the hit has struck.
/// </para>
/// <para>
/// Only creatures are added: surfaces, trees, rocks and buildings keep the game's own targets. Attacks that hit a
/// single target, and pickaxes, get no follow-ups.
/// </para>
/// </summary>
internal static class SwingTargets
{
    public const string Feature = "Whole-swing hits";

    /// <summary>The game's split of a swing's damage between its targets: each takes 1 / (count × this).</summary>
    private const float DamageSplit = 0.75f;

    private static readonly EffectList NoEffects = new();

    /// <summary>Everything the current hit has struck, and creatures that dodged it.</summary>
    private static readonly HashSet<GameObject> Struck = [];

    /// <summary>Creatures the blade touched before the next hit, added to its targets.</summary>
    private static readonly List<Target> Early = [];

    /// <summary>The early touches the current hit takes.</summary>
    private static readonly List<Target> HitEarly = [];

    /// <summary>Creatures the blade reached after the current hit, hit this frame.</summary>
    private static readonly List<Target> FollowUps = [];

    /// <summary>The early touches the game's own targets didn't include, for <see cref="Trace"/>.</summary>
    private static readonly List<Target> Added = [];

    private static readonly System.Action FollowUpHit = DoFollowUp;

    private static Attack _attack;
    private static int _stanceHit = -1;
    private static bool _landed;
    private static bool _hitCreature;

    /// <summary>A follow-up is running, and what it leaves out.</summary>
    private static bool _followingUp;
    private static bool _swingDone;
    private static bool _extraTargetXp;
    private static float _damageFactor = 1f;

    /// <summary>During a follow-up after the hit struck something: the hit pause isn't repeated.</summary>
    public static bool SkipFreezeFrame => _followingUp && _swingDone;

    /// <summary>During a follow-up after the hit struck a creature: its creatures earn the extra-target share of experience.</summary>
    public static bool ExtraTargetXp => _followingUp && _extraTargetXp;

    private static bool On => SafePatcher.IsOn(Feature);

    /// <summary>The blade's trail started or ended: touches from before don't count for later hits.</summary>
    public static void ClearTouches()
    {
        Early.Clear();
        HitEarly.Clear();
    }

    /// <summary>
    /// A hit of <paramref name="attack"/> is about to land: it takes the creatures touched so far, and starts its own
    /// set of targets. <paramref name="stanceHit"/> is its stance hit number, -1 outside a stance.
    /// </summary>
    public static void BeginHit(Attack attack, int stanceHit)
    {
        _attack = attack;
        _stanceHit = stanceHit;
        _landed = false;
        _hitCreature = false;
        Struck.Clear();
        FollowUps.Clear();
        HitEarly.Clear();
        HitEarly.AddRange(Early);
        Early.Clear();
    }

    public static void Clear()
    {
        _attack = null;
        Struck.Clear();
        Early.Clear();
        HitEarly.Clear();
        FollowUps.Clear();
    }

    /// <summary>Whether creatures reached after a hit of <paramref name="attack"/> are hit.</summary>
    public static bool FollowUpsAllowed(Attack attack)
    {
        return On && attack == _attack && attack.m_multiHit && !attack.m_pickaxeSpecial && !attack.IsDone();
    }

    /// <summary>
    /// A blade touched <paramref name="collider"/>. A creature is a follow-up when <paramref name="struck"/> (the blade
    /// already hit), else a target for the next hit when <paramref name="next"/> (the blade strikes it).
    /// </summary>
    public static void Touched(Collider collider, Vector3 point, Player player, bool struck, bool next)
    {
        if (!On || (!struck && !next))
        {
            return;
        }

        GameObject go = Projectile.FindHitObject(collider);
        if (go == null || go == player.gameObject || go.GetComponent<Character>() == null)
        {
            return;
        }

        Target target = new() { Go = go, Collider = collider, Point = point };
        if (struck)
        {
            if (!Struck.Contains(go))
            {
                Add(FollowUps, target);
            }
        }
        else
        {
            Add(Early, target);
        }
    }

    /// <summary>Hits this frame's follow-ups, if any are left that can be hit.</summary>
    public static void HitFollowUps(Player player)
    {
        if (FollowUps.Count == 0)
        {
            return;
        }

        Attack attack = _attack;
        if (attack == null || player.m_currentAttack != attack || player.IsStaggering())
        {
            FollowUps.Clear();
            return;
        }

        for (int i = FollowUps.Count - 1; i >= 0; i--)
        {
            if (!CanHit(attack, FollowUps[i].Go))
            {
                FollowUps.RemoveAt(i);
            }
        }

        if (FollowUps.Count == 0)
        {
            return;
        }

        int targets = Struck.Count + FollowUps.Count;
        _damageFactor = attack.m_lowerDamagePerHit && targets > 1 ? 1f / (targets * DamageSplit) : 1f;
        Trace("reached after the hit", FollowUps, _damageFactor);
        _swingDone = _landed;
        _extraTargetXp = _hitCreature;
        _followingUp = true;
        try
        {
            Stances.RepeatHit(player, _stanceHit, FollowUpHit);
        }
        finally
        {
            _followingUp = false;
            FollowUps.Clear();
        }
    }

    /// <summary>
    /// Called by the game's melee hit with its targets, before it hits them. A hit adds the creatures its blade touched
    /// first; a follow-up hits only the creatures reached since. Either way, the targets are noted as struck.
    /// </summary>
    public static void OnTargets(List<Attack.HitPoint> targets, Attack attack)
    {
        if (!On || attack == null || attack != _attack)
        {
            return;
        }

        if (_followingUp)
        {
            targets.Clear();
            foreach (Target target in FollowUps)
            {
                AddHitPoint(targets, attack, target);
            }
        }
        else
        {
            Added.Clear();
            foreach (Target target in HitEarly)
            {
                if (!Contains(targets, target.Go) && CanHit(attack, target.Go))
                {
                    AddHitPoint(targets, attack, target);
                    Added.Add(target);
                }
            }

            Trace("touched before the hit", Added, 1f);
        }

        foreach (Attack.HitPoint target in targets)
        {
            if (target.go == null)
            {
                continue;
            }

            _ = Struck.Add(target.go);
            _landed = true;
            _hitCreature |= target.go.GetComponent<Character>() != null;
        }
    }

    /// <summary>Before the game's melee hit: a follow-up leaves out what it gives once per swing. Null otherwise.</summary>
    public static FollowUpScope BeforeMeleeHit(Attack attack)
    {
        return _followingUp && attack == _attack ? new FollowUpScope(attack, _swingDone, _extraTargetXp, _damageFactor) : null;
    }

    /// <summary>With [Movesets] ShowMessages on, logs the creatures whole-swing hits add.</summary>
    private static void Trace(string when, List<Target> targets, float damageFactor)
    {
        if (targets.Count == 0 || !CombatConfig.ShowMovesetMessages.Value)
        {
            return;
        }

        string[] names = new string[targets.Count];
        for (int i = 0; i < targets.Count; i++)
        {
            names[i] = targets[i].Go.name;
        }

        ActiveCombatPlugin.Log.LogInfo($"Whole-swing hit: {string.Join(", ", names)} {when}, damage x{damageFactor:0.##}");
    }

    private static void DoFollowUp()
    {
        _attack?.DoMeleeAttack();
    }

    /// <summary>
    /// The game's own target rules for a creature in a player's swing: an enemy (or one that can be angered), or anyone
    /// with PvP on; tamed creatures only for weapons that hit only them; and not while dodging, which counts as a dodged
    /// hit for a player.
    /// </summary>
    private static bool CanHit(Attack attack, GameObject go)
    {
        if (go == null)
        {
            return false;
        }

        Humanoid attacker = attack.m_character;
        Character target = go.GetComponent<Character>();
        if (attacker == null || target == null || target == attacker || target.IsDead())
        {
            return false;
        }

        BaseAI ai = target.GetBaseAI();
        bool enemy = BaseAI.IsEnemy(attacker, target) || (ai != null && ai.IsAggravatable());
        ItemDrop.ItemData.SharedData weapon = attack.m_weapon.m_shared;
        if ((!weapon.m_tamedOnly && !attacker.IsPVPEnabled() && !enemy) || (weapon.m_tamedOnly && !target.IsTamed()))
        {
            return false;
        }

        if (weapon.m_dodgeable && target.IsDodgeInvincible())
        {
            if (target is Player player)
            {
                player.HitWhileDodging();
            }

            _ = Struck.Add(go);
            return false;
        }

        return true;
    }

    private static void AddHitPoint(List<Attack.HitPoint> targets, Attack attack, Target target)
    {
        if (target.Go == null || target.Collider == null)
        {
            return;
        }

        float distance = Vector3.Distance(attack.m_character.transform.position, target.Point);
        attack.AddHitPoint(targets, target.Go, target.Collider, target.Point, distance, false);
    }

    private static bool Contains(List<Attack.HitPoint> targets, GameObject go)
    {
        foreach (Attack.HitPoint target in targets)
        {
            if (target.go == go)
            {
                return true;
            }
        }

        return false;
    }

    private static void Add(List<Target> targets, Target target)
    {
        foreach (Target existing in targets)
        {
            if (existing.Go == target.Go)
            {
                return;
            }
        }

        targets.Add(target);
    }

    /// <summary>A creature the blade touched: the collider it met, and where.</summary>
    private struct Target
    {
        public GameObject Go;
        public Collider Collider;
        public Vector3 Point;
    }

    /// <summary>
    /// What a follow-up changes on the attack and its weapon for one melee hit, restored afterwards. The game's cone of
    /// rays is skipped (the follow-up's targets replace its own), the swing's sound and the things the game does once
    /// per swing are left out, and the damage is split with the hit's other targets.
    /// </summary>
    internal sealed class FollowUpScope
    {
        private readonly Attack _attack;
        private readonly ItemDrop.ItemData _weapon;
        private readonly float _angle;
        private readonly EffectList _trigger;
        private readonly EffectList _weaponTrigger;
        private readonly GameObject _spawnOnTrigger;
        private readonly bool _harvest;
        private readonly bool _snowShovel;
        private readonly bool _attach;
        private readonly bool _lowerDamagePerHit;
        private readonly float _damage;
        private readonly float _force;
        private readonly float _raiseSkill;
        private readonly bool _swingDone;
        private readonly GameObject _weaponSpawnOnHit;
        private readonly float _durability;

        public FollowUpScope(Attack attack, bool swingDone, bool extraTargetXp, float damageFactor)
        {
            _attack = attack;
            _weapon = attack.m_weapon;
            _angle = attack.m_attackAngle;
            _trigger = attack.m_triggerEffect;
            _weaponTrigger = _weapon.m_shared.m_triggerEffect;
            _spawnOnTrigger = attack.m_spawnOnTrigger;
            _harvest = attack.m_harvest;
            _snowShovel = attack.m_snowShovel;
            _attach = attack.m_attach;
            _lowerDamagePerHit = attack.m_lowerDamagePerHit;
            _damage = attack.m_damageMultiplier;
            _force = attack.m_forceMultiplier;
            _raiseSkill = attack.m_raiseSkillAmount;
            _swingDone = swingDone;
            _weaponSpawnOnHit = _weapon.m_shared.m_spawnOnHit;
            _durability = _weapon.m_durability;

            // No rays: a negative arc leaves the game's cone loop empty.
            attack.m_attackAngle = -1f;
            attack.m_triggerEffect = NoEffects;
            _weapon.m_shared.m_triggerEffect = NoEffects;
            attack.m_spawnOnTrigger = null;
            attack.m_harvest = false;
            attack.m_snowShovel = false;
            attack.m_lowerDamagePerHit = false;
            attack.m_damageMultiplier *= damageFactor;
            attack.m_forceMultiplier *= damageFactor;
            if (swingDone)
            {
                attack.m_attach = false;
                _weapon.m_shared.m_spawnOnHit = null;
            }

            // Damage-based experience gives extra targets their share; vanilla's flat raise comes once per swing.
            if (extraTargetXp && !SafePatcher.IsOn(SkillXp.Feature))
            {
                attack.m_raiseSkillAmount = 0f;
            }
        }

        public void Restore()
        {
            _attack.m_attackAngle = _angle;
            _attack.m_triggerEffect = _trigger;
            _weapon.m_shared.m_triggerEffect = _weaponTrigger;
            _attack.m_spawnOnTrigger = _spawnOnTrigger;
            _attack.m_harvest = _harvest;
            _attack.m_snowShovel = _snowShovel;
            _attack.m_attach = _attach;
            _attack.m_lowerDamagePerHit = _lowerDamagePerHit;
            _attack.m_damageMultiplier = _damage;
            _attack.m_forceMultiplier = _force;
            _attack.m_raiseSkillAmount = _raiseSkill;
            _weapon.m_shared.m_spawnOnHit = _weaponSpawnOnHit;
            if (_swingDone)
            {
                _weapon.m_durability = _durability;
            }
        }
    }
}
