using System;
using System.Reflection;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Hits;
using DamageableWeapons.Client.Targets;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using HarmonyLib;
using SPT.Reflection.Patching;
using UnityEngine;
using static DamageableWeapons.Client.Patches.Constants.CorpseInitPatch;

namespace DamageableWeapons.Client.Patches;

// A dead player's gun in hands stays on the corpse: Player.CreateCorpse hands its slot map and ItemInHands to Init.
public class CorpseInitPatch : ModulePatch
{
    private static readonly AccessTools.FieldRef<Corpse, PlayerBody> BodyField = AccessTools.FieldRefAccess<Corpse, PlayerBody>(FieldPlayerBody);

    // Corpse.Init has an overload inherited from LootItem, so the parameter list picks the corpse's own.
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(Corpse), nameof(Corpse.Init), new[]
    {
        typeof(string), typeof(InventoryEquipment), typeof(BodyCustomization), typeof(bool), typeof(GameWorld), typeof(EPlayerSide),
        typeof(Vector3), typeof(Transform), typeof(bool), typeof(Diz.Binding.BindableState<Item>), typeof(bool),
        typeof(ContainerCollectionView), typeof(MongoID),
    });

    [PatchPostfix]
    public static void PatchPostfix(Corpse __instance, Diz.Binding.BindableState<Item> itemInHands, ContainerCollectionView containerCollectionView)
    {
        if (!Raid.HitsAllowed || !Settings.Enabled || FeatureGuard.IsOff(Feature.Targets))
        {
            return;
        }

        try
        {
            WeaponTargets.AddCorpse(__instance, itemInHands?.Value, containerCollectionView, BodyField(__instance));
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Targets, exception);
        }
    }
}

// Fragments are ordinary shots and are already handled per bullet; this adds the blast itself, scaled by distance.
public class ExplosionPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() => AccessTools.Method(typeof(ExplosionSharedMethods), nameof(ExplosionSharedMethods.Explosion));

    [PatchPostfix]
    public static void PatchPostfix(IExplosiveItem grenadeItem, Vector3 explosionPosition)
    {
        if (!Raid.HitsAllowed || !Settings.Enabled || Settings.BlastLoss <= 0f || grenadeItem == null || FeatureGuard.IsOff(Feature.Hits))
        {
            return;
        }

        try
        {
            BlastDamage.Apply(explosionPosition, grenadeItem.MaxExplosionDistance);
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Hits, exception);
        }
    }
}
