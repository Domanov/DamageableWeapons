using System;
using DamageableWeapons.Client.Bots;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Network;
using DamageableWeapons.Client.Parts;
using DamageableWeapons.Client.Targets;
using EFT;
using EFT.Communications;
using EFT.InventoryLogic;
using UnityEngine;
using static DamageableWeapons.Client.Hits.Constants.PendingHits;

namespace DamageableWeapons.Client.Hits;

// Hits are collected during the frame and applied once per gun in LateUpdate: a shotgun blast or a grenade means one
// durability write, one log line and one network message per gun, and the per-frame cap applies to the sum.
// The machine that owns the gun applies it; a machine that decided a hit on someone else's gun sends it to the owner.
internal static class PendingHits
{
    private const int Capacity = 32;
    private const float DisabledMargin = 0.05f;

    private static readonly Pending[] Items = new Pending[Capacity];
    private static int _count;

    private struct Pending
    {
        public Player Owner;
        public Weapon Weapon;
        public Item Ammo;
        public TargetKind Kind;
        public float Loss;
        public float MaxLoss;
        public float BestLoss;
        public float Energy;
        public int Hits;
        public PartKind Part;
        public HitSource Source;
        public bool CriticalPart;
        public bool Crit;
        public bool Remote;
    }

    internal static void Add(TrackedGun target, PartKind part, HitSource source, Item ammo, in HitOutcome outcome)
    {
        if (outcome.Ignored != IgnoreReason.None)
        {
            RaidStats.NoteIgnored(outcome.Ignored);
            if (ModLog.IsOn(VerboseCategory.Hits))
            {
                ModLog.V(VerboseCategory.Hits, $"ignored {Names.Weapon(target.Weapon)} ({Names.Owner(target)}) part={part} src={source} E={outcome.Energy:F0}J reason={outcome.Ignored}");
            }

            return;
        }

        ref Pending pending = ref Slot(target);
        pending.Loss += outcome.Loss;
        pending.MaxLoss += outcome.MaxLoss;
        pending.Hits++;
        pending.CriticalPart |= part is PartKind.Barrel or PartKind.Receiver;
        if (outcome.Loss > pending.BestLoss)
        {
            pending.BestLoss = outcome.Loss;
            pending.Part = part;
            pending.Source = source;
            pending.Energy = outcome.Energy;
            pending.Ammo = ammo;
        }

        // Rolled here, on the deciding machine; the owner marks the gun, since the jam happens where the gun is fired.
        if (target.Kind == TargetKind.InHands && part == PartKind.Barrel && Settings.CritChance > 0f && outcome.Energy >= Settings.CritEnergy
            && UnityEngine.Random.value < Settings.CritChance)
        {
            pending.Crit = true;
            RaidStats.NoteCrit();
        }

        PerfCounters.Hits++;
        RaidStats.NoteHit(part, source);
    }

    internal static void AddBlast(TrackedGun target, float loss)
    {
        ref Pending pending = ref Slot(target);
        pending.Loss += loss;
        pending.MaxLoss += loss * Settings.Formula.MaxShare;
        pending.Hits++;
        if (pending.BestLoss == 0f)
        {
            pending.Part = PartKind.Receiver;
            pending.Source = HitSource.Blast;
        }

        RaidStats.NoteHit(PartKind.Receiver, HitSource.Blast);
    }

    internal static void ApplyRemote(Player owner, Weapon weapon, in HitMessage message)
    {
        Pending pending = new()
        {
            Owner = owner,
            Weapon = weapon,
            Kind = message.Kind,
            Loss = message.Loss,
            MaxLoss = message.MaxLoss,
            Energy = message.Energy,
            Hits = message.Hits,
            Part = message.Part,
            Source = message.Source,
            CriticalPart = message.CriticalPart,
            Crit = message.Crit,
            Remote = true,
        };
        Apply(ref pending);
    }

    internal static void Flush()
    {
        for (int i = 0; i < _count; i++)
        {
            try
            {
                if (NetLink.Owns(Items[i].Owner))
                {
                    Apply(ref Items[i]);
                }
                else
                {
                    Send(ref Items[i]);
                }
            }
            catch (Exception exception)
            {
                FeatureGuard.Fail(Feature.Hits, exception);
            }

            Items[i] = default;
        }

        _count = 0;
    }

    internal static void Clear()
    {
        Array.Clear(Items, 0, Capacity);
        _count = 0;
    }

    private static ref Pending Slot(TrackedGun target)
    {
        for (int i = 0; i < _count; i++)
        {
            if (Items[i].Weapon == target.Weapon)
            {
                return ref Items[i];
            }
        }

        if (_count == Capacity)
        {
            Flush();
        }

        Items[_count] = new Pending { Owner = target.Owner, Weapon = target.Weapon, Kind = target.Kind };
        return ref Items[_count++];
    }

