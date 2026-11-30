using System.Collections.Generic;
using BepInEx.Bootstrap;
using static DamageableWeapons.Client.Diagnostics.Constants.EnvironmentReport;

namespace DamageableWeapons.Client.Diagnostics;

// Logged once after every plugin has loaded, so a bug report shows what this install runs alongside the mod.
internal static class EnvironmentReport
{
    internal static void Log(IReadOnlyList<string> failedPatches, int patchCount)
    {
        string fika = Version(Client.Constants.Plugin.GuidFika);
        ModLog.Info($"Environment: Fika {fika}, SAIN {Version(GuidSain)}, Component Wear {Version(GuidComponentWear)}, Cobra's Durability Tweaks {Version(GuidCobraTweaks)}; patches {patchCount - failedPatches.Count}/{patchCount}{(failedPatches.Count > 0 ? " failed: " + string.Join(", ", failedPatches) : string.Empty)}");
        if (Raid.FikaPresent)
        {
            ModLog.Info($"Fika bridge: {(Network.NetLink.BridgeLoaded ? "loaded" : "missing, weapon hits stay off in co-op")}");
        }

        if (Chainloader.PluginInfos.ContainsKey(GuidCobraTweaks))
        {
            ModLog.Warn($"Cobra's Durability Tweaks is installed: if it disables malfunctions, damaged guns won't jam");
        }

        if (Chainloader.PluginInfos.ContainsKey(GuidComponentWear))
        {
            ModLog.Warn($"Component Wear is installed: not tested together, weapon durability may be tracked differently");
        }
    }

    private static string Version(string guid) =>
        Chainloader.PluginInfos.TryGetValue(guid, out BepInEx.PluginInfo info) ? info.Metadata.Version.ToString() : "no";
}
