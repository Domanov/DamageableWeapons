using EFT.InventoryLogic;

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

    // Custom items are created as the class of their vanilla parent, so a type check covers modded parts too.
    internal static PartKind Classify(Item item) => item switch
    {
        Barrel or MuzzleMod or Gasblock => PartKind.Barrel,
        Receiver => PartKind.Receiver,
        Handguard => PartKind.Handguard,
        Magazine => PartKind.Magazine,
        Stock or PistolGrip => PartKind.Stock,
        _ => PartKind.Attachment,
    };
}
