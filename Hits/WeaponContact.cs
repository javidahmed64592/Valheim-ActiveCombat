using System.Collections.Generic;

using ActiveCombat.Core;
using ActiveCombat.DualWield;

using UnityEngine;

namespace ActiveCombat.Hits;

/// <summary>
/// <para>
/// A melee swing hits when the weapon reaches something. The game hits at a fixed moment of each animation, the same
/// for every target, and often before the weapon gets there (Skoll and Hati's slashes hit a third of the way into the
/// swing). Every attack animation shows its swing with the weapon trail, so from the trail starting, each frame traces
/// the striking weapon's blade, grip to tip, from where it was to where it is. When the game's hit moment comes, it
/// waits until the blade touches a creature or surface, then hits as the game would, with the game's own targets and
/// reach. A blade that already touched something hits straight away; one that touches nothing hits as the trail ends,
/// so a miss in the air keeps the game's reach and timing.
/// </para>
/// <para>
/// The blade keeps hitting for the whole swing (see <see cref="SwingTargets"/>): creatures it touched before the hit
/// are hit with it, and creatures it touches afterwards, until the trail ends, are hit as it reaches them, each once.
/// </para>
/// <para>
/// Only the local player's melee swings (Horizontal and Vertical attacks), only while the trail is on, and only with a
/// weapon held in the striking hand: fists, kicks, area attacks and projectiles keep the game's timing. In a stance,
/// the hand that strikes each hit is traced. Overhead swings meet the ground too; side swings pass over it, as the
/// game's own hit check does. An attack chained before its hit came lands the hit first.
/// </para>
/// </summary>
internal static class WeaponContact
{
    public const string Feature = "Weapon contact";

    /// <summary>The longest a hit waits past the game's moment, for animations whose trail never ends.</summary>
    private const float MaxWait = 0.4f;

    /// <summary>The blade's thickness, as a radius in metres.</summary>
    private const float BladeRadius = 0.06f;

    /// <summary>Points along the blade, from a quarter of the way out to the tip.</summary>
    private const int Samples = 4;

    private static readonly RaycastHit[] CastHits = new RaycastHit[16];
    private static readonly List<Touch> Touches = [];
    private static readonly Hand Left = new(true);
    private static readonly Hand Right = new(false);

    private static Attack _attack;
    private static bool _tracking;
    private static bool _contact;
    private static bool _pending;
    private static bool _releasing;
    private static float _waited;

    /// <summary>A hit of this swing has landed, and the hands it struck with: their blade's touches are follow-ups.</summary>
    private static bool _struck;
    private static bool _struckLeft;
    private static bool _struckRight;

    private static bool Enabled => CombatConfig.WeaponContact.Value;

    /// <summary>The weapon trail started: the swing begins, so start tracing the blade.</summary>
    public static void OnTrailOn(Character character)
    {
        if (!Enabled || character == null || character != Player.m_localPlayer)
        {
            return;
        }

        Attack attack = ((Humanoid)character).m_currentAttack;
        if (attack == null || !IsMelee(attack))
        {
            return;
        }

        if (attack != _attack)
        {
            Reset();
            _attack = attack;
        }

        _tracking = true;
        _contact = false;
        _struck = false;
        SwingTargets.ClearTouches();
        Left.HasPrevious = false;
        Right.HasPrevious = false;
    }

    /// <summary>The weapon trail ended: the swing is over, so a hit still waiting lands now, and nothing more is hit.</summary>
    public static void OnTrailOff(Character character)
    {
        if (character == null || character != Player.m_localPlayer)
        {
            return;
        }

        if (_pending)
        {
            Release((Player)character);
        }

        _tracking = false;
        _struck = false;
        SwingTargets.ClearTouches();
    }

    /// <summary>
    /// When the game would hit: false to wait for the blade to reach something. A hit already waiting lands first, for
    /// animations that hit twice.
    /// </summary>
    public static bool AllowHit(Humanoid humanoid)
    {
        if (_releasing || !Enabled || humanoid != Player.m_localPlayer || !_tracking || humanoid.m_currentAttack != _attack)
        {
            return true;
        }

        Player player = (Player)humanoid;
        if (_pending)
        {
            Release(player);
        }

        // The last hit's follow-ups end here: this is a new hit, with targets of its own.
        _struck = false;
        if (_contact || !Traceable(player))
        {
            _contact = false;
            BeginStrike(player);
            return true;
        }

        _pending = true;
        _waited = 0f;
        return false;
    }

