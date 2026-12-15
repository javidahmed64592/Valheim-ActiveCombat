using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

using ActiveCombat.Core;

using HarmonyLib;

using Xunit;

namespace ActiveCombat.Tests;

public class TranspileTests
{
    private const BindingFlags Private = BindingFlags.Static | BindingFlags.NonPublic;

    /// <summary>Found with plain reflection, as Harmony's AccessTools only loads on the game's runtime.</summary>
    private static readonly MethodInfo Original = typeof(TranspileTests).GetMethod(nameof(Old), Private);
    private static readonly MethodInfo Replacement = typeof(TranspileTests).GetMethod(nameof(New), Private);
    private static readonly FieldInfo Field = typeof(TranspileTests).GetField(nameof(_duration), Private);

    private static float _duration = 1f;

    private static List<CodeInstruction> Code =>
    [
        new(OpCodes.Ldsfld, Field),
        new(OpCodes.Call, Original),
        new(OpCodes.Ret),
    ];

    [Fact]
    public void ReplaceCallSwapsTheMethod()
    {
        List<CodeInstruction> patched = [.. Transpile.ReplaceCall(Code, nameof(Old), Replacement, "Test")];

        Assert.Equal(3, patched.Count);
        Assert.True(patched[1].Calls(Replacement));
    }

    [Fact]
    public void RemoveCallPopsWhatTheCallTookAndKeepsItsLabels()
    {
        List<CodeInstruction> code = Code;
        Label label = new DynamicMethod("labels", typeof(void), []).GetILGenerator().DefineLabel();
        code[1].labels.Add(label);

        List<CodeInstruction> patched = [.. Transpile.RemoveCall(code, nameof(Old), 2, "Test")];

        Assert.Equal([OpCodes.Ldsfld, OpCodes.Pop, OpCodes.Pop, OpCodes.Ret], patched.Select(instruction => instruction.opcode));
        Assert.Equal([label], patched[1].labels);
    }

    [Fact]
    public void ScaleFieldPassesTheValueReadThroughTheMethod()
    {
        List<CodeInstruction> patched = [.. Transpile.ScaleField(Code, Field, Replacement, "Test")];

        Assert.Equal(4, patched.Count);
        Assert.True(patched[0].LoadsField(Field));
        Assert.True(patched[1].Calls(Replacement));
    }

    [Fact]
    public void FindingNothingToPatchFails()
    {
        _ = Assert.Throws<InvalidOperationException>(() => Transpile.ReplaceCall(Code, "Missing", Replacement, "Test").ToList());
        _ = Assert.Throws<InvalidOperationException>(() => Transpile.RemoveCall(Code, "Missing", 1, "Test").ToList());
        _ = Assert.Throws<InvalidOperationException>(() => Transpile.ScaleField([], Field, Replacement, "Test").ToList());
    }

    private static void Old(float duration)
    {
        _duration = duration;
    }

    private static float New(float duration)
    {
        return duration * 2f;
    }
}
