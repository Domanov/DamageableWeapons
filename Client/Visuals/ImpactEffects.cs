using System;
using System.Collections.Generic;
using System.Text;
using Comfort.Common;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Parts;
using DamageableWeapons.Client.Targets;
using EFT;
using EFT.Ballistics;
using EFT.CameraControl;
using EFT.InventoryLogic;
using HarmonyLib;
using Systems.Effects;
using UnityEngine;
using static DamageableWeapons.Client.Visuals.Constants.ImpactEffects;

namespace DamageableWeapons.Client.Visuals;

// Impact feedback from the game's own effects. The part's material gives the sound and flash; AddEffectEmit is called
// directly with withDecal off, because Effects.Emit always projects a world decal onto whatever is behind the gun.
// The heavy-metal effect has no particle systems in this game version, so metal parts also get the particles of a
// "spark" material, emitted straight from its particle systems so its sound doesn't play on top.
internal static class ImpactEffects
{
    private const int MaxPerWeaponPerFrame = 2;
    private const float Volume = 1f;

    // Tried in order when the configured spark material has no particles.
    private static readonly MaterialType[] SparkFallbacks =
    {
        MaterialType.MetalThin, MaterialType.GarbageMetal, MaterialType.Grate, MaterialType.Chainfence, MaterialType.HelmetRicochet,
        MaterialType.MetalNoDecal, MaterialType.Helmet, MaterialType.BodyArmor, MaterialType.GenericHard,
    };

    private static readonly AccessTools.FieldRef<Effects, Dictionary<MaterialType, Effects.Effect>> EffectsByMaterial =
        AccessTools.FieldRefAccess<Effects, Dictionary<MaterialType, Effects.Effect>>(FieldEffectsDict);

    private static readonly Dictionary<Weapon, int> PlayedThisFrame = new();
    private static int _frame = -1;
    private static Effects _sparkSource;
    private static MaterialType _sparkConfigured;
    private static Effects.Effect _spark;
    private static bool _tableLogged;

    internal static void Play(Shot shot, TrackedGun target, PartKind part, Vector3 point, Vector3 normal)
    {
        if (!Settings.ImpactEffects || !Singleton<Effects>.Instantiated || FeatureGuard.IsOff(Feature.Visuals))
        {
            return;
        }

        int frame = Time.frameCount;
        if (frame != _frame)
        {
            _frame = frame;
            PlayedThisFrame.Clear();
        }

        // A grenade sends dozens of fragments through one gun; a couple of hits per gun per frame reads the same.
        PlayedThisFrame.TryGetValue(target.Weapon, out int played);
        if (played >= MaxPerWeaponPerFrame)
        {
            return;
        }

        PlayedThisFrame[target.Weapon] = played + 1;
        try
        {
            Effects effects = Singleton<Effects>.Instance;
            Dictionary<MaterialType, Effects.Effect> byMaterial = EffectsByMaterial(effects);
            if (ModLog.IsOn(VerboseCategory.Hits))
            {
                LogTableOnce(byMaterial);
            }

            EPointOfView pov = target.Owner != null && target.Owner.IsYourPlayer ? target.Owner.PointOfView : EPointOfView.ThirdPerson;
            MaterialType material = MaterialOf(part);
            if (byMaterial.TryGetValue(material, out Effects.Effect effect))
            {
                effects.AddEffectEmit(effect, point, normal, null, false, Volume, false, true, false, pov);
            }

            if (HollywoodFxBridge.Available)
            {
                HollywoodFxBridge.Emit(shot, material, point, normal);
                return;
            }

            // The game shows impact particles only for third-person views (none on your own gun in first person); parts
            // whose own effect already has particles don't get a second set.
            if (pov == EPointOfView.ThirdPerson && part != PartKind.Stock && Settings.Sparks && !HasParticles(byMaterial, material))
            {
                EmitSparks(effects, byMaterial, point, normal);
            }
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Visuals, exception);
        }
    }

    internal static void ResetRaid()
    {
        _sparkSource = null;
        PlayedThisFrame.Clear();
        _frame = -1;
    }

    // Mirrors what Effect.Emit does for particles: shift along the normal, then each system checks its distance range.
    private static void EmitSparks(Effects effects, Dictionary<MaterialType, Effects.Effect> byMaterial, Vector3 point, Vector3 normal)
    {
        Effects.Effect spark = SparkEffect(effects, byMaterial);
        if (spark == null)
        {
            return;
        }

        float distance = CameraManager.Instance != null ? CameraManager.Instance.Distance(point) : 0f;
        if (spark.BasicParticleSystemMediator != null)
        {
            spark.BasicParticleSystemMediator.Emit(point, Quaternion.LookRotation(normal));
        }

        Vector3 position = point + normal * spark.ParticlesShift;
        foreach (Effects.Effect.ParticleSys particles in spark.Particles)
        {
            particles.Emit(position, normal, distance);
        }
    }

    private static Effects.Effect SparkEffect(Effects effects, Dictionary<MaterialType, Effects.Effect> byMaterial)
    {
        if (_sparkSource == effects && _sparkConfigured == Settings.SparkMaterial)
        {
            return _spark;
        }

        _sparkSource = effects;
        _sparkConfigured = Settings.SparkMaterial;
        _spark = null;
        MaterialType chosen = Settings.SparkMaterial;
        if (!HasParticles(byMaterial, chosen))
        {
            foreach (MaterialType fallback in SparkFallbacks)
            {
                if (HasParticles(byMaterial, fallback))
                {
                    chosen = fallback;
                    break;
                }
            }
        }

        if (HasParticles(byMaterial, chosen))
        {
            _spark = byMaterial[chosen];
        }

        if (ModLog.IsOn(VerboseCategory.Hits))
        {
            ModLog.V(VerboseCategory.Hits, $"sparks: configured {Settings.SparkMaterial}, using {(_spark != null ? chosen.ToString() : "none (no material has particles)")}");
        }
        return _spark;
    }

    private static bool HasParticles(Dictionary<MaterialType, Effects.Effect> byMaterial, MaterialType material) =>
        byMaterial.TryGetValue(material, out Effects.Effect effect)
        && (effect.BasicParticleSystemMediator != null || (effect.Particles != null && effect.Particles.Length > 0));

    // Once per session with verbose on: which materials have particles, so the spark setting can be chosen from real data.
    private static void LogTableOnce(Dictionary<MaterialType, Effects.Effect> byMaterial)
    {
        if (_tableLogged)
        {
            return;
        }

        _tableLogged = true;
        StringBuilder table = new();
        foreach (KeyValuePair<MaterialType, Effects.Effect> pair in byMaterial)
        {
            Effects.Effect effect = pair.Value;
            table.Append(FormattableString.Invariant($" {pair.Key}: {effect.Particles?.Length ?? 0}"));
            if (effect.Particles != null)
            {
                foreach (Effects.Effect.ParticleSys particles in effect.Particles)
                {
                    table.Append(FormattableString.Invariant($" [{particles.Distance.x:F0}-{particles.Distance.y:F0}m]"));
                }
            }

            table.Append(effect.BasicParticleSystemMediator != null ? " +mediator;" : ";");
        }

        ModLog.V(VerboseCategory.Hits, $"impact effect particle systems per material:{table}");
    }

    private static MaterialType MaterialOf(PartKind part) => part switch
    {
        PartKind.Barrel or PartKind.Receiver => MaterialType.MetalThick,
        PartKind.Stock => MaterialType.Plastic,
        _ => MaterialType.MetalThin,
    };
}
