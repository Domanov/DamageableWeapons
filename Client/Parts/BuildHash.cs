using EFT.InventoryLogic;

namespace DamageableWeapons.Client.Parts;

// Identifies a weapon configuration (template plus every installed part, by slot) without allocating.
internal static class BuildHash
{
    private const ulong Offset = 14695981039346656037;
    private const ulong Prime = 1099511628211;

    internal static ulong Of(Weapon weapon)
    {
        ulong hash = Mix(Offset, weapon.TemplateId.GetHashCode());
        return MixSlots(hash, weapon.Slots);
    }

    private static ulong MixSlots(ulong hash, Slot[] slots)
    {
        if (slots == null)
        {
            return hash;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            // The round in the chamber changes with every shot when a magazine holds mixed ammo.
            Item item = slots[i].ContainedItem;
            if (item == null || item is Ammo)
            {
                continue;
            }

            hash = Mix(hash, slots[i].ID.GetHashCode());
            hash = Mix(hash, item.TemplateId.GetHashCode());
            if (item is CompoundItem compound)
            {
                hash = MixSlots(hash, compound.Slots);
            }
        }

        return hash;
    }

    private static ulong Mix(ulong hash, int value) => (hash ^ (uint)value) * Prime;
}
