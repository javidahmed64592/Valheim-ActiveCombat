using Unity.Collections;

using UnityEngine;
using UnityEngine.Animations;

namespace ActiveCombat.DualWield;

/// <summary>
/// Mirrors a humanoid pose left to right, as the editor's Mirror option does for a clip, blended in by
/// <see cref="Weight"/>: the left and right limbs swap muscle values, the spine, neck, head and jaw turn and lean the
/// other way, and the body's position and rotation reflect across the character's centre line. It runs after the
/// character's animator has finished its pose.
/// </summary>
internal struct OffHandMirrorJob : IAnimationJob
{
    public NativeArray<MuscleHandle> Left;
    public NativeArray<MuscleHandle> Right;
    public NativeArray<MuscleHandle> Negate;

    /// <summary>0 leaves the pose as it is, 1 mirrors it fully.</summary>
    public float Weight;

    /// <summary>
    /// Root motion is left as it is: the game only uses it to move the character, mostly forward.
    /// </summary>
    public readonly void ProcessRootMotion(AnimationStream stream)
    {
    }

    public void ProcessAnimation(AnimationStream stream)
    {
        if (Weight <= 0f || !stream.isHumanStream)
        {
            return;
        }

        float w = Weight;
        AnimationHumanStream human = stream.AsHuman();
        for (int i = 0; i < Left.Length; i++)
        {
            float left = human.GetMuscle(Left[i]);
            float right = human.GetMuscle(Right[i]);
            human.SetMuscle(Left[i], Mathf.Lerp(left, right, w));
            human.SetMuscle(Right[i], Mathf.Lerp(right, left, w));
        }

        float scale = 1f - (2f * w);
        for (int i = 0; i < Negate.Length; i++)
        {
            human.SetMuscle(Negate[i], scale * human.GetMuscle(Negate[i]));
        }

        Vector3 position = human.bodyLocalPosition;
        position.x *= scale;
        human.bodyLocalPosition = position;
        Quaternion rotation = human.bodyLocalRotation;
        human.bodyLocalRotation = Quaternion.Slerp(rotation, OffHandMirror.Reflect(rotation), w);
    }
}
