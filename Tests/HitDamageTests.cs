using DamageableWeapons.Client.Hits;

namespace DamageableWeapons.Tests;

public class HitDamageTests
{
    private static readonly FormulaSettings Defaults = new()
    {
        BaseLoss = 8f,
        EnergyRef = 2000f,
        EnergyExponent = 0.7f,
        PenetrationRef = 40f,
        GrazeFactor = 0.3f,
        Spread = 0.35f,
        IgnoreChance = 0.15f,
        MinEnergy = 50f,
        MaxShare = 0.25f,
        FragmentJoulesPerDamage = 15f,
    };

    // 7.62x39 PS: 7.9 g at ~712 m/s ≈ 2000 J, penetration 40, square hit, middle of the roll.
    private static HitInput ReferenceHit(float multiplier = 1f) => new()
    {
        MassGram = 7.9f,
        SpeedSqr = 712f * 712f,
        Penetration = 40f,
        Cosine = 1f,
        PartMultiplier = multiplier,
        SpreadRoll = 0.5f,
        IgnoreRoll = 0.99f,
    };

    [Fact]
    public void ReferenceHitLosesBaseLoss()
    {
        HitOutcome outcome = HitDamage.Compute(ReferenceHit(), Defaults);

        Assert.Equal(IgnoreReason.None, outcome.Ignored);
        Assert.InRange(outcome.Energy, 1990f, 2010f);
        Assert.InRange(outcome.Loss, 7.9f, 8.1f);
        Assert.Equal(outcome.Loss * 0.25f, outcome.MaxLoss, 4);
    }

    [Fact]
    public void BarrelLosesMoreThanStock()
    {
        float barrel = HitDamage.Compute(ReferenceHit(3f), Defaults).Loss;
        float stock = HitDamage.Compute(ReferenceHit(0.3f), Defaults).Loss;

        Assert.Equal(10f, barrel / stock, 3);
    }

    [Fact]
    public void BigCaliberIsNotLinearInEnergy()
    {
        HitInput magnum = ReferenceHit();
        magnum.MassGram = 16.2f;
        magnum.SpeedSqr = 900f * 900f;
        HitOutcome reference = HitDamage.Compute(ReferenceHit(), Defaults);
        HitOutcome big = HitDamage.Compute(magnum, Defaults);

        float energyRatio = big.Energy / reference.Energy;
        Assert.True(big.Loss / reference.Loss < energyRatio);
        Assert.True(big.Loss > reference.Loss);
    }

    [Fact]
    public void PenetrationFactorIsClamped()
    {
        HitInput low = ReferenceHit();
        low.Penetration = 1f;
        HitInput high = ReferenceHit();
        high.Penetration = 1000f;
        float reference = HitDamage.Compute(ReferenceHit(), Defaults).Loss;

        Assert.Equal(reference * 0.5f, HitDamage.Compute(low, Defaults).Loss, 3);
        Assert.Equal(reference * 1.5f, HitDamage.Compute(high, Defaults).Loss, 3);
    }

    [Fact]
    public void GrazingHitUsesGrazeFactor()
    {
        HitInput graze = ReferenceHit();
        graze.Cosine = 0f;
        float reference = HitDamage.Compute(ReferenceHit(), Defaults).Loss;

        Assert.Equal(reference * 0.3f, HitDamage.Compute(graze, Defaults).Loss, 3);
    }

    [Theory]
    [InlineData(0f, 0.65f)]
    [InlineData(1f, 1.35f)]
    public void SpreadRollScalesWithinSpread(float roll, float factor)
    {
        HitInput hit = ReferenceHit();
        hit.SpreadRoll = roll;
        float reference = HitDamage.Compute(ReferenceHit(), Defaults).Loss;

        Assert.Equal(reference * factor, HitDamage.Compute(hit, Defaults).Loss, 3);
    }

    [Fact]
    public void AttachmentOnlyHitIsIgnored()
    {
        HitOutcome outcome = HitDamage.Compute(ReferenceHit(0f), Defaults);

        Assert.Equal(IgnoreReason.Attachment, outcome.Ignored);
        Assert.Equal(0f, outcome.Loss);
    }

    [Fact]
    public void LowEnergyHitIsIgnored()
    {
        HitInput fragment = ReferenceHit();
        fragment.MassGram = 0.2f;
        fragment.SpeedSqr = 300f * 300f;

        HitOutcome outcome = HitDamage.Compute(fragment, Defaults);

        Assert.Equal(IgnoreReason.LowEnergy, outcome.Ignored);
        Assert.Equal(0f, outcome.Loss);
    }

    [Fact]
    public void FragmentEnergyComesFromDamageNotMass()
    {
        HitInput fragment = ReferenceHit();
        fragment.Fragment = true;
        fragment.Damage = 55f;
        fragment.MassGram = 0.09f;
        fragment.SpeedSqr = 90f * 90f;
        fragment.Penetration = 10f;

        HitOutcome outcome = HitDamage.Compute(fragment, Defaults);

        Assert.Equal(IgnoreReason.None, outcome.Ignored);
        Assert.Equal(825f, outcome.Energy, 2);
        Assert.InRange(outcome.Loss, 1f, 4f);
    }

    [Fact]
    public void IgnoreRollBelowChanceIsGlancing()
    {
        HitInput hit = ReferenceHit();
        hit.IgnoreRoll = 0.1f;

        Assert.Equal(IgnoreReason.Glancing, HitDamage.Compute(hit, Defaults).Ignored);
    }
}
