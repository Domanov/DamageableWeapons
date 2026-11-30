using System;
using System.Collections.Generic;

namespace DamageableWeapons.Client.Bots;

// Item ids of bot guns this mod damaged. Keyed by item, not bot, so a damaged gun another bot picks up still jams.
internal static class HitWeapons
{
    private static readonly HashSet<string> Ids = new(StringComparer.Ordinal);

    internal static int Count => Ids.Count;

    internal static void Add(string id) => Ids.Add(id);

    internal static bool Contains(string id) => Ids.Contains(id);

    internal static void Clear() => Ids.Clear();
}
