using System.Collections.Generic;
using System.Reflection;

using ActiveCombat.Core;
using ActiveCombat.Movesets;

using HarmonyLib;

namespace ActiveCombat.Patches;

/// <summary>Turns the local player's primary attack into their moveset's attack for what they were doing.</summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.StartAttack))]
[Feature(Movesets.Movesets.Feature)]
internal static class Humanoid_StartAttack_MovesetPatch
{
    private static readonly MethodInfo Replacement = AccessTools.Method(typeof(Movesets.Movesets), nameof(Movesets.Movesets.Clone));

    private static void Prefix(Humanoid __instance, bool secondaryAttack)
    {
        Movesets.Movesets.BeforeStartAttack(__instance, secondaryAttack);
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        return Transpile.ReplaceCall(instructions, nameof(Attack.Clone), Replacement, nameof(Humanoid_StartAttack_MovesetPatch));
    }

    private static void Finalizer(Humanoid __instance)
    {
        Movesets.Movesets.AfterStartAttack(__instance);
    }
}

/// <summary>Remembers the local player's rolls, for roll attacks just after one.</summary>
[HarmonyPatch(typeof(Player), nameof(Player.UpdateDodge))]
[Feature(Movesets.Movesets.Feature)]
internal static class Player_UpdateDodge_MovesetPatch
{
    private static void Postfix(Player __instance)
    {
        if (__instance == Player.m_localPlayer && __instance.InDodge())
        {
            AttackContexts.Rolled();
        }
    }
}

/// <summary>Remembers the local player's perfect blocks, for counter attacks.</summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.BlockAttack))]
[Feature(Movesets.Movesets.Feature)]
internal static class Humanoid_BlockAttack_MovesetPatch
{
    /// <summary>The same test vanilla uses for a perfect block, made before the block changes the timer.</summary>
    private static void Prefix(Humanoid __instance, out bool __state)
    {
        ItemDrop.ItemData blocker = __instance == Player.m_localPlayer ? __instance.GetCurrentBlocker() : null;
        __state = blocker != null
            && blocker.m_shared.m_timedBlockBonus > 1f
            && __instance.m_blockTimer != -1f
            && __instance.m_blockTimer < 0.25f;
    }

    private static void Postfix(bool __result, bool __state)
    {
        if (__result && __state)
        {
            AttackContexts.Parried();
        }
    }
}

/// <summary>A moveset attack's speed scales the animation's own speed changes.</summary>
[HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.Speed))]
[Feature(Movesets.Movesets.Feature)]
internal static class CharacterAnimEvent_Speed_MovesetPatch
{
    private static void Prefix(CharacterAnimEvent __instance, ref float speedScale)
    {
        speedScale = MovesetMotion.ScaleSpeed(__instance.m_character, speedScale);
    }
}

/// <summary>The end of a moveset attack's wind-up: the swing's speed, and the freeze of a held attack in the air.</summary>
[HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.TrailOn))]
[Feature(Movesets.Movesets.Feature)]
internal static class CharacterAnimEvent_TrailOn_MovesetPatch
{
    private static void Postfix(CharacterAnimEvent __instance)
    {
        MovesetMotion.SwingStarts(__instance.m_character, __instance.m_animator);
    }
}

/// <summary>Starts a moveset attack's speed and ends its hold on landing.</summary>
[HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.CustomFixedUpdate))]
[Feature(Movesets.Movesets.Feature)]
internal static class CharacterAnimEvent_CustomFixedUpdate_MovesetPatch
{
    private static void Postfix(CharacterAnimEvent __instance, float fixedDeltaTime)
    {
        MovesetMotion.FixedUpdate(__instance.m_character, __instance.m_animator, fixedDeltaTime);
    }
}

/// <summary>A held moveset attack in the air hits on landing instead.</summary>
[HarmonyPatch(typeof(Humanoid), nameof(Humanoid.OnAttackTrigger))]
[Feature(Movesets.Movesets.Feature)]
internal static class Humanoid_OnAttackTrigger_MovesetPatch
{
    private static bool Prefix(Humanoid __instance)
    {
        return MovesetMotion.AllowHit(__instance);
    }
}
