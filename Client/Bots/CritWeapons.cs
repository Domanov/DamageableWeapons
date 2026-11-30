using System;
using System.Collections.Generic;

namespace DamageableWeapons.Client.Bots;

// Guns whose barrel took a hard hit: the next shot fired from them malfunctions, for players and bots alike.
internal static class CritWeapons
{
    private static readonly HashSet<string> Ids = new(StringComparer.Ordinal);

    internal static int Count => Ids.Count;

    internal static void Mark(string id) => Ids.Add(id);

    internal static bool Take(string id) => Ids.Remove(id);

    internal static void Clear() => Ids.Clear();
}
