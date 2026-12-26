using System;
using System.Collections.Generic;

namespace DamageableWeapons.Client.Bots;

// Bot guns shot down to the durability floor through the barrel or receiver. Bots put them away and are kept from
// taking them back out (BotSelectorPatch).
internal static class DisabledWeapons
{
    private static readonly HashSet<string> Ids = new(StringComparer.Ordinal);

    // Reading an item id copies the string out of the game, so per-frame callers check this first.
    internal static bool Any => Ids.Count > 0;

    internal static bool Add(string id) => Ids.Add(id);

    internal static bool Contains(string id) => Ids.Contains(id);

    internal static void Clear() => Ids.Clear();
}
