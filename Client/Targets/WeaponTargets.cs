using System;
using System.Collections.Generic;
using Comfort.Common;
using DamageableWeapons.Client.Bots;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Parts;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace DamageableWeapons.Client.Targets;

// Every tracked gun. Dynamic targets (guns carried by living players, loot and corpses that are still moving) are
// placed at most once per frame, and only while something is asking for them (bullets, blasts, the box drawer) or did
// in the last few seconds, so a quiet raid reads no transforms. Guns that lie still live in StaticGrid, placed once.
internal static class WeaponTargets
{
    private const int HashCheckInterval = 30;
    private const int SweepInterval = 600;
    private const int ScanBudget = 32;
    private const float ScanPauseSeconds = 1f;
    private const float CorpseSettleSeconds = 6f;
    private const float CorpseSlungDelay = 1f;
    private const float StaticCheckInterval = 2f;
    private const int MaxBuildsPerFrame = 3;
    private const int SlungCheckInterval = 30;
    private const float ActiveSeconds = 3f;

    private static readonly EquipmentSlot[] CarrySlots = { EquipmentSlot.FirstPrimaryWeapon, EquipmentSlot.SecondPrimaryWeapon, EquipmentSlot.Holster };

    internal static readonly List<TrackedGun> Dynamic = new();
    internal static Vector3 DynamicMin;
    internal static Vector3 DynamicMax;

    private static readonly Dictionary<Player, PlayerState> Players = new();
    private static readonly List<TrackedGun> Settling = new();
    private static readonly Dictionary<LootItem, TrackedGun> GroundByLoot = new();
    private static readonly List<PendingCorpse> PendingCorpses = new();
    private static readonly List<Player> Stale = new();
    private static readonly List<TrackedGun> Dead = new();
    private static int _frame = -1;
    private static int _demandFrame = -1;
    private static float _demandTime = float.MinValue;
    private static int _buildsThisFrame;
    private static int _lastSweep;
    private static int _scanCursor;
    private static float _nextScan;
    private static float _nextStaticCheck;

    private sealed class PlayerState
    {
        public readonly TrackedGun Hands = new() { Kind = TargetKind.InHands };
        public readonly TrackedGun[] Slung = { new() { Kind = TargetKind.Slung }, new() { Kind = TargetKind.Slung }, new() { Kind = TargetKind.Slung } };
        public int SeenFrame;
        public int SlungCheckFrame = int.MinValue;
        public Weapon LastInHands;
    }

    private struct PendingCorpse
    {
        public Corpse Corpse;
        public PlayerBody Body;
        public float At;
    }

    // Bullets are simulated in Update, but a carried gun only reaches the pose you see in Player.LateUpdate (VisualPass:
    // procedural weapon animation and IK). The pose is therefore snapshotted after LateUpdate (Snapshot, from
    // Application.onBeforeRender) and the next frame's bullets test against it; the Update-time pose is off by
    // centimetres to decimetres, enough to miss a barrel. A refresh here only happens when no snapshot was taken.
    internal static void EnsureFresh()
    {
        int frame = Time.frameCount;
        if (frame != _demandFrame)
        {
            _demandFrame = frame;
            _demandTime = Time.time;
        }

        if (frame == _frame || frame - 1 == _frame)
        {
            return;
        }

        Refresh(frame);
    }

    // Places the guns once at raid start and keeps snapshots running for the next seconds, so the guns in hands are modelled
    // a few per frame before anyone shoots.
    internal static void Prewarm()
    {
        _demandTime = Time.time;
        Refresh(Time.frameCount);
    }

    // Skipped while nobody shot for a few seconds; the first bullet after a quiet spell refreshes in Update instead.
    internal static void Snapshot()
    {
        if (Time.time - _demandTime <= ActiveSeconds)
        {
            Refresh(Time.frameCount);
        }
    }

    private static void Refresh(int frame)
    {
        _frame = frame;
        _buildsThisFrame = 0;
        Dynamic.Clear();
        DynamicMin = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
        DynamicMax = new Vector3(float.MinValue, float.MinValue, float.MinValue);
        if (FeatureGuard.IsOff(Feature.Targets))
        {
            return;
        }

        try
        {
            RefreshPlayers(frame);
            RefreshSettling();
        }
        catch (Exception exception)
        {
            Dynamic.Clear();
            FeatureGuard.Fail(Feature.Targets, exception);
        }
    }

