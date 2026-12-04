using System;
using System.Collections.Generic;

using Unity.Collections;

using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Experimental.Animations;
using UnityEngine.Playables;

namespace ActiveCombat.DualWield;

/// <summary>
/// <para>
/// An off-hand weapon with an empty main hand attacks with the weapon's own one-handed animations, mirrored, so the
/// left arm swings and the right one stays still. The game has no left-handed attacks of its own: even its dual-weapon
/// animations swing both arms.
/// </para>
/// <para>
/// While the left hand holds a one-handed weapon and the right hand nothing, <see cref="OffHandMirrorJob"/> mirrors the
/// character's pose during attacks, blended in and out with the animator's own transitions. The weapon stays in the
/// game's left-hand grip, which holds it the right way round in the mirrored swing (a mirror image of the right-hand
/// grip held it backwards, tried 2026-12-04). The game's foot placement is off while mirrored (it fights the
/// mirrored legs). The fists' punches and kick aren't mirrored. It reads only what every client sees (the items shown
/// and the animator's state), so other players see it too.
/// </para>
/// </summary>
internal sealed class OffHandMirror : MonoBehaviour
{
    /// <summary>The fists' own attacks, which play as they are.</summary>
    private static readonly int[] Unmirrored =
        [Animator.StringToHash("Unarmed kick"), Animator.StringToHash("Unarmed punch 1"), Animator.StringToHash("Unarmed punch 2")];

    private static readonly Dictionary<int, bool> EligibleByHash = [];

    private Animator _animator;
    private CharacterAnimEvent _animEvent;
    private bool _lone;
    private PlayableGraph _graph;
    private AnimationScriptPlayable _playable;
    private OffHandMirrorJob _job;
    private float _weight;
    private bool _footIkOff;
    private bool _footIkBefore;

    /// <summary>
    /// Before the game draws a player's equipment: with a one-handed weapon in the left hand and nothing in the right,
    /// its attacks mirror.
    /// </summary>
    public static void BeforeEquipmentVisuals(VisEquipment vis)
    {
        if (!vis.m_isPlayer || vis.m_isArmorStand)
        {
            return;
        }

        ZDO zdo = vis.m_nview != null ? vis.m_nview.GetZDO() : null;
        int left = zdo != null ? zdo.GetInt(ZDOVars.s_leftItem) : vis.m_leftItem;
        int right = zdo != null ? zdo.GetInt(ZDOVars.s_rightItem) : vis.m_rightItem;
        bool lone = right == 0 && IsEligible(left);
        OffHandMirror mirror = vis.GetComponent<OffHandMirror>();
        if (mirror == null)
        {
            if (!lone)
            {
                return;
            }

            mirror = vis.gameObject.AddComponent<OffHandMirror>();
            if (!mirror.Init(vis))
            {
                Destroy(mirror);
                return;
            }
        }

        mirror.SetLone(lone);
    }

    private static bool IsEligible(int hash)
    {
        if (hash == 0 || ObjectDB.instance == null)
        {
            return false;
        }

        if (!EligibleByHash.TryGetValue(hash, out bool eligible))
        {
            GameObject prefab = ObjectDB.instance.GetItemPrefab(hash);
            eligible = OffHand.IsEligible(prefab != null ? prefab.GetComponent<ItemDrop>()?.m_itemData : null);
            EligibleByHash[hash] = eligible;
        }

        return eligible;
    }

    private bool Init(VisEquipment vis)
    {
        Character character = vis.GetComponent<Character>();
        _animator = character != null ? character.m_animator : null;
        if (_animator == null)
        {
            return false;
        }

        _animEvent = _animator.GetComponent<CharacterAnimEvent>();
        return true;
    }

    private void SetLone(bool lone)
    {
        _lone = lone;
    }

    private void Update()
    {
        float weight = _lone ? MirrorWeight() : 0f;
        if (weight > 0f && !_graph.IsValid())
        {
            BuildGraph();
        }

        if (_graph.IsValid() && weight != _weight)
        {
            _job.Weight = weight;
            _playable.SetJobData(_job);
        }

        _weight = weight;
        SetFootIkOff(weight > 0f);
        if (!_lone && _graph.IsValid())
        {
            DestroyGraph();
        }
    }

    /// <summary>
    /// How far mirrored the pose is: fully in a mirrored attack, none outside one, and in between as the animator
    /// blends into or out of one.
    /// </summary>
    private float MirrorWeight()
    {
        if (!_animator.isActiveAndEnabled)
        {
            return 0f;
        }

        AnimatorStateInfo current = _animator.GetCurrentAnimatorStateInfo(0);
        if (!_animator.IsInTransition(0))
        {
            return IsMirrored(current) ? 1f : 0f;
        }

        float blend = Mathf.Clamp01(_animator.GetAnimatorTransitionInfo(0).normalizedTime);
        AnimatorStateInfo next = _animator.GetNextAnimatorStateInfo(0);
        return (IsMirrored(current) ? 1f - blend : 0f) + (IsMirrored(next) ? blend : 0f);
    }

    private static bool IsMirrored(AnimatorStateInfo state)
    {
        return state.tagHash == Humanoid.s_animatorTagAttack && Array.IndexOf(Unmirrored, state.shortNameHash) < 0;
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
        _graph = PlayableGraph.Create("ActiveCombat.OffHandMirror");
        _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        _playable = AnimationScriptPlayable.Create(_graph, _job);
        AnimationPlayableOutput output = AnimationPlayableOutput.Create(_graph, "OffHandMirror", _animator);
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
    private static OffHandMirrorJob CreateJob()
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

        return new OffHandMirrorJob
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
