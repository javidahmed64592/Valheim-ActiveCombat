using System.Collections.Generic;
using System.Reflection;

using ActiveCombat.Core;
using ActiveCombat.Movement;

using HarmonyLib;

namespace ActiveCombat.Patches;

/// <summary>An attack can start a short while after the roll's tumble, instead of after the whole roll.</summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.StartAttack))]
[Feature(DodgeRoll.Feature)]
internal static class Humanoid_StartAttack_RollPatch
{
    private static readonly MethodInfo Replacement = AccessTools.Method(typeof(DodgeRoll), nameof(DodgeRoll.BlocksAttack));

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return Transpile.ReplaceCall(instructions, nameof(Character.InDodge), Replacement, nameof(Humanoid_StartAttack_RollPatch));
    }
}
