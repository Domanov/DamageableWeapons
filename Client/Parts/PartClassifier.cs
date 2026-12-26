using EFT.InventoryLogic;

namespace DamageableWeapons.Client.Parts;

internal static class PartClassifier
{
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
