using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;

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

/// <summary>A follow-up hit leaves out what the game does once per swing, and skips the game's cone of rays.</summary>
[HarmonyPatch(typeof(Attack), nameof(Attack.DoMeleeAttack))]
[HarmonyPriority(Priority.First)]
[Feature(SwingTargets.Feature)]
internal static class Attack_DoMeleeAttack_SwingTargetsPatch
{
    private static void Prefix(Attack __instance, out SwingTargets.FollowUpScope __state)
    {
        __state = SwingTargets.BeforeMeleeHit(__instance);
    }

    private static void Finalizer(SwingTargets.FollowUpScope __state)
    {
        __state?.Restore();
    }
}

/// <summary>
/// Hands the game's melee targets to <see cref="SwingTargets.OnTargets"/> before they're hit: the list is passed
/// along on its way into the loop over it.
/// </summary>
[HarmonyPatch(typeof(Attack), nameof(Attack.DoMeleeAttack))]
[Feature(SwingTargets.Feature)]
internal static class Attack_DoMeleeAttack_SwingTargetsTranspiler
{
    private static readonly MethodInfo Hook = AccessTools.Method(typeof(SwingTargets), nameof(SwingTargets.OnTargets));

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        bool patched = false;
        foreach (CodeInstruction instruction in instructions)
        {
            if (!patched && instruction.operand is MethodInfo method && method.Name == nameof(List<>.GetEnumerator)
                && method.DeclaringType == typeof(List<Attack.HitPoint>))
            {
                // The list is on the stack: hand it and the attack to the hook too, then enumerate it as before.
                CodeInstruction dup = new(OpCodes.Dup);
                dup.labels.AddRange(instruction.labels);
                dup.blocks.AddRange(instruction.blocks);
                instruction.labels.Clear();
                instruction.blocks.Clear();
                yield return dup;
                yield return new CodeInstruction(OpCodes.Ldarg_0);
                yield return new CodeInstruction(OpCodes.Call, Hook);
                patched = true;
            }

            yield return instruction;
        }

        if (!patched)
        {
            throw new InvalidOperationException(nameof(Attack_DoMeleeAttack_SwingTargetsTranspiler) + " found nothing to patch");
        }
    }
}

/// <summary>A follow-up doesn't pause the swing again: the hit already did.</summary>
[HarmonyPatch(typeof(Character), nameof(Character.FreezeFrame))]
[Feature(SwingTargets.Feature)]
internal static class Character_FreezeFrame_SwingTargetsPatch
{
    private static bool Prefix()
    {
        return !SwingTargets.SkipFreezeFrame;
    }
}
