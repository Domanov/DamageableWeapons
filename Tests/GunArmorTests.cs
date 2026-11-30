using DamageableWeapons.Client.Hits;

namespace DamageableWeapons.Tests;

public class GunArmorTests
{
    [Fact]
    public void WeakBulletStopsInStrongPart()
    {
        ArmorOutcome outcome = GunArmor.Compute(20f, 25f, GunArmorMode.StopAndSlow);

        Assert.True(outcome.Stopped);
    }

    [Fact]
    public void StrongBulletGoesThroughWeakened()
    {
        ArmorOutcome outcome = GunArmor.Compute(50f, 25f, GunArmorMode.StopAndSlow);

        Assert.False(outcome.Stopped);
        Assert.Equal(12.5f, outcome.PenetrationLoss, 3);
        Assert.Equal(0.7f, outcome.DamageFactor, 3);
        Assert.Equal(0.8f, outcome.SpeedFactor, 3);
    }

    [Fact]
    public void SlowOnlyNeverStops()
    {
        ArmorOutcome outcome = GunArmor.Compute(5f, 30f, GunArmorMode.SlowOnly);

        Assert.False(outcome.Stopped);
        Assert.Equal(0.4f, outcome.DamageFactor, 3);
    }

    [Fact]
    public void OffLeavesBulletAlone()
    {
        ArmorOutcome outcome = GunArmor.Compute(5f, 30f, GunArmorMode.Off);

        Assert.False(outcome.Stopped);
        Assert.Equal(1f, outcome.DamageFactor);
        Assert.Equal(1f, outcome.SpeedFactor);
    }
}
