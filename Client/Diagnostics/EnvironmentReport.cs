using System.Collections.Generic;
using BepInEx.Unity.IL2CPP;

namespace DamageableWeapons.Client.Diagnostics;

// Logged once after every plugin has loaded, so a bug report shows what this install runs alongside the mod.
internal static class EnvironmentReport
{
    internal static void Log(IReadOnlyList<string> failedPatches, int patchCount)
    {
        string fika = Version(Client.Constants.Plugin.GuidFika);
        ModLog.Info($"Environment: Fika {fika}; patches {patchCount - failedPatches.Count}/{patchCount}{(failedPatches.Count > 0 ? " failed: " + string.Join(", ", failedPatches) : string.Empty)}");
        if (Raid.FikaPresent)
        {
            ModLog.Info($"Fika bridge: {(Network.NetLink.BridgeLoaded ? "loaded" : "missing, weapon hits stay off in co-op")}");
        }
    }

    private static string Version(string guid) =>
        IL2CPPChainloader.Instance.Plugins.TryGetValue(guid, out BepInEx.PluginInfo info) ? info.Metadata.Version.ToString() : "no";
}
