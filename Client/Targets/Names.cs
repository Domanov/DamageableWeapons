using EFT;
using EFT.InventoryLogic;

namespace DamageableWeapons.Client.Targets;

// Short, greppable names for log lines; full ids only appear in dumps.
internal static class Names
{
    private const int ShortIdLength = 6;

    internal static string Weapon(Item weapon) => $"{Template(weapon)}#{ShortId(weapon.Id)}";

    internal static string Template(Item item) => LocalizationExtensions.LocalizedShortName(item);

    internal static string Owner(TrackedGun target) => target.Kind switch
    {
        TargetKind.Ground => "ground",
        TargetKind.Corpse => $"corpse:{ShortId(target.Corpse != null ? target.Corpse.PlayerProfileID : null)}",
        _ => Owner(target.Owner),
    };

    internal static string Owner(Player player)
    {
        if (player == null)
        {
            return "none";
        }

        return player.IsAI
            ? $"bot:{player.Profile?.Info?.Settings?.Role}#{ShortId(player.ProfileId)}"
            : $"player:{player.Profile?.Nickname}";
    }

    private static string ShortId(string id) =>
        string.IsNullOrEmpty(id) || id.Length <= ShortIdLength ? id : id.Substring(id.Length - ShortIdLength);
}
