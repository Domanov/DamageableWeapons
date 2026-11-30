using EFT.Ballistics;
using EFT.InventoryLogic;
using UnityEngine;

namespace DamageableWeapons.Client.Hits;

// A projectile crossing a gun touches it over one or two simulation steps; count it once. Only shots that actually hit
// a gun are recorded, so nothing is tracked for the bullets that miss. Shots are pooled and reused, so the entry also
// keys on the fire index, fragment index and seed of the shot it was recorded for.
internal static class HitDedup
{
    private const int Size = 64;
    private const float Lifetime = 2f;

    private static readonly Entry[] Entries = new Entry[Size];
    private static int _next;

    private struct Entry
    {
        public Shot Shot;
        public Weapon Weapon;
        public int FireIndex;
        public int FragmentIndex;
        public int Seed;
        public float Time;
    }

    internal static bool Seen(Shot shot, Weapon weapon)
    {
        float now = Time.time;
        for (int i = 0; i < Size; i++)
        {
            ref Entry entry = ref Entries[i];
            if (entry.Shot == shot && entry.Weapon == weapon && now - entry.Time < Lifetime && entry.FireIndex == shot.FireIndex
                && entry.FragmentIndex == shot.FragmentIndex && entry.Seed == shot.RandomSeed)
            {
                return true;
            }
        }

        return false;
    }

    internal static void Remember(Shot shot, Weapon weapon)
    {
        Entries[_next] = new Entry
        {
            Shot = shot,
            Weapon = weapon,
            FireIndex = shot.FireIndex,
            FragmentIndex = shot.FragmentIndex,
            Seed = shot.RandomSeed,
            Time = Time.time,
        };
        _next = (_next + 1) % Size;
    }

    internal static void Clear()
    {
        System.Array.Clear(Entries, 0, Size);
        _next = 0;
    }
}
