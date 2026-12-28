using DamageableWeapons.Fika;
using Fika.Core.Networking.LiteNetLib.Utils;

namespace DamageableWeapons.Tests;

public class PacketTests
{
    private static NetDataReader Written(INetSerializable packet)
    {
        NetDataWriter writer = new();
        packet.Serialize(writer);
        return new NetDataReader(writer.CopyData());
    }

    [Fact]
    public void HitPacketRoundTrips()
    {
        WeaponHitPacket sent = new()
        {
            OwnerNetId = 7, WeaponId = "6741a2b3c4d5e6f708192a3b", Kind = 1, Part = 2, Source = 1, Hits = 3,
            Crit = true, CriticalPart = true, Loss = 12.5f, MaxLoss = 3.1f, Energy = 2830f,
        };

        WeaponHitPacket read = new();
        read.Deserialize(Written(sent));

        Assert.True(read.Valid);
        Assert.Equal(sent.OwnerNetId, read.OwnerNetId);
        Assert.Equal(sent.WeaponId, read.WeaponId);
        Assert.Equal(sent.Kind, read.Kind);
        Assert.Equal(sent.Part, read.Part);
        Assert.Equal(sent.Source, read.Source);
        Assert.Equal(sent.Hits, read.Hits);
        Assert.True(read.Crit);
        Assert.True(read.CriticalPart);
        Assert.Equal(sent.Loss, read.Loss);
        Assert.Equal(sent.MaxLoss, read.MaxLoss);
        Assert.Equal(sent.Energy, read.Energy);
    }

    [Fact]
    public void TruncatedHitPacketIsInvalidNotThrown()
    {
        NetDataWriter writer = new();
        new WeaponHitPacket { WeaponId = "6741a2b3c4d5e6f708192a3b", Loss = 1f }.Serialize(writer);
        byte[] bytes = writer.CopyData();
        byte[] cut = new byte[bytes.Length - 3];
        System.Array.Copy(bytes, cut, cut.Length);

        WeaponHitPacket read = new();
        read.Deserialize(new NetDataReader(cut));

        Assert.False(read.Valid);
    }

    [Fact]
    public void OtherProtocolVersionIsInvalid()
    {
        NetDataWriter writer = new();
        writer.Put((byte)(WeaponStatePacket.Protocol + 1));
        writer.Put("6741a2b3c4d5e6f708192a3b");
        writer.Put(50f);
        writer.Put(90f);

        NetDataReader reader = new(writer.CopyData());
        WeaponStatePacket read = new();
        read.Deserialize(reader);

        Assert.False(read.Valid);
        Assert.Equal(WeaponStatePacket.Protocol + 1, read.Version);
        Assert.Equal(0, reader.AvailableBytes);
    }

    [Fact]
    public void StatePacketRoundTrips()
    {
        WeaponStatePacket sent = new() { OwnerNetId = 12, WeaponId = "6741a2b3c4d5e6f708192a3b", Durability = 41.5f, MaxDurability = 88.25f };

        WeaponStatePacket read = new();
        read.Deserialize(Written(sent));

        Assert.True(read.Valid);
        Assert.Equal(sent.OwnerNetId, read.OwnerNetId);
        Assert.Equal(sent.WeaponId, read.WeaponId);
        Assert.Equal(sent.Durability, read.Durability);
        Assert.Equal(sent.MaxDurability, read.MaxDurability);
    }

    private static WeaponHitPacket ValidHit() => new()
    {
        OwnerNetId = 3, WeaponId = "6741a2b3c4d5e6f708192a3b", Kind = 0, Part = 1, Source = 0, Hits = 1, Loss = 5f, MaxLoss = 1f, Energy = 1500f,
    };

    private static bool HitReadsValid(WeaponHitPacket sent)
    {
        WeaponHitPacket read = new();
        read.Deserialize(Written(sent));
        return read.Valid;
    }

    [Fact]
    public void HitPacketRejectsOutOfRangeEnums()
    {
        WeaponHitPacket kind = ValidHit();
        kind.Kind = 4;
        WeaponHitPacket part = ValidHit();
        part.Part = 6;
        WeaponHitPacket source = ValidHit();
        source.Source = 3;

        Assert.True(HitReadsValid(ValidHit()));
        Assert.False(HitReadsValid(kind));
        Assert.False(HitReadsValid(part));
        Assert.False(HitReadsValid(source));
    }

    [Fact]
    public void RejectedHitPacketLeavesNothingUnread()
    {
        WeaponHitPacket sent = ValidHit();
        sent.Kind = 4;
        NetDataReader reader = Written(sent);

        WeaponHitPacket read = new();
        read.Deserialize(reader);

        Assert.False(read.Valid);
        Assert.Equal(0, reader.AvailableBytes);
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(float.PositiveInfinity)]
    [InlineData(-1f)]
    [InlineData(20000f)]
    public void HitPacketRejectsBadLoss(float loss)
    {
        WeaponHitPacket sent = ValidHit();
        sent.Loss = loss;
        WeaponHitPacket maxLoss = ValidHit();
        maxLoss.MaxLoss = loss;

        Assert.False(HitReadsValid(sent));
        Assert.False(HitReadsValid(maxLoss));
    }

    [Theory]
    [InlineData(50f, float.NaN)]
    [InlineData(float.NaN, 90f)]
    [InlineData(95f, 90f)]
    [InlineData(-1f, 90f)]
    [InlineData(50f, 5000f)]
    public void StatePacketRejectsBadDurability(float durability, float max)
    {
        WeaponStatePacket read = new();
        read.Deserialize(Written(new WeaponStatePacket { WeaponId = "6741a2b3c4d5e6f708192a3b", Durability = durability, MaxDurability = max }));

        Assert.False(read.Valid);
    }
}
