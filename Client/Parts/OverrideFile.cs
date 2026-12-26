using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using static DamageableWeapons.Client.Parts.Constants.Overrides;

namespace DamageableWeapons.Client.Parts;

// The contents of overrides.json: { "<template id>": { "part": "Barrel", "mult": 2.5, "ignore": false } }.
internal static class OverrideFile
{
    // People edit this file by hand, so comments, trailing commas, quoted numbers and any letter case are accepted.
    private static readonly JsonSerializerOptions Options = new()
    {
        AllowTrailingCommas = true,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    internal sealed class Entry
    {
        [JsonPropertyName(JsonPart)] public string Part { get; set; }
        [JsonPropertyName(JsonMultiplier)] public float? Multiplier { get; set; }
        [JsonPropertyName(JsonIgnore)] public bool Ignore { get; set; }
    }

    // Throws JsonException on malformed JSON; entries with an unknown part are kept (their multiplier and ignore flag still
    // apply) and reported in problems.
    internal static Dictionary<string, Entry> Parse(string json, List<string> problems)
    {
        Dictionary<string, Entry> entries = JsonSerializer.Deserialize<Dictionary<string, Entry>>(json, Options) ?? new Dictionary<string, Entry>();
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
}