    private static void Send(ref Pending pending)
    {
        if (NetLink.SendHit == null || pending.Loss <= 0f)
        {
            return;
        }

        NetLink.SendHit(new HitMessage
        {
            OwnerNetId = pending.Owner != null && NetLink.NetIdOf != null ? NetLink.NetIdOf(pending.Owner) : 0,
            WeaponId = pending.Weapon.Id,
            Kind = pending.Kind,
            Part = pending.Part,
            Source = pending.Source,
            Hits = pending.Hits,
            Loss = pending.Loss,
            MaxLoss = pending.MaxLoss,
            Energy = pending.Energy,
            Crit = pending.Crit,
            CriticalPart = pending.CriticalPart,
        });
        if (ModLog.IsOn(VerboseCategory.Fika))
        {
            ModLog.V(VerboseCategory.Fika, $"sent hit {pending.Kind} {Names.Weapon(pending.Weapon)} ({Names.Owner(pending.Owner)}) loss={pending.Loss:F1} n={pending.Hits}{(pending.Crit ? " crit" : string.Empty)}");
        }
    }

    private static void Apply(ref Pending pending)
    {
        RepairableComponent repairable = pending.Weapon.Repairable;
        if (repairable == null || pending.Loss <= 0f)
        {
            return;
        }

        float loss = Mathf.Min(pending.Loss, Settings.MaxLossPerFrame);
        bool capped = loss < pending.Loss;
        float maxLoss = pending.MaxLoss * (loss / pending.Loss);
        float durabilityBefore = repairable.Durability;
        float maxBefore = repairable.MaxDurability;

        bool bot = NetLink.IsBot(pending.Owner);
        float max = Mathf.Max(0f, maxBefore - maxLoss);
        float floor = bot ? max * Settings.BotDurabilityFloor : 0f;
        float durability = Mathf.Min(Mathf.Max(durabilityBefore - loss, Mathf.Min(durabilityBefore, floor)), max);
        repairable.MaxDurability = max;
        repairable.Durability = durability;
        HitWeapons.Add(pending.Weapon.Id);

        RaidStats.NoteApplied(pending.Kind, durabilityBefore - durability, maxBefore - max, capped);
        if (ModLog.IsOn(VerboseCategory.Hits))
        {
            ModLog.V(VerboseCategory.Hits,
                $"{pending.Kind} {Names.Weapon(pending.Weapon)} ({Names.Owner(pending.Owner)}) part={pending.Part} src={pending.Source} ammo={(pending.Ammo != null ? Names.Template(pending.Ammo) : "-")} E={pending.Energy:F0}J n={pending.Hits}{(capped ? " capped" : string.Empty)} → dur {durabilityBefore:F1}→{durability:F1} max {maxBefore:F1}→{max:F1} route={(pending.Remote ? "remote" : "local")}");
        }

        if (pending.Crit)
        {
            CritWeapons.Mark(pending.Weapon.Id);
            if (ModLog.IsOn(VerboseCategory.Bots))
            {
                ModLog.V(VerboseCategory.Bots, $"barrel crit: next shot from {Names.Weapon(pending.Weapon)} ({Names.Owner(pending.Owner)}) jams, E={pending.Energy:F0}J");
            }
        }

        if (bot && pending.Kind == TargetKind.InHands && pending.CriticalPart && durability <= floor + DisabledMargin)
        {
            BotSwitch.Disable(pending.Owner, pending.Weapon);
        }

        if (pending.Owner != null && pending.Owner.IsYourPlayer && Settings.HitNotification)
        {
            NotificationManager.DisplayMessageNotification(string.Format(LabelWeaponHit, Names.Template(pending.Weapon), durabilityBefore - durability),
                ENotificationDurationType.Default, ENotificationIconType.Alert, null);
        }

        if (NetLink.Active && NetLink.SendState != null)
        {
            NetLink.SendState(new StateMessage
            {
                OwnerNetId = pending.Owner != null && NetLink.NetIdOf != null ? NetLink.NetIdOf(pending.Owner) : 0,
                WeaponId = pending.Weapon.Id,
                Durability = durability,
                MaxDurability = max,
            });
            if (ModLog.IsOn(VerboseCategory.Fika))
            {
                ModLog.V(VerboseCategory.Fika, $"sent state {Names.Weapon(pending.Weapon)} ({Names.Owner(pending.Owner)}): dur {durability:F1} max {max:F1}");
            }
        }
    }
}
