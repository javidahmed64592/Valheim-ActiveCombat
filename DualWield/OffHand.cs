using ActiveCombat.Core;
using ActiveCombat.Movesets;

using BepInEx;

using UnityEngine;

namespace ActiveCombat.DualWield;

/// <summary>The key held while equipping a one-handed weapon to put it in the off-hand.</summary>
internal enum OffHandModifier
{
    Shift = 1,
    Ctrl = 2,
    Alt = 3,
}

/// <summary>
/// <para>
/// Dual wielding: a second one-handed sword, axe, mace or knife in the left hand. Holding the off-hand key while
/// equipping marks the weapon as an off-hand weapon, and a marked weapon always goes to the left hand: when equipped
/// from the inventory, when drawn again after sheathing (the game draws the left hand first) and when a save loads
/// (in inventory order). The mark is kept in the item's own data, so it survives saving; equipping the weapon without
/// the key clears it.
/// </para>
/// <para>
/// With a weapon in each hand, changing the main-hand weapon keeps the off-hand one, where the game would drop
/// anything but a shield or torch. The off-hand weapon blocks and parries, as a shield would, since the game blocks
/// with whatever is in the left hand. Spears stay main-hand only.
/// </para>
/// <para>
/// An off-hand weapon needs a main-hand item: unequipping the main-hand weapon unequips the off-hand one too, rather
/// than letting the game attack with it from the empty right hand.
/// </para>
/// </summary>
internal static class OffHand
{
    /// <summary>Without it, the left hand holds only shields and torches, as in vanilla.</summary>
    public const string Feature = "Dual wield";

    private const string MarkKey = "activecombat_offhand";

    /// <summary>
    /// A sword, axe, mace or knife held in one hand, or a one-handed weapon of a class another mod added that fights
    /// like one of them.
    /// </summary>
    public static bool IsEligible(ItemDrop.ItemData item)
    {
        return item != null && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.OneHandedWeapon
            && WeaponClasses.DualWieldAs(item) != null;
    }

    public static bool IsMarked(ItemDrop.ItemData item)
    {
        return item?.m_customData != null && item.m_customData.ContainsKey(MarkKey);
    }

    private static bool Enabled => CombatConfig.DualWield.Value;

    private static bool ModifierHeld()
    {
        return CombatConfig.OffHandModifier.Value switch
        {
            OffHandModifier.Shift => UnityInput.Current.GetKey(KeyCode.LeftShift) || UnityInput.Current.GetKey(KeyCode.RightShift),
            OffHandModifier.Ctrl => UnityInput.Current.GetKey(KeyCode.LeftControl) || UnityInput.Current.GetKey(KeyCode.RightControl),
            _ => UnityInput.Current.GetKey(KeyCode.LeftAlt) || UnityInput.Current.GetKey(KeyCode.RightAlt),
        };
    }

    /// <summary>A weapon in each hand.</summary>
    public static bool IsDualWielding(Humanoid humanoid)
    {
        return Enabled && humanoid is Player && IsEligible(humanoid.m_rightItem) && IsEligible(humanoid.m_leftItem);
    }

    /// <summary>
    /// The idle and movement pose with a weapon in each hand: the game's own dual-weapon poses, the dual knives' when
    /// a knife is in either hand and the dual axes' otherwise.
    /// </summary>
    public static ItemDrop.ItemData.AnimationState Pose(Humanoid humanoid)
    {
        return WeaponClasses.DualWieldAs(humanoid.m_rightItem) == WeaponClass.Knives || WeaponClasses.DualWieldAs(humanoid.m_leftItem) == WeaponClass.Knives
            ? ItemDrop.ItemData.AnimationState.Knives
            : ItemDrop.ItemData.AnimationState.DualAxes;
    }

    /// <summary>
    /// When the player equips an item from the inventory or hotbar, before any equip delay: the off-hand key marks a
    /// one-handed weapon for the left hand, as long as the right hand holds one too. Equipping without it clears the mark.
    /// </summary>
    public static void BeforeToggle(Player player, ItemDrop.ItemData item)
    {
        if (!IsEligible(item) || player.IsItemEquiped(item))
        {
            return;
        }

        ItemDrop.ItemData right = player.m_rightItem;
        if (Enabled && ModifierHeld() && IsEligible(right) && right != item)
        {
            item.m_customData[MarkKey] = "1";
        }
        else
        {
            _ = item.m_customData.Remove(MarkKey);
        }
    }

