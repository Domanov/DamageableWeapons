using System.Collections.Generic;
using DamageableWeapons.Client.Network;
using DamageableWeapons.Client.Targets;
using UnityEngine;

namespace DamageableWeapons.Client.Hits;

internal static class BlastDamage
{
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
        if (distance < radius)
        {
            PendingHits.AddBlast(target, Settings.BlastLoss * (1f - distance / radius) * target.KindMultiplier);
        }
    }
}
