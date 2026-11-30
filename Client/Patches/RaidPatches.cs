using System;
using System.Reflection;
using DamageableWeapons.Client.Diagnostics;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace DamageableWeapons.Client.Patches;

public class GameStartedPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(GameWorld), nameof(GameWorld.OnGameStarted));

    [PatchPostfix]
    public static void PatchPostfix(GameWorld __instance)
    {
        try
        {
            Raid.Begin(__instance);
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Debug, exception);
        }
    }
}

// Leaving a raid destroys the world with the scene (OnDestroy); Dispose only runs when the next map or the hideout loads.
public class GameWorldDestroyPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(GameWorld), nameof(GameWorld.OnDestroy));

    [PatchPrefix]
    public static void PatchPrefix()
    {
        try
        {
            Raid.End();
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Debug, exception);
        }
    }
}

public class GameWorldDisposePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(GameWorld), nameof(GameWorld.Dispose));

    [PatchPostfix]
    public static void PatchPostfix()
    {
        try
        {
            Raid.End();
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Debug, exception);
        }
    }
}
