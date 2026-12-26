using System;
using System.Diagnostics;
using System.Reflection;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Hits;
using DamageableWeapons.Client.Maths;
using EFT.Ballistics;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace DamageableWeapons.Client.Patches;

// The two-argument overload is the one Shot.Update calls once per simulation step (bullets and grenade fragments alike);
// it forwards to the five-argument overload, which is left alone so each step is seen once.
// Shot.Update only calls HandleCollision when this returns true, so a gun that stops the bullet clears the result (the
// body or wall behind is never hit) and ends the shot: Shot.Tick skips finished shots and the calculator removes them.
public class ShotCollisionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(Shot), nameof(Shot.CheckCollision), new[] { typeof(Vector3), typeof(Vector3) });

    [PatchPostfix]
    public static void PatchPostfix(Shot __instance, Vector3 prevPosition, Vector3 nextPosition, ref bool __result)
    {
        if (!Raid.HitsAllowed || !Settings.Enabled || FeatureGuard.IsOff(Feature.Hits))
        {
            return;
        }

        long start = Settings.PerfCounters ? Stopwatch.GetTimestamp() : 0;
        try
        {
            if (HitDetector.OnSegment(__instance, prevPosition.ToNumerics(), nextPosition.ToNumerics(), __result, out System.Numerics.Vector3 stopPoint))
            {
                __result = false;
                __instance._currentPosition = stopPoint.ToUnity();
                __instance.AmmoLifeTime = __instance.TimeSinceShot - 1f;
            }
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Hits, exception);
        }

        if (start != 0)
        {
            PerfCounters.AddTicks(Stopwatch.GetTimestamp() - start);
        }
    }
}
