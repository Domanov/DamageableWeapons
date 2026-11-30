using DamageableWeapons.Client.Parts;
using EFT.Ballistics;
using UnityEngine;

namespace DamageableWeapons.Client.Hits;

internal enum GunArmorMode
{
    Off,
    SlowOnly,
    StopAndSlow,
}

internal struct ArmorOutcome
{
    public bool Stopped;
    public float PenetrationLoss;
    public float DamageFactor;
    public float SpeedFactor;
}

// A gun in the way works like a thin plate: each part takes penetration points off the bullet, steel parts most.
// A bullet with no more penetration than the part's resistance stops in it; a stronger one goes on weakened.
// Deterministic (no rolls), so every machine that simulates the bullet agrees on where it stops.
internal static class GunArmor
{
    private const float PenetrationLossShare = 0.5f;
    private const float DamageLossShare = 0.6f;
    private const float SpeedLossShare = 0.4f;
    private const float MinPenetration = 1f;

    // Penetration points, indexed by PartKind: Receiver, Barrel, Handguard, Magazine, Stock, Attachment.
    private static readonly float[] Resistance = { 25f, 30f, 8f, 10f, 5f, 3f };

    internal static float ResistanceOf(PartKind part) => Resistance[(int)part];

    internal static ArmorOutcome Compute(float penetration, float resistance, GunArmorMode mode)
    {
        ArmorOutcome outcome = new() { DamageFactor = 1f, SpeedFactor = 1f };
        if (mode == GunArmorMode.Off || resistance <= 0f)
        {
            return outcome;
        }

        if (mode == GunArmorMode.StopAndSlow && penetration <= resistance)
        {
            outcome.Stopped = true;
            return outcome;
        }

        float ratio = Mathf.Clamp01(resistance / Mathf.Max(penetration, MinPenetration));
        outcome.PenetrationLoss = resistance * PenetrationLossShare;
        outcome.DamageFactor = 1f - ratio * DamageLossShare;
        outcome.SpeedFactor = 1f - ratio * SpeedLossShare;
        return outcome;
    }

    internal static ArmorOutcome Apply(Shot shot, PartKind part)
    {
        ArmorOutcome outcome = Compute(shot.PenetrationPower, ResistanceOf(part) * Settings.GunArmorStrength, Settings.GunArmor);
        if (!outcome.Stopped && outcome.DamageFactor < 1f)
        {
            shot.PenetrationPower = Mathf.Max(shot.PenetrationPower - outcome.PenetrationLoss, MinPenetration);
            shot.Damage *= outcome.DamageFactor;
            shot.ArmorDamage *= outcome.DamageFactor;
            shot._currentVelocity *= outcome.SpeedFactor;
        }

        return outcome;
    }
}
