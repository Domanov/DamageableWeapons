using EFT.InventoryLogic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace DamageableWeapons.Client.Parts;

// Identifies a weapon configuration: template plus every installed part, by slot. Runs for every held gun twice a second,
// so it reads neither slot names nor template ids (each read copies a string out of the game); templates are single
// objects that live as long as the game, so their address identifies them.
internal static class BuildHash
{
    private const ulong Offset = 14695981039346656037;
    private const ulong Prime = 1099511628211;
    private const int EndOfPart = -1;

    internal static ulong Of(Weapon weapon)
    {
        ulong hash = Mix(Offset, weapon.Template.Pointer);
        return MixSlots(hash, weapon.Slots);
    }

    private static ulong MixSlots(ulong hash, Il2CppReferenceArray<Slot> slots)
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

            hash = Mix(hash, i);
            hash = Mix(hash, item.Template.Pointer);
            if (item is CompoundItem compound)
            {
                hash = Mix(MixSlots(hash, compound.Slots), EndOfPart);
            }
        }

        return hash;
    }

    private static ulong Mix(ulong hash, nint value) => (hash ^ (ulong)value) * Prime;
}
