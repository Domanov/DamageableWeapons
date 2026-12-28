using System.Collections.Generic;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Maths;
using DamageableWeapons.Client.Network;
using DamageableWeapons.Client.Parts;
using DamageableWeapons.Client.Targets;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace DamageableWeapons.Client.Hits;

internal static class BlastDamage
{
    private const float ExplosionLift = 0.1f;
    private const float GunLift = 0.05f;

    private static readonly List<TrackedGun> Nearby = new();

    internal static void Apply(Vector3 position, float radius)
    {
        if (radius <= 0f)
        {
            return;
        }

        WeaponTargets.EnsureFresh();
        foreach (TrackedGun target in WeaponTargets.Dynamic)
        {
            Hit(target, position, radius);
        }

        Vector3 extent = new(radius, radius, radius);
        // Left over only if the last pass threw.
        Nearby.Clear();
        StaticGrid.Query(position - extent, position + extent, Nearby);
        foreach (TrackedGun target in Nearby)
        {
            if (target.IsValid())
            {
                Hit(target, position, radius);
            }
        }

        Nearby.Clear();
    }

    private static void Hit(TrackedGun target, Vector3 position, float radius)
    {
        // Every machine sees the explosion; only the gun's owner applies the blast.
        if (target.Dead || !NetLink.Owns(target.Owner) || (target.Owner != null && target.Owner.IsYourPlayer && !Settings.AffectMainPlayer))
        {
            return;
        }

        float distance = Vector3.Distance(target.Center, position);
        if (distance >= radius || Overrides.IsIgnored(target.Weapon))
        {
            return;
        }

        if (Blocked(position, target.Center))
        {
            if (ModLog.IsOn(VerboseCategory.Hits))
            {
                ModLog.V(VerboseCategory.Hits, $"blast blocked by cover: {Names.Weapon(target.Weapon)} ({Names.Owner(target)}) at {distance:F1}m");
            }

            return;
        }

        PendingHits.AddBlast(target, Settings.BlastLoss * (1f - distance / radius) * target.KindMultiplier);
    }

    // The same obstacle test the game uses when a grenade breaks lamps (LampController.TryToBlowUp): walls, floors, doors
    // and terrain shield a gun. Both ends are lifted a little so a grenade and a gun lying on the same floor don't graze it.
    private static bool Blocked(Vector3 explosion, Vector3 gun) =>
        Physics.Linecast((explosion + Vector3.UnitY * ExplosionLift).ToUnity(), (gun + Vector3.UnitY * GunLift).ToUnity(), LayersMaskController.GrenadeObstaclesColliderMask);
}
