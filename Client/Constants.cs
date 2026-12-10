namespace DamageableWeapons.Client;

internal static class Constants
{
    internal static class Plugin
    {
        internal const string GuidSptCore = "com.SPT.core";
        internal const string GuidFika = "com.fika.core";
        internal const string GuidHollywoodFx = "com.janky.hollywoodfx";

        internal const string PatchShotCollision = "Shot.CheckCollision";
        internal const string PatchMalfunctionGate = "FireOperationBase.ProcessInventoryOperationsForSingleshotWithMalf";
        internal const string PatchGameStarted = "GameWorld.OnGameStarted";
        internal const string PatchGameWorldDispose = "GameWorld.Dispose";
        internal const string PatchGameWorldDestroy = "GameWorld.OnDestroy";
        internal const string PatchCorpseInit = "Corpse.Init";
        internal const string PatchExplosion = "ExplosionSharedMethods.Explosion";
        internal const string PatchChangeToMain = "BotWeaponSelector.ChangeToMain";
        internal const string PatchTryChangeToMain = "BotWeaponSelector.TryChangeToMain";
    }

    internal static class Settings
    {
        internal const string ConfigSectionGeneral = "1. General";
        internal const string ConfigKeyEnabled = "Enabled";
        internal const string ConfigDescriptionEnabled = "Guns hit by bullets or grenade fragments lose durability.";
        internal const string ConfigKeyAffectMainPlayer = "Affect your weapons";
        internal const string ConfigDescriptionAffectMainPlayer = "Your own guns can be damaged too. Off: only bots' and other players' guns are.";
        internal const string ConfigKeyWorldGuns = "Guns on the ground and on bodies";
        internal const string ConfigDescriptionWorldGuns = "Guns lying on the ground or on dead bodies can be damaged too.";
        internal const string ConfigKeyImpactEffects = "Impact effects";
        internal const string ConfigDescriptionImpactEffects = "Play an impact sound and show sparks where a bullet or fragment hits a gun.";
        internal const string ConfigKeySparks = "Sparks on metal parts";
        internal const string ConfigDescriptionSparks =
            "Show sparks when a metal part of a gun is hit. Needs Impact effects on. Not shown on your own gun in first person.";
        internal const string ConfigKeySparkMaterial = "Spark particles from";
        internal const string ConfigDescriptionSparkMaterial =
            "Which of the game's impact effects the sparks are borrowed from. If it has no particles, the first metal "
            + "effect that does is used (the log says which).";
        internal const string ConfigKeyHitNotification = "Notify when your gun is hit";
        internal const string ConfigDescriptionHitNotification =
            "Show how much durability your gun lost when it is hit, in your hands or on your back.";

        internal const string ConfigSectionFormula = "2. Formula";
        internal const string ConfigKeyBaseLoss = "Base loss";
        internal const string ConfigDescriptionBaseLoss =
            "Overall damage. Durability one 7.62x39 PS hit takes off before the part multiplier, so a receiver hit (x2) "
            + "costs twice this. Bigger calibers do more, pistol rounds and fragments less, and each hit varies randomly.";
        internal const string ConfigKeyEnergyRef = "Reference energy (J)";
        internal const string ConfigDescriptionEnergyRef = "Impact energy that counts as one reference hit. 2000 J is roughly 7.62x39 PS at the muzzle.";
        internal const string ConfigKeyEnergyExponent = "Energy exponent";
        internal const string ConfigDescriptionEnergyExponent =
            "How strongly energy scales the loss. 1 = linear; lower values flatten the gap between small and big calibers.";
        internal const string ConfigKeyPenetrationRef = "Reference penetration";
        internal const string ConfigDescriptionPenetrationRef =
            "Penetration that counts as neutral. Higher-penetration ammo does more (up to 1.5x), lower does less (down to 0.5x).";
        internal const string ConfigKeyGrazeFactor = "Grazing hit factor";
        internal const string ConfigDescriptionGrazeFactor = "Loss multiplier for a hit that only grazes a part. Square hits always count fully.";
        internal const string ConfigKeySpread = "Random spread";
        internal const string ConfigDescriptionSpread = "Each hit is randomly scaled within plus/minus this fraction.";
        internal const string ConfigKeyIgnoreChance = "Glancing blow chance";
        internal const string ConfigDescriptionIgnoreChance = "Chance that a hit does no damage at all.";
        internal const string ConfigKeyMinEnergy = "Minimum energy (J)";
        internal const string ConfigDescriptionMinEnergy = "Hits below this energy are ignored (spent fragments, buckshot at range).";
        internal const string ConfigKeyMaxShare = "Max durability share";
        internal const string ConfigDescriptionMaxShare =
            "Part of each loss that also comes off max durability, so repairs can't fully undo hit damage. 0 = repairs restore everything.";
        internal const string ConfigKeyMaxLossPerFrame = "Max loss per frame";
        internal const string ConfigDescriptionMaxLossPerFrame =
            "Cap on the durability one gun can lose in a single frame (a shotgun blast or a grenade), so it can't be wiped out in one tick.";

