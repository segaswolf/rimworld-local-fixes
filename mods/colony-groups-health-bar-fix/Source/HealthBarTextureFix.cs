using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace ColonyGroupsHealthBarFix;

/// <summary>
/// Gives [LTO] Colony Groups' pawn labels a working health bar texture, so they never draw a null one.
/// </summary>
/// <remarks>
/// <para>
/// <c>TacticalGroups.GenMapUIOptimized.DrawPawnLabel</c> draws the bar under an injured colonist's
/// name with <c>Widgets.FillableBar(rect, health, OverlayHealthTex, BaseContent.ClearTex, false)</c>.
/// Vanilla <c>FillableBar</c> null-checks the background but not the fill, so a null
/// <c>OverlayHealthTex</c> becomes "null texture passed to GUI.DrawTexture" on every redraw.
/// </para>
/// <para>
/// Why it is null (confirmed in the 2026-10-08 log): another mod patches <c>DrawPawnLabel</c> from its
/// mod constructor, off the main thread. Harmony touching the class runs its static constructor there,
/// and vanilla <c>SolidColorMaterials.NewSolidColorTexture</c> refuses to create textures off the main
/// thread ("Tried to create a texture from a different thread.") and returns null. The field is
/// <c>static readonly</c>, so it stays null for the whole session.
/// </para>
/// <para>
/// The first version replaced the field by reflection. The write succeeded, yet the label kept drawing
/// null: Mono compiles an initialized <c>static readonly</c> field into the code as a constant, so
/// changing the field later changes nothing. This version is a transpiler instead: in
/// <c>DrawPawnLabel</c>, the read of <c>OverlayHealthTex</c> becomes a call to <see cref="Texture"/>,
/// which creates the texture on first use, from the UI, on the main thread.
/// </para>
/// </remarks>
[StaticConstructorOnStartup]
public static class HealthBarTextureFix
{
    private const string LabelType = "TacticalGroups.GenMapUIOptimized";
    private const string TextureField = "OverlayHealthTex";

    // The same colour Colony Groups uses for the bar.
    private static readonly Color BarColor = new(1f, 0f, 0f, 0.25f);

    private static FieldInfo field;
    private static Texture2D texture;

    static HealthBarTextureFix()
    {
        var type = AccessTools.TypeByName(LabelType);
        if (type == null) return; // Colony Groups not active: nothing to fix.

        field = AccessTools.Field(type, TextureField);
        var drawPawnLabel = AccessTools.Method(type, "DrawPawnLabel");
        if (field == null || drawPawnLabel == null)
        {
            Log.Warning($"[Colony Groups Health Bar Fix] {LabelType}.{TextureField} or DrawPawnLabel not found; " +
                        "Colony Groups probably changed. Nothing patched.");
            return;
        }

        new Harmony("localfix.colonygroups.healthbar")
            .Patch(drawPawnLabel, transpiler: new HarmonyMethod(typeof(HealthBarTextureFix), nameof(Transpiler)));
        Log.Message("[Colony Groups Health Bar Fix] Active.");
    }

    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var getter = AccessTools.Method(typeof(HealthBarTextureFix), nameof(Texture));
        var replaced = 0;
        foreach (var instruction in instructions)
        {
            if (instruction.opcode == OpCodes.Ldsfld && Equals(instruction.operand, field))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = getter;
                replaced++;
            }
            yield return instruction;
        }

        if (replaced == 0)
            Log.Warning($"[Colony Groups Health Bar Fix] No read of {TextureField} found in DrawPawnLabel; Colony Groups probably changed.");
    }

    /// <summary>Colony Groups' texture if it is usable, else ours, created once (and again if destroyed).</summary>
    public static Texture2D Texture()
    {
        if (texture != null) return texture;

        var original = (Texture2D)field.GetValue(null);
        if (original != null) return texture = original;

        texture = SolidColorMaterials.NewSolidColorTexture(BarColor);
        // ReferenceEquals tells a field that was never set apart from a texture Unity destroyed.
        var cause = ReferenceEquals(original, null) ? "never created" : "destroyed";
        Log.Message($"[Colony Groups Health Bar Fix] Created the health bar texture (Colony Groups' own was {cause}).");
        return texture;
    }
}
