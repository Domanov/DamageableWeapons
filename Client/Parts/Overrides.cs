using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using DamageableWeapons.Client.Diagnostics;
using EFT.InventoryLogic;
using static DamageableWeapons.Client.Parts.Constants.Overrides;

namespace DamageableWeapons.Client.Parts;

// Optional per-template corrections for the automatic rules, read from
// BepInEx\config\DMNV-DamageableWeapons\overrides.json (OverrideFile).
// A weapon template's "mult" applies to its own body (the receiver box); "ignore" on a weapon makes it unhittable,
// on a part it makes that part's box deal no damage.
internal static class Overrides
{
    private static Dictionary<string, OverrideFile.Entry> _entries = new();

    internal static string FilePath => Path.Combine(BepInEx.Paths.ConfigPath, Plugin.Name, FileOverrides);

    // Re-read at every raid start, so edits apply without restarting the game.
    internal static void Load()
    {
        string path = FilePath;
        if (!File.Exists(path))
        {
            _entries = new Dictionary<string, OverrideFile.Entry>();
            return;
        }

        try
        {
            List<string> problems = new();
            _entries = OverrideFile.Parse(File.ReadAllText(path), problems);
            foreach (string problem in problems)
            {
                ModLog.Warn($"Overrides: {problem}");
            }

            ModLog.Info($"Overrides: {_entries.Count} entries from {path}");
        }
        catch (Exception exception)
        {
            _entries = new Dictionary<string, OverrideFile.Entry>();
            ModLog.Warn($"Overrides: {path} could not be read, ignoring it: {exception.Message}");
        }
    }

    internal static bool IsIgnored(Item item) => _entries.Count > 0 && Find(item) is { Ignore: true };

    internal static PartKind Kind(Item item, PartKind automatic) =>
        _entries.Count > 0 && Find(item) is { } entry && OverrideFile.TryPart(entry, out PartKind kind) ? kind : automatic;

    internal static float Multiplier(Item item)
    {
        if (_entries.Count == 0 || Find(item) is not { } entry)
        {
            return float.NaN;
        }

        return entry.Ignore ? 0f : entry.Multiplier ?? float.NaN;
    }

    private static OverrideFile.Entry Find(Item item) => _entries.TryGetValue(item.TemplateId.ToString(), out OverrideFile.Entry entry) ? entry : null;
}
