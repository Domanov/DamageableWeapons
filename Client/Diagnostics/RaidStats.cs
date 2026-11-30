using System;
using System.Collections.Generic;
using System.Text;
using DamageableWeapons.Client.Hits;
using DamageableWeapons.Client.Parts;
using DamageableWeapons.Client.Targets;

namespace DamageableWeapons.Client.Diagnostics;

// Always collected (a few increments per real hit), so the raid-end summary works without verbose logging.
internal static class RaidStats
{
    private static readonly int[] HitsByPart = new int[PartKinds.Count];
    private static readonly int[] HitsBySource = new int[3];
    private static readonly int[] AppliedByKind = new int[4];
    private static readonly int[] Ignored = new int[4];
    private static readonly Dictionary<string, ModelFallback> Fallbacks = new();
    private static float _durabilityRemoved;
    private static float _maxRemoved;
    private static int _applied;
    private static int _capped;
    private static int _jams;
    private static int _crits;
    private static int _disabled;
    private static int _stopped;
    private static int _slowed;

    internal static void NoteHit(PartKind part, HitSource source)
    {
        HitsByPart[(int)part]++;
        HitsBySource[(int)source]++;
    }

    internal static void NoteIgnored(IgnoreReason reason) => Ignored[(int)reason]++;

    internal static void NoteApplied(TargetKind kind, float durability, float max, bool capped)
    {
        _applied++;
        AppliedByKind[(int)kind]++;
        _durabilityRemoved += durability;
        _maxRemoved += max;
        if (capped)
        {
            _capped++;
        }
    }

    internal static void NoteJam() => _jams++;

    internal static void NoteCrit() => _crits++;

    internal static void NoteDisabled() => _disabled++;

    internal static void NoteArmor(bool stopped)
    {
        if (stopped)
        {
            _stopped++;
        }
        else
        {
            _slowed++;
        }
    }

    // The fireport bore box is the normal path for guns with a built-in barrel, so only real fallbacks are listed.
    internal static void NoteFallback(string template, ModelFallback fallback)
    {
        fallback &= ~ModelFallback.FireportBarrel;
        if (fallback == ModelFallback.None)
        {
            return;
        }

        Fallbacks.TryGetValue(template, out ModelFallback known);
        Fallbacks[template] = known | fallback;
    }

    internal static void Reset()
    {
        Array.Clear(HitsByPart, 0, HitsByPart.Length);
        Array.Clear(HitsBySource, 0, HitsBySource.Length);
        Array.Clear(Ignored, 0, Ignored.Length);
        Array.Clear(AppliedByKind, 0, AppliedByKind.Length);
        Fallbacks.Clear();
        _durabilityRemoved = 0f;
        _maxRemoved = 0f;
        _applied = 0;
        _capped = 0;
        _jams = 0;
        _crits = 0;
        _disabled = 0;
        _stopped = 0;
        _slowed = 0;
    }

    internal static string Summary(string location)
    {
        StringBuilder text = new();
        text.AppendLine(Inv($"=== {Plugin.Name} raid summary: {location} ==="));
        text.Append(Inv($"hits: {HitsBySource[0] + HitsBySource[1] + HitsBySource[2]} (bullet {HitsBySource[0]}, fragment {HitsBySource[1]}, blast {HitsBySource[2]}), applied {_applied} times (in hands {AppliedByKind[0]}, slung {AppliedByKind[1]}, ground {AppliedByKind[2]}, corpse {AppliedByKind[3]}) | by part:"));
        for (int i = 0; i < PartKinds.Count; i++)
        {
            text.Append(Inv($" {(PartKind)i} {HitsByPart[i]}"));
        }

        text.AppendLine();
        text.AppendLine(Inv($"durability removed: {_durabilityRemoved:F1} (max {_maxRemoved:F1}), capped frames {_capped}"));
        text.AppendLine(Inv($"ignored: attachment {Ignored[(int)IgnoreReason.Attachment]}, lowEnergy {Ignored[(int)IgnoreReason.LowEnergy]}, glancing {Ignored[(int)IgnoreReason.Glancing]}"));
        text.AppendLine(Inv($"bot jams allowed: {_jams}, barrel crits: {_crits}, bot guns shot out: {_disabled}, bullets stopped by guns: {_stopped}, slowed: {_slowed}"));
        text.AppendLine(Inv($"tracked now: static {StaticGrid.Count}, dynamic last frame {WeaponTargets.Dynamic.Count}"));
        text.Append("fallback models:");
        if (Fallbacks.Count == 0)
        {
            text.Append(" none");
        }

        foreach (KeyValuePair<string, ModelFallback> pair in Fallbacks)
        {
            text.Append(Inv($" {pair.Key} ({pair.Value});"));
        }

        text.AppendLine();
        text.AppendLine(Inv($"models: built {PartModelBuilder.Builds}, cache hits {PartModelBuilder.CacheHits}"));
        text.AppendLine(Inv($"errors: {FeatureGuard.Summary()}"));
        text.AppendLine(Inv($"perf: {PerfCounters.RaidSummary()}"));
        text.Append("=== end ===");
        return text.ToString();
    }

    private static string Inv(FormattableString text) => FormattableString.Invariant(text);
}
