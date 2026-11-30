using DamageableWeapons.Client.Network;

namespace DamageableWeapons.Tests;

public class NetLinkTests
{
    [Fact]
    public void SinglePlayerOwnsAndDecidesEverything()
    {
        Assert.True(NetLink.OwnsRule(false, false, true, false, false));
        Assert.True(NetLink.OwnsRule(false, false, false, false, false));
        Assert.True(NetLink.DecidesRule(false, true, false, false));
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
        Assert.Equal(owns, NetLink.OwnsRule(true, isServer, hasOwner, ownerIsYou, ownerIsBot));
    }

    [Theory]
    [InlineData(true, true, false, true)]
    [InlineData(true, false, true, false)]
    [InlineData(false, false, true, true)]
    [InlineData(false, true, false, false)]
    public void HumanBulletsAreDecidedByTheShooterEverythingElseByTheOwner(bool humanBullet, bool shooterIsYou, bool ownsTarget, bool decides)
    {
        Assert.Equal(decides, NetLink.DecidesRule(true, humanBullet, shooterIsYou, ownsTarget));
    }
}
