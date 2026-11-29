using ActiveCombat.Movesets;

using UnityEngine;

namespace ActiveCombat.DualWield;

/// <summary>Where a sheathed off-hand weapon goes on the character.</summary>
internal static class OffHandSheath
{
    private const string LeftBackSlot = "activecombat_BackOneHandedLeft_attach";

    /// <summary>
    /// A knife goes on the hip, where a sheathed torch goes. Anything else goes on a mirror image of the one-handed
    /// back slot, so the two weapons cross on the back. Null leaves it to the game.
    /// </summary>
    public static Transform Joint(VisEquipment vis, ItemDrop.ItemData item)
    {
        return WeaponClasses.Of(item) == WeaponClass.Knives ? vis.m_backTool : LeftBack(vis);
    }

    /// <summary>
    /// The mirror image of the one-handed back slot, made once per character on the same spine bone. The bone's x axis
    /// runs across the body (the shoulders sit at -x and +x), so mirroring negates x in position and the y and z
    /// parts of the rotation.
    /// </summary>
    private static Transform LeftBack(VisEquipment vis)
    {
        Transform right = vis.m_backMelee;
        if (right == null || right.parent == null)
        {
            return null;
        }

        Transform existing = right.parent.Find(LeftBackSlot);
        if (existing != null)
        {
            return existing;
        }

        Transform left = new GameObject(LeftBackSlot).transform;
        left.SetParent(right.parent, worldPositionStays: false);
        Vector3 position = right.localPosition;
        Quaternion rotation = right.localRotation;
        left.localPosition = new Vector3(-position.x, position.y, position.z);
        left.localRotation = new Quaternion(rotation.x, -rotation.y, -rotation.z, rotation.w);
        left.localScale = right.localScale;
        return left;
    }
}
