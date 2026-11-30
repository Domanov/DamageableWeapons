using System.Reflection;
using DamageableWeapons.Client.Bots;
using EFT.InventoryLogic;
using HarmonyLib;
using SPT.Reflection.Patching;

namespace DamageableWeapons.Client.Patches;

// Vanilla bots and SAIN (melee fallback, dogfights, empty pistol) bring the main gun back with these two calls;
// a main gun that was shot out of action stays away.
public class ChangeToMainPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(BotWeaponSelector), nameof(BotWeaponSelector.ChangeToMain));

    [PatchPrefix]
    public static bool PatchPrefix(BotWeaponSelector __instance, ref bool __result) => MainGunAllowed(__instance, ref __result);

    internal static bool MainGunAllowed(BotWeaponSelector selector, ref bool result)
    {
        Item main = selector.FirstPrimaryWeaponItem;
        if (main == null || !DisabledWeapons.Contains(main.Id))
        {
            return true;
        }

        result = false;
        return false;
    }
}

public class TryChangeToMainPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(BotWeaponSelector), nameof(BotWeaponSelector.TryChangeToMain));

    [PatchPrefix]
    public static bool PatchPrefix(BotWeaponSelector __instance, ref bool __result) => ChangeToMainPatch.MainGunAllowed(__instance, ref __result);
}
