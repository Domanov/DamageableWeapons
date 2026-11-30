using System;
using System.IO;
using System.Reflection;
using DamageableWeapons.Client.Diagnostics;
using UnityEngine;
using static DamageableWeapons.Client.Network.Constants.FikaBridgeLoader;

namespace DamageableWeapons.Client.Network;

// The Fika bridge is a separate DLL next to this one, loaded only when Fika is installed: loaded without Fika, its Fika
// types can't resolve and every mod that lists all types (HarmonyX's TypeByName among them) would log errors on it.
internal static class FikaBridgeLoader
{
    internal static void Load(string pluginFolder, GameObject host)
    {
        string path = Path.Combine(pluginFolder, FileBridge);
        if (!File.Exists(path))
        {
            ModLog.Warn($"Fika is installed but {FileBridge} isn't next to the mod; weapon hits stay off in co-op");
            return;
        }

        try
        {
            Type entry = Assembly.LoadFrom(path).GetType(TypeBridge, true);
            entry.GetMethod(MethodStart, BindingFlags.Public | BindingFlags.Static).Invoke(null, new object[] { host });
            NetLink.BridgeLoaded = true;
        }
        catch (Exception exception)
        {
            ModLog.Warn($"Fika bridge couldn't start, weapon hits stay off in co-op: {(exception as TargetInvocationException)?.InnerException ?? exception}");
        }
    }
}
