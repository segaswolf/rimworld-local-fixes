using System;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PawnEditor;

public static partial class PawnEditor
{
    public static Pawn CreateStableDuplicateOrSelf(Pawn source)
    {
        if (source == null) return null;

        Pawn duplicate = null;
        try
        {
            var pawnDuplicatorGetter = AccessTools.PropertyGetter(typeof(Find), "PawnDuplicator");
            var pawnDuplicator = pawnDuplicatorGetter?.Invoke(null, null);
            var duplicateMethod = pawnDuplicator == null
                ? null
                : AccessTools.Method(pawnDuplicator.GetType(), "Duplicate", new[] { typeof(Pawn) });
            duplicate = duplicateMethod?.Invoke(pawnDuplicator, new object[] { source }) as Pawn;
        }
        catch (Exception ex)
        {
            Log.Warning($"[Pawn Editor] Failed to duplicate pawn via vanilla duplicator. Falling back to loaded pawn. {ex.Message}");
        }

        if (duplicate == null) duplicate = source;
        RemoveAnomalyDuplicateLink(duplicate);
        FinalizeSpawnState(duplicate);
        return duplicate;
    }

    private static void RemoveAnomalyDuplicateLink(Pawn pawn)
    {
        if (pawn == null) return;

        try
        {
            var trackerField = AccessTools.Field(typeof(Pawn), "duplicate");
            var tracker = trackerField?.GetValue(pawn);
            var duplicateOfField = tracker == null ? null : AccessTools.Field(tracker.GetType(), "duplicateOf");
            duplicateOfField?.SetValue(tracker, int.MinValue);
        }
        catch
        {
        }

        try
        {
            var duplicateSickness = pawn.health?.hediffSet?.hediffs?.FirstOrDefault(h =>
                h?.def?.defName?.IndexOf("DuplicateSickness", StringComparison.OrdinalIgnoreCase) >= 0);
            if (duplicateSickness != null)
                pawn.health.RemoveHediff(duplicateSickness);
        }
        catch
        {
        }
    }

    private static void FinalizeSpawnState(Pawn pawn)
    {
        if (pawn == null) return;
        try
        {
            pawn.Notify_DisabledWorkTypesChanged();
        }
        catch
        {
        }

        try
        {
            pawn.Notify_Teleported();
            pawn.drawer?.renderer?.SetAllGraphicsDirty();
        }
        catch
        {
        }
    }
}
