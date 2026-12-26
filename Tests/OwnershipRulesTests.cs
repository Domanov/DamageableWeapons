using DamageableWeapons.Client.Network;

namespace DamageableWeapons.Tests;

public class OwnershipRulesTests
{
    [Fact]
    public void SinglePlayerOwnsAndDecidesEverything()
    {
        Assert.True(OwnershipRules.Owns(false, false, true, false, false));
        Assert.True(OwnershipRules.Owns(false, false, false, false, false));
        Assert.True(OwnershipRules.Decides(false, true, false, false));
    }

    [Theory]
    [InlineData(true, false, false, false, true)]
    [InlineData(false, false, false, false, false)]
    [InlineData(true, true, false, true, true)]
    [InlineData(false, true, false, true, false)]
    [InlineData(true, true, true, false, true)]
    [InlineData(false, true, true, false, true)]
    [InlineData(true, true, false, false, false)]
    public void OwnerIsHumanClientOrHostForEverythingElse(bool isServer, bool hasOwner, bool ownerIsYou, bool ownerIsBot, bool owns)
    {
        Assert.Equal(owns, OwnershipRules.Owns(true, isServer, hasOwner, ownerIsYou, ownerIsBot));
    }

    [Theory]
    [InlineData(true, true, false, true)]
    [InlineData(true, false, true, false)]
    [InlineData(false, false, true, true)]
    [InlineData(false, true, false, false)]
    public void HumanBulletsAreDecidedByTheShooterEverythingElseByTheOwner(bool humanBullet, bool shooterIsYou, bool ownsTarget, bool decides)
    {
        Assert.Equal(decides, OwnershipRules.Decides(true, humanBullet, shooterIsYou, ownsTarget));
    }
}