    /// <summary>Before a new attack starts, e.g. chained in before this one's hit came: that hit lands first.</summary>
    public static void BeforeStartAttack(Humanoid humanoid)
    {
        if (humanoid != Player.m_localPlayer)
        {
            return;
        }

        if (_pending && humanoid.m_currentAttack == _attack)
        {
            Release((Player)humanoid);
        }

        _tracking = false;
        _struck = false;
        SwingTargets.ClearTouches();
    }

    /// <summary>
    /// Each frame, after the animation: traces the blade, lands a waiting hit on contact, and hits creatures the blade
    /// reaches after the hit.
    /// </summary>
    public static void AfterLateUpdate(Player player)
    {
        if (player != Player.m_localPlayer || (!_tracking && !_pending))
        {
            return;
        }

        if (player.m_currentAttack != _attack)
        {
            // The attack ended or was cut short (a stagger) before its hit landed.
            Reset();
            return;
        }

        if (_tracking)
        {
            Trace(player);
        }

        if (!_pending)
        {
            return;
        }

        _waited += Time.deltaTime;
        if (_contact || _waited >= MaxWait)
        {
            Release(player);
        }
    }

    private static bool IsMelee(Attack attack)
    {
        return attack.m_attackType is Attack.AttackType.Horizontal or Attack.AttackType.Vertical;
    }

