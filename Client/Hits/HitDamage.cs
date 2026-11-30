using System;

namespace DamageableWeapons.Client.Hits;

internal struct FormulaSettings
{
    public float BaseLoss;
    public float EnergyRef;
    public float EnergyExponent;
    public float PenetrationRef;
    public float GrazeFactor;
    public float Spread;
    public float IgnoreChance;
    public float MinEnergy;
    public float MaxShare;
    public float FragmentJoulesPerDamage;
}

internal enum IgnoreReason : byte
{
    None,
    Attachment,
    LowEnergy,
    Glancing,
}

internal struct HitInput
{
    public float MassGram;
    public float SpeedSqr;
    public float Penetration;
    public float Cosine;
    public float PartMultiplier;

    // Grenade fragments: the game gives them a token mass and speed and makes them lethal through their damage value,
    // so their energy is derived from that instead.
    public bool Fragment;
    public float Damage;
    public float SpreadRoll;
    public float IgnoreRoll;
}

internal struct HitOutcome
{
    public float Energy;
    public float Loss;
    public float MaxLoss;
    public IgnoreReason Ignored;
}

internal static class HitDamage
{
    private const float GramsPerKilogram = 1000f;
    private const float MinPenetrationFactor = 0.5f;
    private const float MaxPenetrationFactor = 1.5f;

    // Rolls come in as [0, 1) values so the formula stays deterministic for tests.
    internal static HitOutcome Compute(in HitInput hit, in FormulaSettings formula)
    {
        HitOutcome outcome = new()
        {
            Energy = hit.Fragment ? hit.Damage * formula.FragmentJoulesPerDamage : 0.5f * (hit.MassGram / GramsPerKilogram) * hit.SpeedSqr,
        };
        if (hit.PartMultiplier <= 0f)
        {
            outcome.Ignored = IgnoreReason.Attachment;
            return outcome;
        }

        if (outcome.Energy < formula.MinEnergy)
        {
            outcome.Ignored = IgnoreReason.LowEnergy;
            return outcome;
        }

        if (hit.IgnoreRoll < formula.IgnoreChance)
        {
            outcome.Ignored = IgnoreReason.Glancing;
            return outcome;
        }

        float energy = (float)Math.Pow(outcome.Energy / formula.EnergyRef, formula.EnergyExponent);
        float penetration = Clamp(hit.Penetration / formula.PenetrationRef, MinPenetrationFactor, MaxPenetrationFactor);
        float angle = formula.GrazeFactor + (1f - formula.GrazeFactor) * Clamp(hit.Cosine, 0f, 1f);
        float roll = 1f - formula.Spread + 2f * formula.Spread * hit.SpreadRoll;
        outcome.Loss = formula.BaseLoss * energy * penetration * angle * hit.PartMultiplier * roll;
        outcome.MaxLoss = outcome.Loss * formula.MaxShare;
        return outcome;
    }

    private static float Clamp(float value, float min, float max) => value < min ? min : value > max ? max : value;
}
