using System.Collections.Generic;

using ActiveCombat.Actions;
using ActiveCombat.Core;

using HarmonyLib;

using UnityEngine;

namespace ActiveCombat.Patches;

/// <summary>Sheathing your weapons, e.g. with the hide key.</summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.HideHandItems))]
[Feature(SheatheTiming.Feature)]
internal static class Humanoid_HideHandItems_Patch
{
    private static void Postfix(Humanoid __instance, bool animation, bool __result)
    {
        if (__result && animation)
        {
            SheatheTiming.Started(__instance);
        }
    }
}

/// <summary>Drawing sheathed weapons. Vanilla only animates when something was sheathed.</summary>
[HarmonyPatch(typeof(Humanoid), "ShowHandItems")]
[Feature(SheatheTiming.Feature)]
internal static class Humanoid_ShowHandItems_Patch
{
    private static void Prefix(ItemDrop.ItemData ___m_hiddenLeftItem, ItemDrop.ItemData ___m_hiddenRightItem, out bool __state)
    {
        __state = ___m_hiddenLeftItem != null || ___m_hiddenRightItem != null;
    }

    private static void Postfix(Humanoid __instance, bool animation, bool __state)
    {
        if (__state && animation)
        {
            SheatheTiming.Started(__instance);
        }
    }
}

/// <summary>Minor actions block attacking.</summary>
[HarmonyPatch(typeof(Player), nameof(Player.InMinorAction))]
[Feature(SheatheTiming.Feature)]
internal static class Player_InMinorAction_Patch
{
    private static void Postfix(Player __instance, Animator ___m_animator, ref bool __result)
    {
        if (__result && SheatheTiming.EndedEarly(__instance, ___m_animator))
        {
            __result = false;
        }
    }
}

/// <summary>Minor actions keep you walking.</summary>
[HarmonyPatch(typeof(Player), nameof(Player.InMinorActionSlowdown))]
[Feature(SheatheTiming.Feature)]
internal static class Player_InMinorActionSlowdown_Patch
{
    private static void Postfix(Player __instance, Animator ___m_animator, ref bool __result)
    {
        if (__result && SheatheTiming.EndedEarly(__instance, ___m_animator))
        {
            __result = false;
        }
    }
}

/// <summary>Sheathed weapons are saved as equipped, so they come back after a logout.</summary>
[HarmonyPatch(typeof(Player), nameof(Player.Save))]
[Feature(SheathedWeaponsSaved.Feature)]
internal static class Player_Save_SheathedWeaponsPatch
{
    private static void Prefix(Player __instance, out List<ItemDrop.ItemData> __state)
    {
        __state = SheathedWeaponsSaved.BeforeSave(__instance);
    }

    private static void Finalizer(List<ItemDrop.ItemData> __state)
    {
        SheathedWeaponsSaved.AfterSave(__state);
    }
}
