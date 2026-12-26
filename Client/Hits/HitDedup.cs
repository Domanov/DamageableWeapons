using System;
using EFT.Ballistics;
using EFT.InventoryLogic;
using UnityEngine;

namespace DamageableWeapons.Client.Hits;

// A projectile crossing a gun touches it over one or two simulation steps; count it once. Only shots that actually hit
// a gun are recorded, so nothing is tracked for the bullets that miss. Shots are pooled and reused, so the entry also
// keys on the fire index, fragment index and seed of the shot it was recorded for. Shot and gun are compared by address.
internal static class HitDedup
{
    private const int Size = 64;
    private const float Lifetime = 2f;

    private static readonly Entry[] Entries = new Entry[Size];
    private static int _next;

    private struct Entry
    {
        public IntPtr Shot;
        public IntPtr Weapon;
        public int FireIndex;
        public int FragmentIndex;
        public int Seed;
        public float Time;
    }

    internal static bool Seen(Shot shot, Weapon weapon)
    {
        float now = Time.time;
        int fireIndex = shot.FireIndex;
        int fragmentIndex = shot.FragmentIndex;
        int seed = shot.RandomSeed;
        for (int i = 0; i < Size; i++)
        {
            ref Entry entry = ref Entries[i];
            if (entry.Shot == shot.Pointer && entry.Weapon == weapon.Pointer && now - entry.Time < Lifetime && entry.FireIndex == fireIndex
                && entry.FragmentIndex == fragmentIndex && entry.Seed == seed)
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
            Shot = shot.Pointer,
            Weapon = weapon.Pointer,
            FireIndex = shot.FireIndex,
            FragmentIndex = shot.FragmentIndex,
            Seed = shot.RandomSeed,
            Time = Time.time,
        };
        _next = (_next + 1) % Size;
    }

    internal static void Clear()
    {
        Array.Clear(Entries, 0, Size);
        _next = 0;
    }
}