    private static void Release(Player player)
    {
        _pending = false;
        _contact = false;
        BeginStrike(player);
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

    /// <summary>A hit is about to land: note its hands, for the follow-ups after it.</summary>
    private static void BeginStrike(Player player)
    {
        StrikingHands(player, out _struckLeft, out _struckRight);
        _struck = true;
        SwingTargets.BeginHit(_attack, Stances.NextHit(player));
    }

    private static void Reset()
    {
        _attack = null;
        _tracking = false;
        _contact = false;
        _pending = false;
        _struck = false;
        SwingTargets.Clear();
        Left.HasPrevious = false;
        Right.HasPrevious = false;
    }

    /// <summary>The hands whose weapon strikes the next hit: the stance's, else the main hand's (the off-hand's alone).</summary>
    private static void StrikingHands(Player player, out bool left, out bool right)
    {
        Stances.NextHitHands(player, out left, out right);
        if (!left && !right)
        {
            left = OffHand.IsOffHandOnly(player);
            right = !left;
        }
    }

    private static bool Traceable(Player player)
    {
        StrikingHands(player, out bool left, out bool right);
        VisEquipment vis = player.m_visEquipment;
        return vis != null && ((left && Left.HasBlade(vis.m_leftItemInstance)) || (right && Right.HasBlade(vis.m_rightItemInstance)));
    }

    /// <summary>
    /// Traces the blades of the next hit's hands, and after a hit, of the hands that struck it. A touch by the next
    /// hit's blade is contact for that hit; a creature touched by a blade that already struck is a follow-up, else it
    /// waits for the next hit.
    /// </summary>
    private static void Trace(Player player)
    {
        VisEquipment vis = player.m_visEquipment;
        if (vis == null)
        {
            return;
        }

        StrikingHands(player, out bool nextLeft, out bool nextRight);
        bool followUps = _struck && SwingTargets.FollowUpsAllowed(_attack);
        bool left = nextLeft || (followUps && _struckLeft);
        bool right = nextRight || (followUps && _struckRight);
        int mask = _attack.m_attackType == Attack.AttackType.Vertical ? Attack.m_attackMaskTerrain : Attack.m_attackMask;

        Touches.Clear();
        Left.Sweep(left ? vis.m_leftItemInstance : null, mask, player.transform, Touches);
        Right.Sweep(right ? vis.m_rightItemInstance : null, mask, player.transform, Touches);

        foreach (Touch touch in Touches)
        {
            bool next = touch.Left ? nextLeft : nextRight;
            bool struck = followUps && (touch.Left ? _struckLeft : _struckRight);
            if (next)
            {
                _contact = true;
            }

            SwingTargets.Touched(touch.Collider, touch.Point, player, struck, next);
        }

        if (followUps)
        {
            SwingTargets.HitFollowUps(player);
        }
    }

    /// <summary>Something a blade met this frame, and where.</summary>
    private struct Touch
    {
        public Collider Collider;
        public Vector3 Point;
        public bool Left;
    }

    /// <summary>One hand's weapon: its blade's tip, found once per weapon, and where the blade was last frame.</summary>
    private sealed class Hand(bool left)
    {
        private readonly bool _left = left;
        private readonly Vector3[] _previous = new Vector3[Samples];
        private GameObject _instance;
        private bool _hasTip;
        private Vector3 _tip;

        public bool HasPrevious;

        public bool HasBlade(GameObject instance)
        {
            Use(instance);
            return _instance != null && _hasTip;
        }

        /// <summary>Casts each point along the blade from last frame's place to this frame's, adding what they meet.</summary>
        public void Sweep(GameObject instance, int mask, Transform self, List<Touch> touches)
        {
            if (instance == null || !HasBlade(instance))
            {
                HasPrevious = false;
                return;
            }

            Transform root = instance.transform;
            Vector3 grip = root.position;
            Vector3 tip = root.TransformPoint(_tip);
            for (int i = 0; i < Samples; i++)
            {
                Vector3 point = Vector3.Lerp(grip, tip, (i + 1f) / Samples);
                if (HasPrevious)
                {
                    Cast(_previous[i], point, mask, self, touches);
                }

                _previous[i] = point;
            }

            HasPrevious = true;
        }

        private void Use(GameObject instance)
        {
            if (instance == _instance)
            {
                return;
            }

            _instance = instance;
            HasPrevious = false;
            _hasTip = instance != null && FindTip(instance.transform, out _tip);
        }

        /// <summary>
        /// The blade's tip in the weapon's own space: the corner of its meshes' bounds farthest from the grip (the
        /// weapon's attach point). None for a weapon with no meshes, or one that hardly reaches past the hand.
        /// </summary>
        private static bool FindTip(Transform root, out Vector3 tip)
        {
            tip = Vector3.zero;
            float best = 0f;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh != null)
                {
                    Farthest(filter.sharedMesh.bounds, filter.transform, root, ref best, ref tip);
                }
            }

            foreach (SkinnedMeshRenderer skinned in root.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                Farthest(skinned.localBounds, skinned.transform, root, ref best, ref tip);
            }

            return best > 0f && root.TransformVector(tip).magnitude > 0.15f;
        }

        private static void Farthest(Bounds bounds, Transform mesh, Transform root, ref float best, ref Vector3 tip)
        {
            Vector3 min = bounds.min;
            Vector3 max = bounds.max;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 local = new((corner & 1) == 0 ? min.x : max.x, (corner & 2) == 0 ? min.y : max.y, (corner & 4) == 0 ? min.z : max.z);
                Vector3 point = root.InverseTransformPoint(mesh.TransformPoint(local));
                float distance = point.sqrMagnitude;
                if (distance > best)
                {
                    best = distance;
                    tip = point;
                }
            }
        }

        private void Cast(Vector3 from, Vector3 to, int mask, Transform self, List<Touch> touches)
        {
            Vector3 move = to - from;
            float distance = move.magnitude;
            if (distance < 0.001f)
            {
                return;
            }

            int count = Physics.SphereCastNonAlloc(from, BladeRadius, move / distance, CastHits, distance, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = CastHits[i];
                Collider collider = hit.collider;
                if (collider == null || collider.transform.IsChildOf(self))
                {
                    continue;
                }

                // A cast that starts inside a collider reports no point.
                Vector3 point = hit.distance <= 0f && hit.point == Vector3.zero ? collider.bounds.ClosestPoint(from) : hit.point;
                touches.Add(new Touch { Collider = collider, Point = point, Left = _left });
            }
        }
    }
}
