using ActiveCombat.Core;
using ActiveCombat.DualWield;

using HarmonyLib;

using UnityEngine;

namespace ActiveCombat.Patches;

/// <summary>The off-hand key marks a one-handed weapon for the left hand as the player equips it.</summary>
[HarmonyPatch(typeof(Player), nameof(Player.ToggleEquipped))]
[Feature(OffHand.Feature)]
internal static class Player_ToggleEquipped_DualWieldPatch
{
    private static void Prefix(Player __instance, ItemDrop.ItemData item)
    {
        OffHand.BeforeToggle(__instance, item);
    }
}

/// <summary>Marked weapons go to the left hand, and changing the main-hand weapon keeps the off-hand one.</summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.EquipItem))]
[Feature(OffHand.Feature)]
internal static class Humanoid_EquipItem_DualWieldPatch
{
    private static bool Prefix(Humanoid __instance, ItemDrop.ItemData item, bool triggerEquipEffects, ref bool __result,
        out ItemDrop.ItemData __state)
    {
        __state = null;
        if (OffHand.TryEquipLeft(__instance, item, triggerEquipEffects, out bool result))
        {
            __result = result;
            return false;
        }

        __state = OffHand.SetAsideOffHand(__instance, item);
        return true;
    }

    private static void Postfix(Humanoid __instance, ItemDrop.ItemData __state)
    {
        OffHand.AfterEquip(__instance, __state);
    }
}

/// <summary>Unequipping the main-hand weapon unequips the off-hand weapon too.</summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.UnequipItem))]
[Feature(OffHand.Feature)]
internal static class Humanoid_UnequipItem_DualWieldPatch
{
    private static void Prefix(Humanoid __instance, ItemDrop.ItemData item, out bool __state)
    {
        __state = OffHand.IsMainHand(__instance, item);
    }

    private static void Postfix(Humanoid __instance, bool triggerEquipEffects, bool __state)
    {
        if (__state)
        {
            OffHand.DropLoneOffHand(__instance, triggerEquipEffects);
        }
    }
}

/// <summary>Sheathing empties the main hand for a while, which doesn't count as unequipping it.</summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.HideHandItems))]
[Feature(OffHand.Feature)]
internal static class Humanoid_HideHandItems_DualWieldPatch
{
    private static void Prefix()
    {
        OffHand.BeginHide();
    }

    private static void Finalizer()
    {
        OffHand.EndHide();
    }
}

/// <summary>Drawing weapons whose main-hand weapon can't be drawn (e.g. it broke) leaves the off-hand one sheathed.</summary>
[HarmonyPatch(typeof(Humanoid), "ShowHandItems")]
[Feature(OffHand.Feature)]
internal static class Humanoid_ShowHandItems_DualWieldPatch
{
    private static void Postfix(Humanoid __instance)
    {
        OffHand.DropLoneOffHand(__instance, triggerEquipEffects: false);
    }
}

/// <summary>An off-hand weapon saved without its main-hand weapon isn't equipped on loading.</summary>
[HarmonyPatch(typeof(Player), "EquipInventoryItems")]
[Feature(OffHand.Feature)]
internal static class Player_EquipInventoryItems_DualWieldPatch
{
    private static void Postfix(Player __instance)
    {
        OffHand.DropLoneOffHand(__instance, triggerEquipEffects: false);
    }
}

/// <summary>
/// Before any attack, and before movesets read the weapons: never attack with an off-hand weapon from the empty
/// right hand.
/// </summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.StartAttack))]
[HarmonyPriority(Priority.High)]
[Feature(OffHand.Feature)]
internal static class Humanoid_StartAttack_DualWieldPatch
{
    private static void Prefix(Humanoid __instance)
    {
        OffHand.DropLoneOffHand(__instance, triggerEquipEffects: true);
    }
}

/// <summary>
/// A sheathed off-hand weapon goes on the back, crossed with the main-hand one: a knife on the hip where a torch goes,
/// anything else on a mirror image of the one-handed back slot. The game would put both on the same back slot.
/// </summary>
[HarmonyPatch(typeof(VisEquipment), nameof(VisEquipment.AttachBackItem))]
[Feature(OffHand.Feature)]
internal static class VisEquipment_AttachBackItem_DualWieldPatch
{
    private static bool Prefix(VisEquipment __instance, int hash, int variant, bool rightHand, int quality, ref GameObject __result)
    {
        if (rightHand || ObjectDB.instance == null)
        {
            return true;
        }

        GameObject prefab = ObjectDB.instance.GetItemPrefab(hash);
        ItemDrop.ItemData item = prefab != null ? prefab.GetComponent<ItemDrop>()?.m_itemData : null;
        if (!OffHand.IsEligible(item))
        {
            return true;
        }

        Transform joint = OffHandSheath.Joint(__instance, item);
        if (joint == null)
        {
            return true;
        }

        __result = __instance.AttachItem(hash, variant, joint, enableEquipEffects: false, backAttach: true, quality);
        return false;
    }
}

/// <summary>The main-hand weapon turns to match a sheathed off-hand weapon, so the pair sits symmetrically.</summary>
[HarmonyPatch(typeof(VisEquipment), nameof(VisEquipment.SetBackEquipped))]
[Feature(OffHand.Feature)]
internal static class VisEquipment_SetBackEquipped_DualWieldPatch
{
    private static void Postfix(VisEquipment __instance, bool __result)
    {
        if (__result)
        {
            OffHandSheath.AfterBackRebuilt(__instance);
        }
    }
}

/// <summary>With a weapon in each hand, the character stands and moves in a dual-weapon pose.</summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.SetupAnimationState))]
[Feature(OffHand.Feature)]
internal static class Humanoid_SetupAnimationState_DualWieldPatch
{
    private static void Postfix(Humanoid __instance)
    {
        if (OffHand.IsDualWielding(__instance))
        {
            __instance.SetAnimationState(OffHand.Pose(__instance));
        }
    }
}

/// <summary>Each hit of a stance attack uses the weapon in the hand that strikes.</summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.OnAttackTrigger))]
[HarmonyPriority(Priority.Low)]
[Feature(OffHand.Feature)]
internal static class Humanoid_OnAttackTrigger_DualWieldPatch
{
    private static void Prefix(Humanoid __instance, bool __runOriginal, out Stances.HitState __state)
    {
        __state = __runOriginal ? Stances.BeforeHit(__instance) : null;
    }

    private static void Finalizer(Stances.HitState __state)
    {
        Stances.AfterHit(__state);
    }
}