    /// <summary>
    /// In place of the game's EquipItem for a marked weapon: puts it in the left hand, replacing whatever is there.
    /// Returns false to let the game equip the item as usual. A marked weapon with a two-handed weapon, bow or tool in
    /// the right hand loses its mark and goes to the right hand.
    /// </summary>
    public static bool TryEquipLeft(Humanoid humanoid, ItemDrop.ItemData item, bool triggerEquipEffects, out bool result)
    {
        result = false;
        if (!Enabled || humanoid is not Player || !IsMarked(item) || !IsEligible(item))
        {
            return false;
        }

        ItemDrop.ItemData right = humanoid.m_rightItem;
        if (right == item)
        {
            return false;
        }

        if (right != null && !IsEligible(right))
        {
            _ = item.m_customData.Remove(MarkKey);
            return false;
        }

        // The game's own checks before equipping anything.
        if (humanoid.IsItemEquiped(item) || !humanoid.m_inventory.ContainsItem(item) || humanoid.InAttack() || humanoid.InDodge()
            || (!humanoid.IsDead() && humanoid.IsSwimming() && !humanoid.IsOnGround())
            || (item.m_shared.m_useDurability && item.m_durability <= 0f))
        {
            return true;
        }

        humanoid.UnequipItem(humanoid.m_leftItem, triggerEquipEffects);
        humanoid.m_leftItem = item;
        VisEquipment vis = humanoid.m_visEquipment;
        if (vis != null && vis.m_isPlayer && FejdStartup.instance == null)
        {
            _ = item.m_shared.m_equipEffect.Create(vis.m_leftHand.position, vis.m_leftHand.rotation, null, 1f, -1, humanoid.GetZDOID());
        }

        humanoid.m_hiddenRightItem = null;
        humanoid.m_hiddenLeftItem = null;
        item.m_equipped = true;
        humanoid.SetupEquipment();
        if (triggerEquipEffects)
        {
            humanoid.TriggerEquipEffect(item);
        }

        result = true;
        return true;
    }

    /// <summary>
    /// Before the game equips a one-handed weapon to the right hand: sets the off-hand weapon aside, so the game
    /// doesn't drop it. <see cref="AfterEquip"/> puts it back.
    /// </summary>
    public static ItemDrop.ItemData SetAsideOffHand(Humanoid humanoid, ItemDrop.ItemData item)
    {
        ItemDrop.ItemData left = humanoid.m_leftItem;
        if (!Enabled || humanoid is not Player || !IsEligible(item) || IsMarked(item) || !IsMarked(left) || !IsEligible(left))
        {
            return null;
        }

        humanoid.m_leftItem = null;
        return left;
    }

    /// <summary>Set while the game sheathes weapons, which empties the main hand without the weapon going away.</summary>
    private static int _hiding;

    public static void BeginHide()
    {
        _hiding++;
    }

    public static void EndHide()
    {
        _hiding--;
    }

    /// <summary>The item is the main-hand item, in hand or sheathed.</summary>
    public static bool IsMainHand(Humanoid humanoid, ItemDrop.ItemData item)
    {
        return item != null && (humanoid.m_rightItem == item || humanoid.m_hiddenRightItem == item);
    }

    /// <summary>
    /// An off-hand weapon never fights alone: with no main-hand item, in hand or sheathed, it's unequipped, so the
    /// game can't attack with it from the empty right hand. A weapon only ever goes to the main hand when it was
    /// equipped there. The game draws and loads the left hand first, so this runs once the main hand is settled:
    /// after it's unequipped, after drawing, after loading, and before an attack.
    /// </summary>
    public static void DropLoneOffHand(Humanoid humanoid, bool triggerEquipEffects)
    {
        if (humanoid is not Player || _hiding > 0 || humanoid.m_rightItem != null || humanoid.m_hiddenRightItem != null)
        {
            return;
        }

        ItemDrop.ItemData left = humanoid.m_leftItem;
        if (IsMarked(left) && IsEligible(left))
        {
            humanoid.UnequipItem(left, triggerEquipEffects);
        }

        ItemDrop.ItemData hiddenLeft = humanoid.m_hiddenLeftItem;
        if (IsMarked(hiddenLeft) && IsEligible(hiddenLeft))
        {
            humanoid.m_hiddenLeftItem = null;
            humanoid.SetupVisEquipment(humanoid.m_visEquipment, isRagdoll: false);
        }
    }

    /// <summary>Puts the off-hand weapon back next to the new main-hand weapon, or unequips it if that can't hold one.</summary>
    public static void AfterEquip(Humanoid humanoid, ItemDrop.ItemData setAside)
    {
        if (setAside == null || humanoid.m_leftItem != null)
        {
            if (setAside != null && humanoid.m_leftItem != setAside)
            {
                setAside.m_equipped = false;
            }

            return;
        }

        ItemDrop.ItemData right = humanoid.m_rightItem;
        if ((right == null || IsEligible(right)) && right != setAside && humanoid.m_inventory.ContainsItem(setAside))
        {
            humanoid.m_leftItem = setAside;
        }
        else
        {
            setAside.m_equipped = false;
        }

        humanoid.SetupEquipment();
    }
}
