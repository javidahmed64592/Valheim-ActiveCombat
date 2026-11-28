using ActiveCombat.Core;
using ActiveCombat.Movement;

using HarmonyLib;

namespace ActiveCombat.Patches;

/// <summary>Sets the weight classes' movement penalties once the game's items are loaded.</summary>
[HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.Awake))]
[Feature(WeightClasses.Feature)]
internal static class ObjectDB_Awake_WeightClassPatch
{
    private static void Postfix(ObjectDB __instance)
    {
        WeightClasses.Apply(__instance);
    }
}

/// <summary>The same for the copy of the items the main menu and other mods use.</summary>
[HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.CopyOtherDB))]
[Feature(WeightClasses.Feature)]
internal static class ObjectDB_CopyOtherDB_WeightClassPatch
{
    private static void Postfix(ObjectDB __instance)
    {
        WeightClasses.Apply(__instance);
    }
}
