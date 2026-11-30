using System;
using System.Collections.Generic;
using BepInEx.Logging;
using UnityEngine;

namespace DamageableWeapons.Client.Diagnostics;

[Flags]
internal enum VerboseCategory
{
    None = 0,
    Hits = 1,
    Targets = 2,
    Models = 4,
    Bots = 8,
    Fika = 16,
    Perf = 32,
    Config = 64,
    All = Hits | Targets | Models | Bots | Fika | Perf | Config,
}

// Every message is formatted with the invariant culture, so logs from PCs with different locales read the same.
// Callers check IsOn before building a verbose message, so nothing is formatted while a category is off.
internal static class ModLog
{
    private const float WindowSeconds = 10f;
    private const int VerboseLinesPerWindow = 40;
    private const int ProblemLinesPerWindow = 5;
    private const int WarningSlot = 0;
    private const int ErrorSlotBase = 1;
    private const int VerboseSlotBase = ErrorSlotBase + FeatureGuard.FeatureCount;
    private const int SlotCount = VerboseSlotBase + 8;

    private static readonly string[] SlotNames = BuildSlotNames();
    private static readonly RateWindow[] Windows = new RateWindow[SlotCount];
    private static readonly HashSet<string> OnceKeys = new();
    private static ManualLogSource _log;

    private struct RateWindow
    {
        public float Start;
        public int Lines;
        public int Suppressed;
    }

    internal static void Init(ManualLogSource log) => _log = log;

    internal static bool IsOn(VerboseCategory category) => Settings.Verbose && (Settings.VerboseCategories & category) != 0;

    internal static void Info(FormattableString message) => _log.LogInfo(FormattableString.Invariant(message));

    internal static void V(VerboseCategory category, FormattableString message)
    {
        int slot = VerboseSlotBase + CategoryIndex(category);
        if (Allow(slot, VerboseLinesPerWindow))
        {
            _log.LogInfo($"[V][{category}] t={RaidTime()} {FormattableString.Invariant(message)}");
        }
    }

    internal static void Warn(FormattableString message)
    {
        if (Allow(WarningSlot, ProblemLinesPerWindow))
        {
            _log.LogWarning(FormattableString.Invariant(message));
        }
    }

    internal static void WarnOnce(string key, FormattableString message)
    {
        if (OnceKeys.Add(key))
        {
            Warn(message);
        }
    }

    internal static void Error(int feature, FormattableString message)
    {
        if (Allow(ErrorSlotBase + feature, ProblemLinesPerWindow))
        {
            _log.LogError(FormattableString.Invariant(message));
        }
    }

    internal static void ResetRaid()
    {
        OnceKeys.Clear();
        Array.Clear(Windows, 0, Windows.Length);
    }

    private static string RaidTime() => Raid.Active ? (Time.time - Raid.StartTime).ToString("F1", System.Globalization.CultureInfo.InvariantCulture) : "-";

    private static bool Allow(int slot, int limit)
    {
        float now = Time.realtimeSinceStartup;
        ref RateWindow window = ref Windows[slot];
        if (now - window.Start >= WindowSeconds)
        {
            if (window.Suppressed > 0)
            {
                _log.LogInfo($"[{SlotNames[slot]}] suppressed {window.Suppressed} similar lines");
            }

            window.Start = now;
            window.Lines = 0;
            window.Suppressed = 0;
        }

        if (window.Lines < limit)
        {
            window.Lines++;
            return true;
        }

        window.Suppressed++;
        return false;
    }

    private static int CategoryIndex(VerboseCategory category)
    {
        int index = 0;
        int bits = (int)category;
        while (bits > 1)
        {
            bits >>= 1;
            index++;
        }

        return index;
    }

    private static string[] BuildSlotNames()
    {
        string[] names = new string[SlotCount];
        names[WarningSlot] = "Warnings";
        for (int i = 0; i < FeatureGuard.FeatureCount; i++)
        {
            names[ErrorSlotBase + i] = $"Errors {(Feature)i}";
        }

        for (int i = 0; i < 8; i++)
        {
            names[VerboseSlotBase + i] = $"V {(VerboseCategory)(1 << i)}";
        }

        return names;
    }
}
