using System;
using System.Collections.Generic;

using ActiveCombat.Core;

using Unity.Collections;

using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Experimental.Animations;
using UnityEngine.Playables;

namespace ActiveCombat.DualWield;

/// <summary>
/// <para>
/// Stance attacks set to Mirror play their animation mirrored, left to right, so a right-hand swing comes from the
/// left hand. The game has almost no left-handed attacks of its own: even its dual-weapon animations swing both arms,
/// and nothing pokes with the left hand. The off-hand stances play the off-hand weapon's own combo this way, and a
/// spear in the left hand pokes mirrored.
/// </para>
/// <para>
/// The attacking player tells everyone, the local client included, whether the attack they just started is mirrored
/// and which hands' weapons swing in it (<see cref="AfterStartAttack"/>). Only an attack that starts counts: the game tries to start one every frame while
/// an attack is queued, and the tries that fail mid-swing would otherwise set the flag for the next combo step too
/// early. Each client mirrors that attack's animation state with <see cref="StanceMirrorJob"/>, blended in and out
/// with the animator's own transitions, so two pokes in a row, one mirrored and one not, each keep their own. The
/// RPC follows the game's animation trigger, so a flag arriving just after its attack began still applies to it.
/// The game's foot placement is off while mirrored (it fights the mirrored legs). The weapon stays in the game's
/// left-hand grip, which holds it the right way round in a mirrored swing.
/// </para>
/// <para>
/// The game shows only the main-hand weapon's trail, so a stance attack's trail shows on the weapons that swing in it
/// instead (<see cref="AfterSetWeaponTrails"/>).
/// </para>
/// </summary>
internal sealed class StanceMirror : MonoBehaviour
{
    private const string Rpc = "ActiveCombat_StanceAttack";

    /// <summary>What the RPC tells about an attack: mirrored, and the hands that swing (neither: not a stance attack).</summary>
    private const int Mirrored = 1;
    private const int RightHand = 2;
    private const int LeftHand = 4;

    /// <summary>How long after an attack state begins a late flag still applies to it, in seconds.</summary>
    private const float LateFlagWindow = 0.3f;

    private Animator _animator;
    private CharacterAnimEvent _animEvent;
    private PlayableGraph _graph;
    private AnimationScriptPlayable _playable;
    private StanceMirrorJob _job;
    private float _weight;
    private bool _footIkOff;
    private bool _footIkBefore;

    /// <summary>Whether the player's latest attack is mirrored, and the hands that swing in it, as last told.</summary>
    private bool _flag;
    private int _hands;

    /// <summary>Whether the attack state now playing, and the one being blended into, are mirrored.</summary>
    private bool _currentFlag;
    private bool _nextFlag;
    private bool _inTransition;
    private int _currentHash;
    private float _currentTime;
    private int _nextHash;
    private float _nextTime;
    private float _stateSince = float.NegativeInfinity;

    /// <summary>What the local player last told everyone, so the RPC only goes out when it changes.</summary>
    private static int _sent;

    /// <summary>When a player spawns, on every client: listens for whether their attacks are mirrored.</summary>
    public static void Register(Player player)
    {
        ZNetView view = player.m_nview;
        if (view == null || !view.IsValid())
        {
            return;
        }

        view.Register<int>(Rpc, (_, attack) => SetAttack(player, attack));
        if (player == Player.m_localPlayer || view.IsOwner())
        {
            _sent = 0;
        }

        // The mirror joins the animator now, while the player spawns: joining or leaving a playing animator shows
        // its default pose (arms out, hips at the feet) for a frame, which mid-combo looked like sinking into the
        // ground. It stays for the player's life, doing nothing between mirrored attacks.
        _ = Attach(player);
    }

    private static StanceMirror Attach(Player player)
    {
        StanceMirror mirror = player.gameObject.AddComponent<StanceMirror>();
        if (!mirror.Init(player))
        {
            Destroy(mirror);
            return null;
        }

        return mirror;
    }

    /// <summary>After the local player's attack starts: tells everyone whether it plays mirrored and which hands swing.</summary>
    public static void AfterStartAttack(Humanoid humanoid, bool started)
    {
        if (!started || humanoid is not Player player || player != Player.m_localPlayer)
        {
            return;
        }

        int attack = 0;
        if (Stances.StartingAttack(out bool mirrored, out bool left, out bool right))
        {
            attack = (mirrored ? Mirrored : 0) | (right ? RightHand : 0) | (left ? LeftHand : 0);
        }

        SetAttack(player, attack);
        if (attack != _sent && player.m_nview != null && player.m_nview.IsValid())
        {
            player.m_nview.InvokeRPC(ZNetView.Everybody, Rpc, attack);
            _sent = attack;
        }
    }