    // Called every frame during a raid: finds new ground guns a slice at a time and retires gone or settled targets.
    internal static void Tick()
    {
        if (!Settings.WorldGuns || FeatureGuard.IsOff(Feature.Targets))
        {
            return;
        }

        try
        {
            if (Time.time >= _nextScan)
            {
                ScanLoot();
            }

            RegisterPendingCorpses();
            if (Time.time >= _nextStaticCheck)
            {
                _nextStaticCheck = Time.time + StaticCheckInterval;
                CheckStatic();
            }
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Targets, exception);
        }
    }

    internal static void AddCorpse(Corpse corpse, Item itemInHands, ContainerCollectionView view, PlayerBody body)
    {
        if (!Settings.WorldGuns)
        {
            return;
        }

        if (itemInHands is Weapon weapon && view != null && view.GameObject != null)
        {
            TrackedGun target = new() { Kind = TargetKind.Corpse, Corpse = corpse };
            target.ResetLazy(weapon, view.GameObject.transform, view);
            AddSettling(target, CorpseSettleSeconds);
        }

        if (body != null)
        {
            PendingCorpses.Add(new PendingCorpse { Corpse = corpse, Body = body, At = Time.time + CorpseSlungDelay });
        }
    }

    internal static void Remove(TrackedGun target)
    {
        target.Dead = true;
        StaticGrid.Remove(target);
        if (target.Loot != null)
        {
            GroundByLoot.Remove(target.Loot);
        }
    }

    internal static void Clear()
    {
        Players.Clear();
        _demandFrame = -1;
        _demandTime = float.MinValue;
        Settling.Clear();
        GroundByLoot.Clear();
        PendingCorpses.Clear();
        Dynamic.Clear();
        StaticGrid.Clear();
        _frame = -1;
        _scanCursor = 0;
        _nextScan = 0f;
        _nextStaticCheck = 0f;
    }

    private static void RefreshPlayers(int frame)
    {
        GameWorld world = Singleton<GameWorld>.Instance;
        if (world == null)
        {
            return;
        }

        Il2CppSystem.Collections.Generic.List<Player> players = world.AllAlivePlayersList;
        for (int i = 0; i < players.Count; i++)
        {
            Player player = players[i];
            if (player == null)
            {
                continue;
            }

            if (!Players.TryGetValue(player, out PlayerState state))
            {
                state = new PlayerState();
                Players[player] = state;
            }

            state.SeenFrame = frame;
            Weapon inHands = RefreshHands(player, state.Hands, frame);
            if (inHands != state.LastInHands || frame - state.SlungCheckFrame >= SlungCheckInterval)
            {
                state.LastInHands = inHands;
                state.SlungCheckFrame = frame;
                ScanSlung(player, state, inHands);
            }

            PlaceSlung(state, inHands);
        }

        if (frame - _lastSweep >= SweepInterval)
        {
            _lastSweep = frame;
            SweepPlayers(frame);
        }
    }

    private static Weapon RefreshHands(Player player, TrackedGun target, int frame)
    {
        if (player.HandsController is not Player.FirearmController controller)
        {
            return null;
        }

        ContainerCollectionView view = controller.CCV;
        Weapon weapon = controller.Item;
        if (view == null || weapon == null || view.GameObject == null)
        {
            return null;
        }

        target.Owner = player;
        if (target.View != view || target.Weapon != weapon)
        {
            target.Reset(weapon, view.GameObject.transform, view, controller.Fireport?.Original);
            target.HashFrame = frame;
        }
        else if (frame - target.HashFrame >= HashCheckInterval)
        {
            target.HashFrame = frame;
            if (target.ModelTried && BuildHash.Of(weapon) != target.Hash)
            {
                target.Reset(weapon, view.GameObject.transform, view, controller.Fireport?.Original);
            }
        }

        if (DisabledWeapons.Any && player.IsAI && DisabledWeapons.Contains(weapon.Id))
        {
            BotSwitch.Retry(player);
        }

        // Guns in hands are what gets shot at most, so they're built ahead of any bullet, but a few per frame: at raid
        // start every bot draws its gun in the same frame.
        if (!target.ModelTried && _buildsThisFrame++ >= MaxBuildsPerFrame)
        {
            return weapon;
        }

        if (target.EnsureModel())
        {
            AddDynamic(target);
        }

        return weapon;
    }

    // What hangs on the back changes rarely, so the slots are read every SlungCheckInterval frames (and whenever the gun
    // in hands changes); in between only the positions are updated.
    private static void ScanSlung(Player player, PlayerState state, Weapon inHands)
    {
        PlayerBody body = player.PlayerBody;
        if (body?.SlotViews == null)
        {
            return;
        }

        for (int i = 0; i < CarrySlots.Length; i++)
        {
            TrackedGun target = state.Slung[i];
            if (!body.SlotViews.TryGetByKey(CarrySlots[i], out PlayerBody.SlotView slotView) || !TryCarried(slotView, inHands, out Weapon weapon, out Transform root))
            {
                target.Weapon = null;
                continue;
            }

            target.Owner = player;
            if (target.Weapon != weapon || target.Root != root)
            {
                target.BodySlot = slotView;
                target.ResetLazy(weapon, root);
            }
        }
    }

    private static void PlaceSlung(PlayerState state, Weapon inHands)
    {
        foreach (TrackedGun target in state.Slung)
        {
            if (target.Weapon != null && target.Weapon != inHands && target.Root != null)
            {
                target.Place();
                AddDynamicPlaced(target);
            }
        }
    }

    private static bool TryCarried(PlayerBody.SlotView slotView, Weapon inHands, out Weapon weapon, out Transform root)
    {
        weapon = slotView?.ContainedItem.Value as Weapon;
        GameObject model = slotView?._model;
        root = model != null ? model.transform : null;
        return weapon != null && weapon != inHands && model != null && model.activeInHierarchy;
    }

    private static void RefreshSettling()
    {
        for (int i = Settling.Count - 1; i >= 0; i--)
        {
            TrackedGun target = Settling[i];
            if (target.Dead || !target.IsValid())
            {
                RemoveSettling(i);
                Remove(target);
                continue;
            }

            target.Place();
            AddDynamicPlaced(target);
        }
    }

    private static void AddDynamic(TrackedGun target)
    {
        target.Place();
        AddDynamicPlaced(target);
    }

    private static void AddDynamicPlaced(TrackedGun target)
    {
        Dynamic.Add(target);
        Vector3 extent = new(target.Radius, target.Radius, target.Radius);
        DynamicMin = Vector3.Min(DynamicMin, target.Center - extent);
        DynamicMax = Vector3.Max(DynamicMax, target.Center + extent);
    }

    private static void AddSettling(TrackedGun target, float settleSeconds)
    {
        target.SettleAt = Time.time + settleSeconds;
        target.Settling = true;
        Settling.Add(target);
    }

    private static void RemoveSettling(int index)
    {
        Settling[index].Settling = false;
        Settling.RemoveAt(index);
    }

    private static void ScanLoot()
    {
        GameWorld world = Singleton<GameWorld>.Instance;
        Il2CppSystem.Collections.Generic.List<IKillable> loot = world?.LootList;
        if (loot == null || loot.Count == 0)
        {
            return;
        }

        // A full pass over the loot list, a slice per frame, then a pause: guns are dropped rarely, and without the pause a
        // short list would be rescanned every frame.
        for (int n = 0; n < ScanBudget; n++)
        {
            if (_scanCursor >= loot.Count)
            {
                _scanCursor = 0;
                _nextScan = Time.time + ScanPauseSeconds;
                return;
            }

            if (loot[_scanCursor++] is LootItem item && item is not Corpse && item.Item is Weapon weapon && !GroundByLoot.ContainsKey(item))
            {
                TrackedGun target = new() { Kind = TargetKind.Ground, Loot = item };
                target.ResetLazy(weapon, item.transform);
                GroundByLoot[item] = target;
                AddSettling(target, 0f);
            }
        }
    }

    private static void RegisterPendingCorpses()
    {
        for (int i = PendingCorpses.Count - 1; i >= 0; i--)
        {
            PendingCorpse pending = PendingCorpses[i];
            if (Time.time < pending.At)
            {
                continue;
            }

            PendingCorpses.RemoveAt(i);
            if (pending.Corpse == null || pending.Body?.SlotViews == null)
            {
                continue;
            }

            Item inHands = pending.Corpse.ItemInHands.Value;
            foreach (EquipmentSlot slot in CarrySlots)
            {
                if (pending.Body.SlotViews.TryGetByKey(slot, out PlayerBody.SlotView slotView) && TryCarried(slotView, inHands as Weapon, out Weapon weapon, out Transform root))
                {
                    TrackedGun target = new() { Kind = TargetKind.Corpse, Corpse = pending.Corpse, BodySlot = slotView };
                    target.ResetLazy(weapon, root);
                    AddSettling(target, CorpseSettleSeconds - CorpseSlungDelay);
                }
            }
        }
    }

    // Settled targets move to the grid; static ones that were picked up, moved or destroyed leave it.
    private static void CheckStatic()
    {
        for (int i = Settling.Count - 1; i >= 0; i--)
        {
            TrackedGun target = Settling[i];
            if (target.Dead || !target.IsValid())
            {
                RemoveSettling(i);
                Remove(target);
                continue;
            }

            if (Time.time < target.SettleAt || (target.Loot != null && target.Loot.IsPhysicsOn))
            {
                continue;
            }

            RemoveSettling(i);
            target.Place();
            StaticGrid.Insert(target);
        }

        foreach (TrackedGun target in StaticGrid.All)
        {
            if (!target.IsValid())
            {
                Dead.Add(target);
            }
            else if (target.Loot != null && target.Loot.IsPhysicsOn)
            {
                Dead.Add(target);
                AddSettling(target, 0f);
            }
        }

        foreach (TrackedGun target in Dead)
        {
            StaticGrid.Remove(target);
            if (!target.Settling)
            {
                Remove(target);
                if (ModLog.IsOn(VerboseCategory.Targets))
                {
                    ModLog.V(VerboseCategory.Targets, $"{target.Kind} -{Names.Weapon(target.Weapon)} gone");
                }
            }
        }

        Dead.Clear();
    }

    // Players that died or despawned stop showing up in AllAlivePlayersList; drop their state so it doesn't keep them alive.
    private static void SweepPlayers(int frame)
    {
        foreach (KeyValuePair<Player, PlayerState> pair in Players)
        {
            if (frame - pair.Value.SeenFrame >= SweepInterval)
            {
                Stale.Add(pair.Key);
            }
        }

        foreach (Player player in Stale)
        {
            Players.Remove(player);
        }

        Stale.Clear();
    }
}
