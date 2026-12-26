using System;
using System.Reflection;
using DamageableWeapons.Client.Bots;
using DamageableWeapons.Client.Diagnostics;
using EFT.InventoryLogic;
using HarmonyLib;
using SPTushonka.Reflection.Patching;

namespace DamageableWeapons.Client.Patches;

// A main gun that was shot out of action stays away. Every way a bot takes its main gun back ends in TryChangeToSlot;
// ChangeToMain itself can't be patched, because the compiler copied its one line into its callers. Refusing looks to the
// caller like the game's own refusal (false, callback not called).
public class BotChangeSlotPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(BotWeaponSelector), nameof(BotWeaponSelector.TryChangeToSlot));

    [PatchPrefix]
    public static bool PatchPrefix(BotWeaponSelector __instance, EquipmentSlot slot, ref bool __result)
    {
        if (!DisabledWeapons.Any || FeatureGuard.IsOff(Feature.Bots))
        {
            return true;
        }

        try
        {
            if (slot != __instance._mainWeapon || __instance.FirstPrimaryWeaponItem is not { } main || !DisabledWeapons.Contains(main.Id))
            {
                return true;
            }

            __result = false;
            return false;
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Bots, exception);
            return true;
        }
    }
}
