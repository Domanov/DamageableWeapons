using System;
using System.Collections.Generic;

namespace DamageableWeapons.Client.Bots;

// Bot guns shot down to the durability floor through the barrel or receiver. Bots put them away and are kept from
// taking them back out (BotSelectorPatch).
internal static class DisabledWeapons
{
    private static readonly HashSet<string> Ids = new(StringComparer.Ordinal);

    internal static bool Add(string id) => Ids.Add(id);

    internal static bool Contains(string id) => Ids.Count > 0 && Ids.Contains(id);

    internal static void Clear() => Ids.Clear();
}