        internal const string ConfigKeyFragmentEnergy = "Fragment energy per damage point (J)";
        internal const string ConfigDescriptionFragmentEnergy =
            "Grenade fragments have a token mass and speed in the game and are made lethal by their damage value; a fragment counts as "
            + "damage x this many joules. 15 makes an RGD-5 fragment (damage 55) about 825 J.";
        internal const string ConfigKeyCritEnergy = "Barrel crit energy (J)";
        internal const string ConfigDescriptionCritEnergy =
            "How strong a barrel hit must be to be able to jam the gun. 1000 J: most rifle rounds, not pistol rounds or fragments.";
        internal const string ConfigKeyCritChance = "Barrel crit chance";
        internal const string ConfigDescriptionCritChance = "Chance that a strong hit on the barrel of a gun someone is holding jams it. 0 = never.";
        internal const string ConfigKeyBlastLoss = "Blast loss";
        internal const string ConfigDescriptionBlastLoss =
            "Durability guns lose from an explosion's blast, less the farther they are. Fragments are counted separately. 0 = off.";

        internal const string ConfigSectionParts = "3. Parts";
        internal const string ConfigKeyBarrel = "Barrel and muzzle";
        internal const string ConfigDescriptionBarrel = "Damage multiplier for hits on the barrel, gas block and muzzle device.";
        internal const string ConfigKeyReceiver = "Receiver and slide";
        internal const string ConfigDescriptionReceiver = "Damage multiplier for hits on the receiver, pistol slide or the gun's body.";
        internal const string ConfigKeyHandguard = "Handguard";
        internal const string ConfigDescriptionHandguard = "Damage multiplier for hits on the handguard.";
        internal const string ConfigKeyMagazine = "Magazine";
        internal const string ConfigDescriptionMagazine = "Damage multiplier for hits on the magazine.";
        internal const string ConfigKeyStock = "Stock and grip";
        internal const string ConfigDescriptionStock = "Damage multiplier for hits on the stock and pistol grip.";
        internal const string ConfigKeyAttachments = "Attachments";
        internal const string ConfigDescriptionAttachments =
            "Damage multiplier for hits on sights, mounts, lights, foregrips and bipods. These parts have no durability of "
            + "their own, so 0 (the default) makes such hits harmless.";

        internal const string ConfigKeyGunArmor = "Guns catch bullets";
        internal const string ConfigDescriptionGunArmor =
            "Can a gun in the way stop a bullet? StopAndSlow: weak rounds (most pistol rounds, buckshot, fragments) stop in "
            + "the barrel or receiver, stronger ones go through slowed. SlowOnly: everything goes through slowed. "
            + "Off: bullets pass as if the gun weren't there.";
        internal const string ConfigKeyGunArmorStrength = "Gun armor strength";
        internal const string ConfigDescriptionGunArmorStrength = "How much gun parts resist bullets. 1 = normal, 0 = not at all, 2 = twice as much.";
        internal const string ConfigKeySlung = "Carried on the back";
        internal const string ConfigDescriptionSlung = "Damage multiplier for guns on the back or in the holster; the body partly shields them.";
        internal const string ConfigKeyGround = "On the ground or a body";
        internal const string ConfigDescriptionGround = "Damage multiplier for guns on the ground or on dead bodies.";

        internal const string ConfigSectionBots = "4. Bots";
        internal const string ConfigKeyBotMalfunctions = "Damaged guns can jam";
        internal const string ConfigDescriptionBotMalfunctions =
            "Bot guns damaged by this mod can jam. Bots normally never get malfunctions; this only applies to guns that were hit.";
        internal const string ConfigKeyBotFloor = "Bot durability floor (%)";
        internal const string ConfigDescriptionBotFloor =
            "Bot guns never drop below this share of their max durability, so bots don't jam on every shot.";

        internal const string ConfigKeyBotSwitch = "Switch away from a shot-out gun";
        internal const string ConfigDescriptionBotSwitch =
            "A bot whose gun is shot out (barrel or receiver at the floor) switches to its other gun, pistol or knife and "
            + "won't take the broken gun back.";

        internal const string ConfigSectionDebug = "5. Debug";
        internal const string ConfigKeyDrawBoxes = "Draw part boxes";
        internal const string ConfigDescriptionDrawBoxes = "Draw the hit boxes of every tracked gun, coloured by part.";
        internal const string ConfigKeyDumpKey = "Dump weapon layout key";
        internal const string ConfigDescriptionDumpKey = "Logs the parts, classes and box sizes of the gun in your hands.";
        internal const string ConfigKeyVerbose = "Verbose logging";
        internal const string ConfigDescriptionVerbose = "Log every decision of the selected categories. Off: only load, raid start/end, warnings and errors.";
        internal const string ConfigKeyVerboseCategories = "Verbose categories";
        internal const string ConfigDescriptionVerboseCategories = "Which categories verbose logging covers.";
        internal const string ConfigKeyPerfCounters = "Performance counters";
        internal const string ConfigDescriptionPerfCounters = "Time the mod's per-frame work (hit check, gun placement, loot scan, bot switching), show an overlay and log a summary once a minute.";
    }
}
