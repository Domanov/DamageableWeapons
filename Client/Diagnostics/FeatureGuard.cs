using System;

namespace DamageableWeapons.Client.Diagnostics;

internal enum Feature
{
    Hits,
    Targets,
    Models,
    Bots,
    Debug,
    Visuals,
}

// Code inside game hooks must never break shooting, firing or loot: every hook body catches, reports here,
// and a feature that keeps failing switches itself off until the next raid.
internal static class FeatureGuard
{
    internal const int FeatureCount = 6;
    private const int ErrorsBeforeOff = 10;

    private static readonly int[] Errors = new int[FeatureCount];
    private static readonly bool[] Off = new bool[FeatureCount];

    internal static bool IsOff(Feature feature) => Off[(int)feature];

    internal static void Fail(Feature feature, Exception exception)
    {
        int index = (int)feature;
        int count = ++Errors[index];
        if (count == 1)
        {
            ModLog.Error(index, $"{feature}: {exception}");
        }
        else
        {
            ModLog.Error(index, $"{feature}: error #{count}: {exception.GetType().Name}: {exception.Message}");
        }

        if (count >= ErrorsBeforeOff && !Off[index])
        {
            Off[index] = true;
            ModLog.Warn($"{feature}: {count} errors this raid, the feature is off until the next raid");
        }
    }

    internal static void Reset()
    {
        Array.Clear(Errors, 0, Errors.Length);
        Array.Clear(Off, 0, Off.Length);
    }

    internal static string Summary()
    {
        string summary = string.Empty;
        for (int i = 0; i < FeatureCount; i++)
        {
            if (Errors[i] > 0)
            {
                summary += $"{(Feature)i} {Errors[i]}{(Off[i] ? " (off)" : string.Empty)} ";
            }
        }

        return summary.Length == 0 ? "none" : summary.TrimEnd();
    }
}
