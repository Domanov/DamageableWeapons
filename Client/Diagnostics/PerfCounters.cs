using System;
using System.Diagnostics;
using UnityEngine;

namespace DamageableWeapons.Client.Diagnostics;

// Counts are always kept (plain increments); timing only runs while the setting is on. One line per minute goes to the
// log, the overlay text is rebuilt once per second.
internal static class PerfCounters
{
    private const float LogInterval = 60f;
    private const float OverlayInterval = 1f;
    private static readonly Rect OverlayRect = new(10f, 10f, 520f, 44f);

    internal static int Segments;
    internal static int BroadPasses;
    internal static int NarrowTests;
    internal static int Hits;

    private static long _frameTicks;
    private static long _windowTicks;
    private static long _windowMaxFrame;
    private static int _windowFrames;
    private static int _windowSegments;
    private static int _windowBroad;
    private static int _windowNarrow;
    private static int _windowHits;
    private static float _windowStart;
    private static long _raidTicks;
    private static long _raidMaxFrame;
    private static float _raidMaxTime;
    private static int _raidFrames;
    private static float _overlayTime;
    private static string _overlay = string.Empty;

    internal static void AddTicks(long ticks) => _frameTicks += ticks;

    internal static void EndFrame()
    {
        _windowSegments += Segments;
        _windowBroad += BroadPasses;
        _windowNarrow += NarrowTests;
        _windowHits += Hits;
        Segments = BroadPasses = NarrowTests = Hits = 0;
        if (!Settings.PerfCounters)
        {
            _frameTicks = 0;
            return;
        }

        _windowTicks += _frameTicks;
        _windowMaxFrame = Math.Max(_windowMaxFrame, _frameTicks);
        _windowFrames++;
        _raidTicks += _frameTicks;
        if (_frameTicks > _raidMaxFrame)
        {
            _raidMaxFrame = _frameTicks;
            _raidMaxTime = Time.time - Raid.StartTime;
        }

        _raidFrames++;
        _frameTicks = 0;

        float now = Time.realtimeSinceStartup;
        if (now - _overlayTime >= OverlayInterval)
        {
            _overlayTime = now;
            _overlay = FormattableString.Invariant(
                $"{Plugin.Name}: avg {Ms(_windowTicks, _windowFrames):F3} ms/frame, max {Ms(_windowMaxFrame, 1):F3} ms | segments {_windowSegments}, broad {_windowBroad}, narrow {_windowNarrow}, hits {_windowHits}{(Settings.Verbose ? " | VERBOSE ON" : string.Empty)}");
        }

        if (now - _windowStart >= LogInterval)
        {
            float seconds = Mathf.Max(now - _windowStart, 1f);
            if (ModLog.IsOn(VerboseCategory.Perf))
            {
                ModLog.V(VerboseCategory.Perf,
                    $"avg {Ms(_windowTicks, _windowFrames):F3} ms/frame, max {Ms(_windowMaxFrame, 1):F3} ms, segments/s {_windowSegments / seconds:F0}, broad/s {_windowBroad / seconds:F1}, narrow/s {_windowNarrow / seconds:F1}, hits {_windowHits}");
            }

            ResetWindow(now);
        }
    }

    internal static void DrawOverlay() => GUI.Label(OverlayRect, _overlay);

    internal static string RaidSummary() =>
        _raidFrames == 0
            ? "timing off"
            : FormattableString.Invariant($"avg {Ms(_raidTicks, _raidFrames):F3} ms/frame, max {Ms(_raidMaxFrame, 1):F3} ms at t={_raidMaxTime:F1} over {_raidFrames} frames");

    internal static void Reset()
    {
        Segments = BroadPasses = NarrowTests = Hits = 0;
        _frameTicks = 0;
        _raidTicks = 0;
        _raidMaxFrame = 0;
        _raidMaxTime = 0f;
        _raidFrames = 0;
        ResetWindow(Time.realtimeSinceStartup);
    }

    private static void ResetWindow(float now)
    {
        _windowStart = now;
        _windowTicks = 0;
        _windowMaxFrame = 0;
        _windowFrames = 0;
        _windowSegments = _windowBroad = _windowNarrow = _windowHits = 0;
    }

    private static double Ms(long ticks, int frames) => frames == 0 ? 0.0 : ticks * 1000.0 / Stopwatch.Frequency / frames;
}
