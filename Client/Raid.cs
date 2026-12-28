using DamageableWeapons.Client.Bots;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Hits;
using DamageableWeapons.Client.Network;
using DamageableWeapons.Client.Parts;
using DamageableWeapons.Client.Targets;
using EFT;
using UnityEngine;

namespace DamageableWeapons.Client;

internal static class Raid
{
    internal static bool Active;
    internal static bool HitsAllowed;
    internal static float StartTime;
    internal static string Location;

    // Without the Fika bridge every client would damage guns on its own, so co-op needs it for hits to run.
    internal static bool FikaPresent;

    internal static void Begin(GameWorld world)
    {
        // Leaving a raid usually destroys the world without Dispose; if no end was seen, close the previous raid now.
        End();
        ResetState();
        Overrides.Load();
        PartModelBuilder.ClearCache();
        if (world is HideoutGameWorld)
        {
            return;
        }

        Active = true;
        HitsAllowed = !FikaPresent || NetLink.BridgeLoaded;
        StartTime = Time.time;
        Location = world.LocationId;
        string mode = !FikaPresent ? "SP" : !NetLink.BridgeLoaded ? "Fika (no bridge, hits off)" : NetLink.IsServer ? "Fika host" : "Fika client";
        ModLog.Info($"Raid start: map={Location} mode={mode} players={world.AllAlivePlayersList.Count} settings={Settings.Hash()} non-default=[{Settings.NonDefault()}]");
        if (HitsAllowed && Settings.Enabled)
        {
            Warmup.BeforeFirstShot();
        }
    }

    internal static void End()
    {
        if (!Active)
        {
            return;
        }

        PendingHits.Flush();
        ModLog.Info($"{RaidStats.Summary(Location)}");
        Active = false;
        HitsAllowed = false;
        ResetState();
    }

    private static void ResetState()
    {
        WeaponTargets.Clear();
        PendingHits.Clear();
        HitDedup.Clear();
        HitWeapons.Clear();
        CritWeapons.Clear();
        DisabledWeapons.Clear();
        BotSwitch.Clear();
        Visuals.ImpactEffects.ResetRaid();
        RaidStats.Reset();
        PartModelBuilder.ResetCounters();
        PerfCounters.Reset();
        FeatureGuard.Reset();
        ModLog.ResetRaid();
    }
}