    /// <summary>
    /// After the game turns a player's weapon trail on or off, on every client: in a stance attack, the trail shows on
    /// the weapons that swing in it. Off turns off both hands' trails.
    /// </summary>
    public static void AfterSetWeaponTrails(VisEquipment vis, bool enabled)
    {
        if (vis == null || vis.m_useAllTrails)
        {
            return;
        }

        StanceMirror mirror = vis.GetComponent<StanceMirror>();
        if (mirror == null)
        {
            return;
        }

        if (!enabled)
        {
            SetTrails(vis.m_leftItemInstance, false);
            return;
        }

        int hands = mirror._hands;
        if ((hands & (RightHand | LeftHand)) == 0)
        {
            return;
        }

        SetTrails(vis.m_rightItemInstance, (hands & RightHand) != 0);
        SetTrails(vis.m_leftItemInstance, (hands & LeftHand) != 0);
    }

    private static void SetTrails(GameObject instance, bool emit)
    {
        if (instance == null)
        {
            return;
        }

        foreach (MeleeWeaponTrail trail in instance.GetComponentsInChildren<MeleeWeaponTrail>())
        {
            trail.Emit = emit;
        }
    }

    private static void SetAttack(Player player, int attack)
    {
        bool mirrored = (attack & Mirrored) != 0;
        if (player == null)
        {
            return;
        }

        StanceMirror mirror = player.GetComponent<StanceMirror>();
        if (mirror == null)
        {
            if (attack == 0)
            {
                return;
            }

            mirror = Attach(player);
            if (mirror == null)
            {
                return;
            }
        }

        mirror._flag = mirrored;
        mirror._hands = attack;
        mirror.ApplyToStartedAttack(mirrored);
    }

    /// <summary>
    /// A flag that comes just after its attack began (a remote player's RPC follows the animation trigger) applies to
    /// that attack: the blend into it, or the attack state itself when it began without one.
    /// </summary>
    private void ApplyToStartedAttack(bool mirrored)
    {
        if (_animator == null || Time.time - _stateSince > LateFlagWindow)
        {
            return;
        }

        if (_inTransition)
        {
            _nextFlag = mirrored;
        }
        else
        {
            _currentFlag = mirrored;
        }
    }

    private bool Init(Player player)
    {
        _animator = player.m_animator;
        if (_animator == null)
        {
            return false;
        }

        _animEvent = _animator.GetComponent<CharacterAnimEvent>();
        return true;
    }

    private void Update()
    {
        if (!_graph.IsValid() && _animator != null && _animator.isActiveAndEnabled && _animator.avatar != null)
        {
            BuildGraph();
        }

        float weight = MirrorWeight();

        if (_graph.IsValid() && weight != _weight)
        {
            _job.Weight = weight;
            _playable.SetJobData(_job);
        }

        _weight = weight;
        SetFootIkOff(weight > 0f);
    }

    /// <summary>
    /// How far mirrored the pose is: fully in a mirrored attack, none outside one, and in between as the animator
    /// blends into or out of one. Each attack state takes the flag as it was when the state began, a blend into it or
    /// a jump straight to it, so an attack chained into the same animation gets its own.
    /// </summary>
    private float MirrorWeight()
    {
        if (_animator == null || !_animator.isActiveAndEnabled)
        {
            return 0f;
        }

        AnimatorStateInfo current = _animator.GetCurrentAnimatorStateInfo(0);
        bool inTransition = _animator.IsInTransition(0);
        if (inTransition)
        {
            AnimatorStateInfo next = _animator.GetNextAnimatorStateInfo(0);
            if (!_inTransition || next.fullPathHash != _nextHash || next.normalizedTime < _nextTime - 0.01f)
            {
                _nextFlag = _flag;
                _stateSince = Time.time;
                Trace(next, "blending into", _nextFlag);
            }

            _nextHash = next.fullPathHash;
            _nextTime = next.normalizedTime;
        }
        else if (_inTransition)
        {
            _currentFlag = _nextFlag;
        }
        else if (current.fullPathHash != _currentHash || current.normalizedTime < _currentTime - 0.01f)
        {
            _currentFlag = _flag;
            _stateSince = Time.time;
            Trace(current, "entered", _currentFlag);
        }

        _inTransition = inTransition;
        _currentHash = current.fullPathHash;
        _currentTime = current.normalizedTime;
        if (!inTransition)
        {
            _nextHash = 0;
            return IsMirrored(current, _currentFlag) ? 1f : 0f;
        }

        float blend = Mathf.Clamp01(_animator.GetAnimatorTransitionInfo(0).normalizedTime);
        AnimatorStateInfo into = _animator.GetNextAnimatorStateInfo(0);
        return (IsMirrored(current, _currentFlag) ? 1f - blend : 0f) + (IsMirrored(into, _nextFlag) ? blend : 0f);
    }

