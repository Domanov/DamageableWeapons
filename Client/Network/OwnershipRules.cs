namespace DamageableWeapons.Client.Network;

// The rules behind NetLink as plain functions, so they can be tested without game objects.
internal static class OwnershipRules
{
    internal static bool Owns(bool active, bool isServer, bool hasOwner, bool ownerIsYou, bool ownerIsBot) =>
        !active || (hasOwner ? ownerIsYou || (isServer && ownerIsBot) : isServer);

    internal static bool Decides(bool active, bool humanBullet, bool shooterIsYou, bool ownsTarget) =>
        !active || (humanBullet ? shooterIsYou : ownsTarget);
}
