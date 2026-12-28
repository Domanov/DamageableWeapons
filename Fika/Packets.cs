using DamageableWeapons.Client.Hits;
using DamageableWeapons.Client.Parts;
using DamageableWeapons.Client.Targets;
using Fika.Core.Networking.LiteNetLib.Utils;

namespace DamageableWeapons.Fika;

// Fika doesn't catch exceptions thrown while a packet is read; one would escape into its receive loop. So readers only use
// the TryGet calls and mark the packet invalid instead of throwing; handlers ignore invalid packets.
// Values are range-checked here too: enums index arrays and floats are written into item durability, so a malformed or
// foreign packet must never get that far.
// Protocol is bumped whenever a packet's layout changes, so mixed mod versions ignore each other instead of misreading.
public struct WeaponHitPacket : INetSerializable
{
    public const byte Protocol = 1;
    private const int MaxIdLength = 64;
    private const float LossLimit = 10000f;
    private const float EnergyLimit = 10000000f;

    public bool Valid;
    public byte Version;
    public int OwnerNetId;
    public string WeaponId;
    public byte Kind;
    public byte Part;
    public byte Source;
    public byte Hits;
    public bool Crit;
    public bool CriticalPart;
    public float Loss;
    public float MaxLoss;
    public float Energy;

    public void Serialize(NetDataWriter writer)
    {
        writer.Put(Protocol);
        writer.Put(OwnerNetId);
        writer.Put(WeaponId);
        writer.Put(Kind);
        writer.Put(Part);
        writer.Put(Source);
        writer.Put(Hits);
        writer.Put(Crit);
        writer.Put(CriticalPart);
        writer.Put(Loss);
        writer.Put(MaxLoss);
        writer.Put(Energy);
    }

    public void Deserialize(NetDataReader reader)
    {
        Valid = reader.TryGetByte(out Version) && Version == Protocol
            && reader.TryGetInt(out OwnerNetId)
            && reader.TryGetString(out WeaponId) && WeaponId.Length <= MaxIdLength
            && reader.TryGetByte(out Kind) && Kind <= (byte)TargetKind.Corpse
            && reader.TryGetByte(out Part) && Part < PartKinds.Count
            && reader.TryGetByte(out Source) && Source <= (byte)HitSource.Blast
            && reader.TryGetByte(out Hits)
            && reader.TryGetBool(out Crit) && reader.TryGetBool(out CriticalPart)
            && reader.TryGetFloat(out Loss) && PacketRead.InRange(Loss, 0f, LossLimit)
            && reader.TryGetFloat(out MaxLoss) && PacketRead.InRange(MaxLoss, 0f, LossLimit)
            && reader.TryGetFloat(out Energy) && PacketRead.InRange(Energy, 0f, EnergyLimit);
        if (!Valid)
        {
            PacketRead.SkipRest(reader);
        }
    }
}

public struct WeaponStatePacket : INetSerializable
{
    public const byte Protocol = 2;
    private const int MaxIdLength = 64;
    private const float DurabilityLimit = 1000f;

    public bool Valid;
    public byte Version;
    public int OwnerNetId;
    public string WeaponId;
    public float Durability;
    public float MaxDurability;

    public void Serialize(NetDataWriter writer)
    {
        writer.Put(Protocol);
        writer.Put(OwnerNetId);
        writer.Put(WeaponId);
        writer.Put(Durability);
        writer.Put(MaxDurability);
    }

    public void Deserialize(NetDataReader reader)
    {
        Valid = reader.TryGetByte(out Version) && Version == Protocol
            && reader.TryGetInt(out OwnerNetId)
            && reader.TryGetString(out WeaponId) && WeaponId.Length <= MaxIdLength
            && reader.TryGetFloat(out Durability) && reader.TryGetFloat(out MaxDurability)
            && PacketRead.InRange(MaxDurability, 0f, DurabilityLimit) && PacketRead.InRange(Durability, 0f, MaxDurability);
        if (!Valid)
        {
            PacketRead.SkipRest(reader);
        }
    }
}

internal static class PacketRead
{
    // Fika reads packets until the buffer is empty, so leftovers of a rejected packet would be taken for another packet and throw.
    internal static void SkipRest(NetDataReader reader) => reader.SkipBytes(reader.AvailableBytes);

    // False for NaN and infinities as well as out-of-range values.
    internal static bool InRange(float value, float min, float max) => value >= min && value <= max;
}
