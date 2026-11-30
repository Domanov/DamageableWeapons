using System;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Hits;
using DamageableWeapons.Client.Network;
using DamageableWeapons.Client.Parts;
using DamageableWeapons.Client.Targets;
using EFT;
using Fika.Core.Main.Components;
using Fika.Core.Main.Players;
using Fika.Core.Modding;
using Fika.Core.Modding.Events;
using Fika.Core.Networking;
using Fika.Core.Networking.LiteNetLib;
using UnityEngine;

namespace DamageableWeapons.Fika;

// Not a BepInEx plugin: DamageableWeapons.Client loads this DLL only when Fika is installed (FikaBridgeLoader).
// It fills in NetLink, so the core mod knows who owns which gun, and carries its two messages:
//   - WeaponHitPacket: a hit decided on one machine for a gun another machine owns;
//   - WeaponStatePacket: a gun's durability after its owner applied a hit, copied onto every other machine's item.
// Both are broadcast (a client's broadcast goes through the host to everyone); each machine applies only what concerns it.
public static class Bridge
{
    private const DeliveryMethod Reliable = DeliveryMethod.ReliableOrdered;

    private static IFikaNetworkManager _manager;
    private static bool _versionWarned;

    // Called by DamageableWeapons.Client through reflection.
    public static void Start(GameObject host)
    {
        NetLink.IsObservedBot = player => player is FikaPlayer fikaPlayer && fikaPlayer.IsObservedAI;
        NetLink.NetIdOf = player => player is FikaPlayer fikaPlayer ? fikaPlayer.NetId : 0;
        NetLink.PlayerByNetId = FindPlayer;
        NetLink.SendHit = SendHit;
        NetLink.SendState = SendState;
        FikaEventDispatcher.SubscribeEvent<FikaNetworkManagerCreatedEvent>(OnManagerCreated);
        FikaEventDispatcher.SubscribeEvent<FikaNetworkManagerDestroyedEvent>(OnManagerDestroyed);
        ModLog.Info($"Fika bridge {WeaponHitPacket.Protocol}.{WeaponStatePacket.Protocol} ready");
    }

    private static void OnManagerCreated(FikaNetworkManagerCreatedEvent e)
    {
        _manager = e.Manager;
        _manager.RegisterPacket<WeaponHitPacket>(OnHit);
        _manager.RegisterPacket<WeaponStatePacket>(OnState);
        NetLink.IsServer = _manager is FikaServer;
        NetLink.Active = true;
        ModLog.Info($"Fika: weapon hits synced as {(NetLink.IsServer ? "host" : "client")}");
    }

    private static void OnManagerDestroyed(FikaNetworkManagerDestroyedEvent e)
    {
        if (ReferenceEquals(e.Manager, _manager))
        {
            _manager = null;
            NetLink.Reset();
        }
    }

    private static Player FindPlayer(int netId) =>
        CoopHandler.TryGetCoopHandler(out CoopHandler handler) && handler.Players.TryGetValue(netId, out FikaPlayer player) ? player : null;

    private static void SendHit(HitMessage message)
    {
        if (_manager == null)
        {
            return;
        }

        WeaponHitPacket packet = new()
        {
            OwnerNetId = message.OwnerNetId,
            WeaponId = message.WeaponId,
            Kind = (byte)message.Kind,
            Part = (byte)message.Part,
            Source = (byte)message.Source,
            Hits = (byte)Math.Min(message.Hits, byte.MaxValue),
            Crit = message.Crit,
            CriticalPart = message.CriticalPart,
            Loss = message.Loss,
            MaxLoss = message.MaxLoss,
            Energy = message.Energy,
        };
        _manager.SendData(ref packet, Reliable, true);
    }

    private static void SendState(StateMessage message)
    {
        if (_manager == null)
        {
            return;
        }

        WeaponStatePacket packet = new()
        {
            OwnerNetId = message.OwnerNetId, WeaponId = message.WeaponId, Durability = message.Durability, MaxDurability = message.MaxDurability,
        };
        _manager.SendData(ref packet, Reliable, true);
    }

    private static void OnHit(WeaponHitPacket packet)
    {
        if (!Accept(packet.Valid, packet.Version, WeaponHitPacket.Protocol))
        {
            return;
        }

        RemoteHits.OnHit(new HitMessage
        {
            OwnerNetId = packet.OwnerNetId,
            WeaponId = packet.WeaponId,
            Kind = (TargetKind)packet.Kind,
            Part = (PartKind)packet.Part,
            Source = (HitSource)packet.Source,
            Hits = packet.Hits,
            Crit = packet.Crit,
            CriticalPart = packet.CriticalPart,
            Loss = packet.Loss,
            MaxLoss = packet.MaxLoss,
            Energy = packet.Energy,
        });
    }

    private static void OnState(WeaponStatePacket packet)
    {
        if (Accept(packet.Valid, packet.Version, WeaponStatePacket.Protocol))
        {
            RemoteHits.OnState(new StateMessage
            {
                OwnerNetId = packet.OwnerNetId, WeaponId = packet.WeaponId, Durability = packet.Durability, MaxDurability = packet.MaxDurability,
            });
        }
    }

    private static bool Accept(bool valid, byte version, byte protocol)
    {
        if (valid)
        {
            return true;
        }

        if (version != protocol && !_versionWarned)
        {
            _versionWarned = true;
            ModLog.Warn($"Fika: another player runs a different {Client.Plugin.Name} version (protocol {version}, ours {protocol}); their weapon hits are ignored");
        }

        return false;
    }
}
