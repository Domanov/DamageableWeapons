using System;
using Comfort.Common;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Hits;
using DamageableWeapons.Client.Targets;
using EFT;
using EFT.InventoryLogic;

namespace DamageableWeapons.Client.Network;

// Entry points for messages from other machines; Fika delivers them on the main thread while it polls the network.
internal static class RemoteHits
{
    internal static void OnHit(HitMessage message)
    {
        if (!Raid.Active || FeatureGuard.IsOff(Feature.Hits))
        {
            return;
        }

        try
        {
            Player owner = null;
            if (message.OwnerNetId != 0)
            {
                owner = NetLink.PlayerByNetId?.Invoke(message.OwnerNetId);
                if (owner == null)
                {
                    return;
                }
            }

            if (!NetLink.Owns(owner) || !AllowedHere(owner, message.Kind) || Find(message.WeaponId) is not Weapon weapon)
            {
                return;
            }

            PendingHits.ApplyRemote(owner, weapon, message);
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Hits, exception);
        }
    }

    internal static void OnState(StateMessage message)
    {
        if (!Raid.Active || FeatureGuard.IsOff(Feature.Hits))
        {
            return;
        }

        try
        {
            // The owner's own copy is the truth: a state for a gun this machine owns can only be stale or come from a
            // machine that wrongly thinks it owns the gun. An owner that left can't be resolved; its last state is kept.
            Player owner = message.OwnerNetId != 0 ? NetLink.PlayerByNetId?.Invoke(message.OwnerNetId) : null;
            bool ownerKnown = message.OwnerNetId == 0 || owner != null;
            if ((ownerKnown && NetLink.Owns(owner)) || Find(message.WeaponId) is not Weapon weapon || weapon.Repairable == null)
            {
                return;
            }

            weapon.Repairable.MaxDurability = message.MaxDurability;
            weapon.Repairable.Durability = Math.Min(message.Durability, message.MaxDurability);
            if (ModLog.IsOn(VerboseCategory.Fika))
            {
                ModLog.V(VerboseCategory.Fika, $"state {weapon.Id}: dur {message.Durability:F1} max {message.MaxDurability:F1}");
            }
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Hits, exception);
        }
    }

    // The machine that decided the hit only knows its own settings; the gun owner's settings are checked here.
    private static bool AllowedHere(Player owner, TargetKind kind) =>
        Settings.Enabled
        && (owner == null || !owner.IsYourPlayer || Settings.AffectMainPlayer)
        && (kind is not (TargetKind.Ground or TargetKind.Corpse) || Settings.WorldGuns);

    // Item ids are the same on every machine in a Fika raid; the world lookup covers loot and every player's inventory.
    private static Item Find(string id)
    {
        GameWorld world = Singleton<GameWorld>.Instance;
        if (world == null || string.IsNullOrEmpty(id))
        {
            return null;
        }

        var result = world.FindItemById(id);
        return result.Failed ? null : result.Value;
    }
}