    /// <summary>With [Movesets] ShowMessages on, logs each attack state the local player's mirror sees begin.</summary>
    private void Trace(AnimatorStateInfo state, string how, bool flag)
    {
        if (CombatConfig.ShowMovesetMessages.Value && state.tagHash == Humanoid.s_animatorTagAttack
            && GetComponent<Player>() == Player.m_localPlayer)
        {
            ActiveCombatPlugin.Log.LogInfo($"Mirror: {how} attack state {state.shortNameHash}, mirrored {flag}, graph {_graph.IsValid()}");
        }
    }

    private static bool IsMirrored(AnimatorStateInfo state, bool flag)
    {
        return flag && state.tagHash == Humanoid.s_animatorTagAttack;
    }

    private void SetFootIkOff(bool off)
    {
        if (off == _footIkOff || _animEvent == null)
        {
            return;
        }

        if (off)
        {
            _footIkBefore = _animEvent.m_footIK;
            _animEvent.m_footIK = false;
        }
        else
        {
            _animEvent.m_footIK = _footIkBefore;
        }

        _footIkOff = off;
    }

    private void OnDestroy()
    {
        SetFootIkOff(false);
        DestroyGraph();
    }

    private void BuildGraph()
    {
        _job = CreateJob();
        _graph = PlayableGraph.Create("ActiveCombat.StanceMirror");
        _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        _playable = AnimationScriptPlayable.Create(_graph, _job);
        AnimationPlayableOutput output = AnimationPlayableOutput.Create(_graph, "StanceMirror", _animator);
        output.SetAnimationStreamSource(AnimationStreamSource.PreviousInputs);
        output.SetSortingOrder(1000);
        output.SetSourcePlayable(_playable);
        _graph.Play();
    }

    private void DestroyGraph()
    {
        if (_graph.IsValid())
        {
            _graph.Destroy();
        }

        if (_job.Left.IsCreated)
        {
            _job.Left.Dispose();
            _job.Right.Dispose();
            _job.Negate.Dispose();
        }

        _job = default;
        _weight = 0f;
    }

    /// <summary>
    /// Pairs each left muscle with its right one and picks the centre-line muscles that lean or turn sideways, by the
    /// muscles' names, e.g. "Left Arm Down-Up" with "Right Arm Down-Up", and "Spine Twist Left-Right" negated.
    /// </summary>
    private static StanceMirrorJob CreateJob()
    {
        MuscleHandle[] all = new MuscleHandle[MuscleHandle.muscleHandleCount];
        MuscleHandle.GetMuscleHandles(all);
        Dictionary<string, MuscleHandle> byName = [];
        foreach (MuscleHandle muscle in all)
        {
            byName[muscle.name] = muscle;
        }

        List<MuscleHandle> left = [];
        List<MuscleHandle> right = [];
        List<MuscleHandle> negate = [];
        foreach (MuscleHandle muscle in all)
        {
            string name = muscle.name;
            if (name.StartsWith("Left", StringComparison.Ordinal))
            {
                if (byName.TryGetValue("Right" + name.Substring(4), out MuscleHandle other))
                {
                    left.Add(muscle);
                    right.Add(other);
                }
            }
            else if (!name.StartsWith("Right", StringComparison.Ordinal) && name.IndexOf("Left-Right", StringComparison.Ordinal) >= 0)
            {
                negate.Add(muscle);
            }
        }

        return new StanceMirrorJob
        {
            Left = new NativeArray<MuscleHandle>(left.ToArray(), Allocator.Persistent),
            Right = new NativeArray<MuscleHandle>(right.ToArray(), Allocator.Persistent),
            Negate = new NativeArray<MuscleHandle>(negate.ToArray(), Allocator.Persistent),
        };
    }

    /// <summary>A rotation reflected across its frame's YZ plane (left becomes right).</summary>
    public static Quaternion Reflect(Quaternion rotation)
    {
        return new Quaternion(rotation.x, -rotation.y, -rotation.z, rotation.w);
    }
}
