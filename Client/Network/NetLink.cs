using System;
using DamageableWeapons.Client.Hits;
using DamageableWeapons.Client.Parts;
using DamageableWeapons.Client.Targets;
using EFT;
using EFT.Ballistics;

namespace DamageableWeapons.Client.Network;

// Hit, already rolled by the machine that decided it, for the machine that owns the gun.
internal struct HitMessage
{
    public int OwnerNetId;
    public string WeaponId;
    public TargetKind Kind;
    public PartKind Part;
    public HitSource Source;
    public int Hits;
    public float Loss;
    public float MaxLoss;
    public float Energy;
    public bool Crit;
    public bool CriticalPart;
}

// A gun's durability after its owner applied a hit; every other machine copies it onto its copy of the item.
internal struct StateMessage
{
    public int OwnerNetId;
    public string WeaponId;
    public float Durability;
    public float MaxDurability;
}

// The link to DamageableWeapons.Fika.dll, which fills in the delegates when Fika is installed. Without Fika (or outside
// a Fika raid) Active is false and every rule below reduces to single player: this machine decides and owns everything.
//
// Who decides a hit (mirrors how Fika decides body damage):
//   - a bullet from a human: the shooter's machine;
//   - a bullet from a bot, grenade fragments, blasts: the machine that owns the gun (every machine simulates those).
// Who owns a gun: a human's guns (hands, back) their own client; bots', ground and corpse guns the host.
// Effects and guns catching bullets run on every machine: they follow the bullets each machine simulates.
internal static class NetLink
{
    internal static bool BridgeLoaded;
    internal static bool Active;
    internal static bool IsServer;
    internal static Func<Player, bool> IsObservedBot;
    internal static Func<Player, int> NetIdOf;
    internal static Func<int, Player> PlayerByNetId;
    internal static Action<HitMessage> SendHit;
    internal static Action<StateMessage> SendState;

    internal static bool IsBot(Player player) => player != null && (player.IsAI || (IsObservedBot != null && IsObservedBot(player)));

    internal static bool Owns(Player owner) =>
        OwnsRule(Active, IsServer, owner != null, owner != null && owner.IsYourPlayer, IsBot(owner));

    internal static bool Decides(Shot shot, HitSource source, Player targetOwner)
    {
        if (!Active)
        {
            return true;
        }

        Player shooter = source == HitSource.Bullet ? shot.Player?.iPlayer as Player : null;
        bool humanBullet = shooter != null && !IsBot(shooter);
        return DecidesRule(true, humanBullet, humanBullet && shooter.IsYourPlayer, Owns(targetOwner));
    }

    // The rules as plain functions, so they can be tested without game objects.
    internal static bool OwnsRule(bool active, bool isServer, bool hasOwner, bool ownerIsYou, bool ownerIsBot) =>
        !active || (hasOwner ? ownerIsYou || (isServer && ownerIsBot) : isServer);

    internal static bool DecidesRule(bool active, bool humanBullet, bool shooterIsYou, bool ownsTarget) =>
        !active || (humanBullet ? shooterIsYou : ownsTarget);

    internal static void Reset()
    {
        Active = false;
        IsServer = false;
    }
}
