namespace DamageableWeapons.Client.Parts;

internal enum PartKind : byte
{
    Receiver,
    Barrel,
    Handguard,
    Magazine,
    Stock,
    Attachment,
}

internal static class PartKinds
{
    internal const int Count = 6;
}
