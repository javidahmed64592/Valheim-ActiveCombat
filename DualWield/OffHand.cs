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
/// Dual wielding: a second one-handed sword, axe, mace, knife or spear in the left hand. Holding the off-hand key while
/// equipping marks the weapon as an off-hand weapon, and a marked weapon always goes to the left hand: when equipped
/// from the inventory, when drawn again after sheathing (the game draws the left hand first) and when a save loads
/// (in inventory order). The mark is kept in the item's own data, so it survives saving; equipping the weapon without
/// the key clears it.
/// </para>
/// <para>
/// With a weapon in each hand, changing the main-hand weapon keeps the off-hand one, where the game would drop
/// anything but a shield or torch. The off-hand weapon blocks and parries, as a shield would, since the game blocks
/// with whatever is in the left hand. A spear pairs with any of them, or another spear.
/// </para>
/// <para>
/// An off-hand weapon with an empty main hand fights in an off-hand stance: the weapon's own combo, mirrored to swing
/// from the left hand (<see cref="StanceMirror"/>), and a kick as the heavy. Unequipping the main-hand weapon leaves the off-hand one where it is.
/// </para>
/// </summary>
internal static class OffHand
{
    /// <summary>Without it, the left hand holds only shields and torches, as in vanilla.</summary>
    public const string Feature = "Dual wield";

    private const string MarkKey = "activecombat_offhand";

    /// <summary>
    /// A sword, axe, mace, knife or spear held in one hand, or a one-handed weapon of a class another mod added that fights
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

    /// <summary>
    /// The weapon the player fights with, for skill and damage reckoning: the off-hand weapon with an empty main hand
    /// (the game's weapon in hand is then the fists), otherwise the game's weapon in hand.
    /// </summary>
    public static ItemDrop.ItemData FightingWeapon(Humanoid humanoid)
    {
        return IsLoneOffHand(humanoid) ? humanoid.m_leftItem : humanoid.GetCurrentWeapon();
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
    /// one-handed weapon for the left hand. Equipping without it clears the mark.
    /// </summary>
    public static void BeforeToggle(Player player, ItemDrop.ItemData item)
    {
        if (!IsEligible(item) || player.IsItemEquiped(item))
        {
            return;
        }

        ItemDrop.ItemData right = player.m_rightItem;
        if (Enabled && ModifierHeld() && right != item)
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
    /// Returns false to let the game equip the item as usual. Anything in the right hand that can't pair with it (a
    /// two-handed weapon, bow, tool, spear or torch) is unequipped, as the game does for a shield, so the weapon fights
    /// in its off-hand stance.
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

        // The game's own checks before equipping anything.
        if (humanoid.IsItemEquiped(item) || !humanoid.m_inventory.ContainsItem(item) || humanoid.InAttack() || humanoid.InDodge()
            || (!humanoid.IsDead() && humanoid.IsSwimming() && !humanoid.IsOnGround())
            || (item.m_shared.m_useDurability && item.m_durability <= 0f))
        {
            return true;
        }

        humanoid.UnequipItem(humanoid.m_leftItem, triggerEquipEffects);
        if (right != null && !IsEligible(right))
        {
            humanoid.UnequipItem(right, triggerEquipEffects);
        }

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

    /// <summary>An empty main hand and an off-hand weapon: the off-hand stances.</summary>
    public static bool IsOffHandOnly(Humanoid humanoid)
    {
        return Enabled && IsLoneOffHand(humanoid);
    }

    private static bool IsLoneOffHand(Humanoid humanoid)
    {
        return humanoid is Player && humanoid.m_rightItem == null && IsMarked(humanoid.m_leftItem) && IsEligible(humanoid.m_leftItem);
    }

    /// <summary>
    /// After the game's GetCurrentWeapon: with an empty main hand and an off-hand weapon, the weapon in hand is the
    /// fists, not the off-hand weapon (the game would attack with it from the empty right hand). The off-hand
    /// stances strike with the off-hand weapon in its own animations, mirrored, and the fists' kick is their heavy.
    /// </summary>
    public static void CurrentWeapon(Humanoid humanoid, ref ItemDrop.ItemData weapon)
    {
        if (weapon != null && weapon == humanoid.m_leftItem && IsLoneOffHand(humanoid) && humanoid.m_unarmedWeapon != null)
        {
            weapon = humanoid.m_unarmedWeapon.m_itemData;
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
