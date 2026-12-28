using System;
using System.Reflection;
using Comfort.Common;
using DamageableWeapons.Client.Bots;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Targets;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace DamageableWeapons.Client.Patches;

// The game rolls the malfunction first and then zeroes it for AI while GlobalConfiguration.Malfunction.AllowMalfForBots
// is false (the only read of the flag). The flag is switched on for the duration of the call, only for bot guns this mod
// hit, and always restored in the finalizer. Both single and automatic fire go through this method.
public class MalfunctionGatePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(Player.FirearmController.FireOperationBase),
            nameof(Player.FirearmController.FireOperationBase.ProcessInventoryOperationsForSingleshotWithMalf));

    [PatchPrefix]
    public static void PatchPrefix(Player.FirearmController.FireOperationBase __instance, out bool __state)
    {
        __state = false;
        if (!Settings.Enabled || !Settings.BotMalfunctions || HitWeapons.Count == 0 || FeatureGuard.IsOff(Feature.Bots))
        {
            return;
        }

        try
        {
            Player player = __instance.Player;
            Weapon weapon = __instance.Weapon;
            if (player == null || !player.IsAI || weapon == null || !HitWeapons.Contains(weapon.Id))
            {
                return;
            }

            GlobalConfiguration.MalfunctionSettings malfunction = Singleton<GlobalConfiguration>.Instance.Malfunction;
            if (!malfunction.AllowMalfForBots)
            {
                malfunction.AllowMalfForBots = true;
                __state = true;
            }
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Bots, exception);
        }
    }

    [PatchPostfix]
    public static void PatchPostfix(Player.FirearmController.FireOperationBase __instance, ref Weapon.EMalfunctionState malfState,
        ref Weapon.EMalfunctionSource malfSource, bool __state)
    {
        if (CritWeapons.Count > 0 && Settings.Enabled && !FeatureGuard.IsOff(Feature.Bots) && malfState == Weapon.EMalfunctionState.None)
        {
            ForceCritJam(__instance, ref malfState, ref malfSource);
        }

        if (!__state || malfState == Weapon.EMalfunctionState.None)
        {
            return;
        }

        RaidStats.NoteJam();
        if (ModLog.IsOn(VerboseCategory.Bots))
        {
            ModLog.V(VerboseCategory.Bots, $"jam allowed: {Names.Weapon(__instance.Weapon)} ({Names.Owner(__instance.Player)}) malf={malfState} dur={__instance.Weapon.Repairable?.Durability:F1}");
        }
    }

    // Set after the game's own roll and its bot filter, so a crit jams the next shot for players and bots alike.
    private static void ForceCritJam(Player.FirearmController.FireOperationBase operation, ref Weapon.EMalfunctionState malfState,
        ref Weapon.EMalfunctionSource malfSource)
    {
        try
        {
            Weapon weapon = operation.Weapon;
            if (weapon == null || !CritWeapons.Take(weapon.Id))
            {
                return;
            }

            malfState = Weapon.EMalfunctionState.Jam;
            malfSource = Weapon.EMalfunctionSource.Durability;
            if (ModLog.IsOn(VerboseCategory.Bots))
            {
                ModLog.V(VerboseCategory.Bots, $"barrel crit jam: {Names.Weapon(weapon)} ({Names.Owner(operation.Player)})");
            }
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Bots, exception);
        }
    }

    [PatchFinalizer]
    public static void PatchFinalizer(bool __state)
    {
        if (__state)
        {
            Singleton<GlobalConfiguration>.Instance.Malfunction.AllowMalfForBots = false;
        }
    }
}
