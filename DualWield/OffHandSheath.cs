using ActiveCombat.Movesets;

using UnityEngine;

namespace ActiveCombat.DualWield;

/// <summary>Where a sheathed off-hand weapon goes on the character.</summary>
internal static class OffHandSheath
{
    private const string LeftBackSlot = "activecombat_BackOneHandedLeft_attach";

    /// <summary>
    /// After the game rebuilds the sheathed weapons: with an off-hand weapon on the mirrored slot, the main-hand
    /// weapon turns half a turn around its handle, so a pair of axes or maces sits symmetrically, heads out. The
    /// mirrored slot is a rotation, not a true mirror image, so without this both heads would face the same way.
    /// </summary>
    public static void AfterBackRebuilt(VisEquipment vis)
    {
        GameObject left = vis.m_leftBackItemInstance;
        GameObject right = vis.m_rightBackItemInstance;
        if (left == null || right == null || left.transform.parent == null || left.transform.parent.name != LeftBackSlot)
        {
            return;
        }

        // Weapons point along their attach point's z axis, so this keeps the handle where it is.
        Quaternion halfTurn = Quaternion.AngleAxis(180f, Vector3.forward);
        Transform weapon = right.transform;
        weapon.localPosition = halfTurn * weapon.localPosition;
        weapon.localRotation = halfTurn * weapon.localRotation;
    }

    /// <summary>
    /// A knife goes on the hip, where a sheathed torch goes. Anything else goes on a mirror image of the one-handed
    /// back slot, so the two weapons cross on the back. Null leaves it to the game.
    /// </summary>
    public static Transform Joint(VisEquipment vis, ItemDrop.ItemData item)
    {
        return WeaponClasses.DualWieldAs(item) == WeaponClass.Knives ? vis.m_backTool : LeftBack(vis);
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
