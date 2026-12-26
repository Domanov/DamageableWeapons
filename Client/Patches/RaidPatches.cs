using System;
using System.Reflection;
using DamageableWeapons.Client.Diagnostics;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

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
// ClientGameWorld is the base of every raid world. GameWorld.OnDestroy is empty and shares its compiled body with
// thousands of other methods, so it must not be patched.
public class GameWorldDestroyPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(ClientGameWorld), nameof(ClientGameWorld.OnDestroy));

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
