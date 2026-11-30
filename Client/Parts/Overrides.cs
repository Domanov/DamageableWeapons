using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using DamageableWeapons.Client.Diagnostics;
using EFT.InventoryLogic;
using Newtonsoft.Json;
using static DamageableWeapons.Client.Parts.Constants.Overrides;

namespace DamageableWeapons.Client.Parts;

// Optional per-template corrections for the automatic rules, read from
// BepInEx\config\DMNV-DamageableWeapons\overrides.json: { "<template id>": { "part": "Barrel", "mult": 2.5, "ignore": false } }.
// A weapon template's "mult" applies to its own body (the receiver box); "ignore" on a weapon makes it unhittable,
// on a part it makes that part's box deal no damage.
internal static class Overrides
{
    private static Dictionary<string, Entry> _entries = new();

    internal sealed class Entry
    {
        [JsonProperty(JsonPart)] public string Part;
        [JsonProperty(JsonMultiplier)] public float? Multiplier;
        [JsonProperty(JsonIgnore)] public bool Ignore;
    }

    internal static string FilePath => Path.Combine(BepInEx.Paths.ConfigPath, Plugin.Name, FileOverrides);

    // Re-read at every raid start, so edits apply without restarting the game.
    internal static void Load()
    {
        string path = FilePath;
        if (!File.Exists(path))
        {
            _entries = new Dictionary<string, Entry>();
            return;
        }

        try
        {
            List<string> problems = new();
            _entries = Parse(File.ReadAllText(path), problems);
            foreach (string problem in problems)
            {
                ModLog.Warn($"Overrides: {problem}");
            }

            ModLog.Info($"Overrides: {_entries.Count} entries from {path}");
        }
        catch (Exception exception)
        {
            _entries = new Dictionary<string, Entry>();
            ModLog.Warn($"Overrides: {path} could not be read, ignoring it: {exception.Message}");
        }
    }

    // Throws JsonException on malformed JSON; entries with an unknown part are kept (their multiplier and ignore flag still
    // apply) and reported in problems.
    internal static Dictionary<string, Entry> Parse(string json, List<string> problems)
    {
        Dictionary<string, Entry> entries = JsonConvert.DeserializeObject<Dictionary<string, Entry>>(json) ?? new Dictionary<string, Entry>();
        foreach (KeyValuePair<string, Entry> pair in entries)
        {
            if (pair.Value != null && pair.Value.Part != null && !TryPart(pair.Value, out _))
            {
                problems.Add($"{pair.Key} has unknown part \"{pair.Value.Part}\" (use {string.Join(", ", Enum.GetNames(typeof(PartKind)))})");
            }
        }

        return entries;
    }

    internal static bool TryPart(Entry entry, out PartKind kind)
    {
        kind = default;
        return entry.Part != null && Enum.TryParse(entry.Part, true, out kind) && Enum.IsDefined(typeof(PartKind), kind);
    }

    internal static bool IsIgnored(Item item) => _entries.Count > 0 && Find(item) is { Ignore: true };

    internal static PartKind Kind(Item item, PartKind automatic) =>
        _entries.Count > 0 && Find(item) is { } entry && TryPart(entry, out PartKind kind) ? kind : automatic;

    internal static float Multiplier(Item item)
    {
        if (_entries.Count == 0 || Find(item) is not { } entry)
        {
            return float.NaN;
        }

        return entry.Ignore ? 0f : entry.Multiplier ?? float.NaN;
    }

    private static Entry Find(Item item) => _entries.TryGetValue(item.TemplateId.ToString(), out Entry entry) ? entry : null;
}
