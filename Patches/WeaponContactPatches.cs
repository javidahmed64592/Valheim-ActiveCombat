using ActiveCombat.Core;
using ActiveCombat.Hits;

using HarmonyLib;

namespace ActiveCombat.Patches;

/// <summary>The weapon trail starting marks the swing: the blade is traced from here.</summary>
[HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.TrailOn))]
[Feature(WeaponContact.Feature)]
internal static class CharacterAnimEvent_TrailOn_WeaponContactPatch
{
    private static void Postfix(CharacterAnimEvent __instance)
    {
        WeaponContact.OnTrailOn(__instance.m_character);
    }
}

/// <summary>The weapon trail ending: a hit still waiting for contact lands.</summary>
[HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.TrailOff))]
[Feature(WeaponContact.Feature)]
internal static class CharacterAnimEvent_TrailOff_WeaponContactPatch
{
    private static void Postfix(CharacterAnimEvent __instance)
    {
        WeaponContact.OnTrailOff(__instance.m_character);
    }
}

/// <summary>
/// The game's hit waits for the blade to reach something. After the movesets' hold (which keeps a plunge's hit for
/// the landing) and before the stances pick the striking weapon.
/// </summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.OnAttackTrigger))]
[HarmonyPriority(Priority.LowerThanNormal)]
[Feature(WeaponContact.Feature)]
internal static class Humanoid_OnAttackTrigger_WeaponContactPatch
{
    private static bool Prefix(Humanoid __instance, bool __runOriginal)
    {
        return !__runOriginal || WeaponContact.AllowHit(__instance);
    }
}

/// <summary>A new attack, e.g. a chained one, lands the last one's waiting hit first.</summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.StartAttack))]
[HarmonyPriority(Priority.First)]
[Feature(WeaponContact.Feature)]
internal static class Humanoid_StartAttack_WeaponContactPatch
{
    private static void Prefix(Humanoid __instance)
    {
        WeaponContact.BeforeStartAttack(__instance);
    }
}

/// <summary>After the frame's animation: traces the blade and lands a waiting hit on contact.</summary>
[HarmonyPatch(typeof(Player), nameof(Player.LateUpdate))]
[Feature(WeaponContact.Feature)]
internal static class Player_LateUpdate_WeaponContactPatch
{
    private static void Postfix(Player __instance)
    {
        WeaponContact.AfterLateUpdate(__instance);
    }
}
