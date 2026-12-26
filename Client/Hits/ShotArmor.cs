using System;
using DamageableWeapons.Client.Parts;
using EFT.Ballistics;

namespace DamageableWeapons.Client.Hits;

// Applies GunArmor to the game's bullet.
internal static class ShotArmor
{
    internal static ArmorOutcome Apply(Shot shot, PartKind part)
    {
        float penetration = shot.PenetrationPower;
        ArmorOutcome outcome = GunArmor.Compute(penetration, GunArmor.ResistanceOf(part) * Settings.GunArmorStrength, Settings.GunArmor);
        if (!outcome.Stopped && outcome.DamageFactor < 1f)
        {
            shot.PenetrationPower = MathF.Max(penetration - outcome.PenetrationLoss, GunArmor.MinPenetration);
            shot.Damage *= outcome.DamageFactor;
            shot.ArmorDamage *= outcome.DamageFactor;
            UnityEngine.Vector3 velocity = shot._velocity;
            velocity.x *= outcome.SpeedFactor;
            velocity.y *= outcome.SpeedFactor;
            velocity.z *= outcome.SpeedFactor;
            shot._velocity = velocity;
        }

        return outcome;
    }
}
