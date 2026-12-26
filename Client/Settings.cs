using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP.Configuration;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Hits;
using DamageableWeapons.Client.Parts;
using EFT.Ballistics;
using static DamageableWeapons.Client.Constants.Settings;

namespace DamageableWeapons.Client;

// Hot paths read these static fields; ConfigEntry.Value is only read when a setting changes.
internal static class Settings
{
    internal static bool Enabled;
    internal static bool AffectMainPlayer;
    internal static bool WorldGuns;
    internal static bool HitNotification;
    internal static float CritEnergy;
    internal static float CritChance;
    internal static float BlastLoss;
    internal static float SlungMultiplier;
    internal static float GroundMultiplier;
    internal static bool BotSwitchAway;
    internal static bool ImpactEffects;
    internal static bool Sparks;
    internal static MaterialType SparkMaterial;
    internal static GunArmorMode GunArmor;
    internal static float GunArmorStrength;
    internal static FormulaSettings Formula;
    internal static float MaxLossPerFrame;
    internal static readonly float[] PartMultipliers = new float[PartKinds.Count];
    internal static bool BotMalfunctions;
    internal static float BotDurabilityFloor;
    internal static bool DrawPartBoxes;
    internal static KeyboardShortcut DumpLayoutKey;
    internal static bool Verbose;
    internal static VerboseCategory VerboseCategories;
    internal static bool PerfCounters;

    private static readonly List<ConfigEntryBase> Entries = new();
    private static readonly Dictionary<ConfigEntryBase, string> LastValues = new();
    private static int _order = 1000;

    private static ConfigEntry<bool> _enabled;
    private static ConfigEntry<bool> _affectMainPlayer;
    private static ConfigEntry<bool> _worldGuns;
    private static ConfigEntry<bool> _hitNotification;
    private static ConfigEntry<float> _fragmentEnergy;
    private static ConfigEntry<float> _critEnergy;
    private static ConfigEntry<float> _critChance;
    private static ConfigEntry<float> _blastLoss;
    private static ConfigEntry<float> _slung;
    private static ConfigEntry<float> _ground;
    private static ConfigEntry<bool> _botSwitch;
    private static ConfigEntry<bool> _impactEffects;
    private static ConfigEntry<bool> _sparks;
    private static ConfigEntry<MaterialType> _sparkMaterial;
    private static ConfigEntry<GunArmorMode> _gunArmor;
    private static ConfigEntry<float> _gunArmorStrength;
    private static ConfigEntry<float> _baseLoss;
    private static ConfigEntry<float> _energyRef;
    private static ConfigEntry<float> _energyExponent;
    private static ConfigEntry<float> _penetrationRef;
    private static ConfigEntry<float> _grazeFactor;
    private static ConfigEntry<float> _spread;
    private static ConfigEntry<float> _ignoreChance;
    private static ConfigEntry<float> _minEnergy;
    private static ConfigEntry<float> _maxShare;
    private static ConfigEntry<float> _maxLossPerFrame;
    private static ConfigEntry<float> _barrel;
    private static ConfigEntry<float> _receiver;
    private static ConfigEntry<float> _handguard;
    private static ConfigEntry<float> _magazine;
    private static ConfigEntry<float> _stock;
    private static ConfigEntry<float> _attachments;
    private static ConfigEntry<bool> _botMalfunctions;
    private static ConfigEntry<float> _botFloor;
    private static ConfigEntry<bool> _drawBoxes;
    private static ConfigEntry<KeyboardShortcut> _dumpKey;
    private static ConfigEntry<bool> _verbose;
    private static ConfigEntry<VerboseCategory> _verboseCategories;
    private static ConfigEntry<bool> _perfCounters;

    internal static void Bind(ConfigFile config)
    {
        _enabled = Add(config, ConfigSectionGeneral, ConfigKeyEnabled, true, ConfigDescriptionEnabled);
        _affectMainPlayer = Add(config, ConfigSectionGeneral, ConfigKeyAffectMainPlayer, true, ConfigDescriptionAffectMainPlayer);
        _worldGuns = Add(config, ConfigSectionGeneral, ConfigKeyWorldGuns, true, ConfigDescriptionWorldGuns);
        _hitNotification = Add(config, ConfigSectionGeneral, ConfigKeyHitNotification, true, ConfigDescriptionHitNotification);
        _impactEffects = Add(config, ConfigSectionGeneral, ConfigKeyImpactEffects, true, ConfigDescriptionImpactEffects);
        _sparks = Add(config, ConfigSectionGeneral, ConfigKeySparks, true, ConfigDescriptionSparks);
        _sparkMaterial = AddAdvanced(config, ConfigSectionGeneral, ConfigKeySparkMaterial, MaterialType.MetalThin, ConfigDescriptionSparkMaterial);

        _baseLoss = Add(config, ConfigSectionFormula, ConfigKeyBaseLoss, 8f, ConfigDescriptionBaseLoss, Range(0f, 50f));
        _critChance = Add(config, ConfigSectionFormula, ConfigKeyCritChance, 0.25f, ConfigDescriptionCritChance, Range(0f, 1f));
        _blastLoss = Add(config, ConfigSectionFormula, ConfigKeyBlastLoss, 4f, ConfigDescriptionBlastLoss, Range(0f, 50f));
        _critEnergy = AddAdvanced(config, ConfigSectionFormula, ConfigKeyCritEnergy, 1000f, ConfigDescriptionCritEnergy, Range(0f, 10000f));
        _energyRef = AddAdvanced(config, ConfigSectionFormula, ConfigKeyEnergyRef, 2000f, ConfigDescriptionEnergyRef, Range(100f, 10000f));
        _energyExponent = AddAdvanced(config, ConfigSectionFormula, ConfigKeyEnergyExponent, 0.7f, ConfigDescriptionEnergyExponent, Range(0.1f, 2f));
        _penetrationRef = AddAdvanced(config, ConfigSectionFormula, ConfigKeyPenetrationRef, 40f, ConfigDescriptionPenetrationRef, Range(1f, 100f));
        _grazeFactor = AddAdvanced(config, ConfigSectionFormula, ConfigKeyGrazeFactor, 0.3f, ConfigDescriptionGrazeFactor, Range(0f, 1f));
        _spread = AddAdvanced(config, ConfigSectionFormula, ConfigKeySpread, 0.35f, ConfigDescriptionSpread, Range(0f, 0.9f));
        _ignoreChance = AddAdvanced(config, ConfigSectionFormula, ConfigKeyIgnoreChance, 0.15f, ConfigDescriptionIgnoreChance, Range(0f, 1f));
        _minEnergy = AddAdvanced(config, ConfigSectionFormula, ConfigKeyMinEnergy, 50f, ConfigDescriptionMinEnergy, Range(0f, 2000f));
        _maxShare = AddAdvanced(config, ConfigSectionFormula, ConfigKeyMaxShare, 0.25f, ConfigDescriptionMaxShare, Range(0f, 1f));
        _maxLossPerFrame = AddAdvanced(config, ConfigSectionFormula, ConfigKeyMaxLossPerFrame, 25f, ConfigDescriptionMaxLossPerFrame, Range(1f, 100f));
        _fragmentEnergy = AddAdvanced(config, ConfigSectionFormula, ConfigKeyFragmentEnergy, 15f, ConfigDescriptionFragmentEnergy, Range(0f, 100f));

        _barrel = Add(config, ConfigSectionParts, ConfigKeyBarrel, 3f, ConfigDescriptionBarrel, Range(0f, 10f));
        _receiver = Add(config, ConfigSectionParts, ConfigKeyReceiver, 2f, ConfigDescriptionReceiver, Range(0f, 10f));
        _handguard = Add(config, ConfigSectionParts, ConfigKeyHandguard, 0.8f, ConfigDescriptionHandguard, Range(0f, 10f));
        _magazine = Add(config, ConfigSectionParts, ConfigKeyMagazine, 0.5f, ConfigDescriptionMagazine, Range(0f, 10f));
        _stock = Add(config, ConfigSectionParts, ConfigKeyStock, 0.3f, ConfigDescriptionStock, Range(0f, 10f));
        _attachments = Add(config, ConfigSectionParts, ConfigKeyAttachments, 0f, ConfigDescriptionAttachments, Range(0f, 10f));
        _slung = Add(config, ConfigSectionParts, ConfigKeySlung, 0.6f, ConfigDescriptionSlung, Range(0f, 2f));
        _ground = Add(config, ConfigSectionParts, ConfigKeyGround, 1f, ConfigDescriptionGround, Range(0f, 2f));
        _gunArmor = Add(config, ConfigSectionParts, ConfigKeyGunArmor, GunArmorMode.StopAndSlow, ConfigDescriptionGunArmor);
        _gunArmorStrength = AddAdvanced(config, ConfigSectionParts, ConfigKeyGunArmorStrength, 1f, ConfigDescriptionGunArmorStrength, Range(0f, 3f));

        _botMalfunctions = Add(config, ConfigSectionBots, ConfigKeyBotMalfunctions, true, ConfigDescriptionBotMalfunctions);
        _botSwitch = Add(config, ConfigSectionBots, ConfigKeyBotSwitch, true, ConfigDescriptionBotSwitch);
        _botFloor = Add(config, ConfigSectionBots, ConfigKeyBotFloor, 10f, ConfigDescriptionBotFloor, Range(0f, 100f));

        _drawBoxes = AddAdvanced(config, ConfigSectionDebug, ConfigKeyDrawBoxes, false, ConfigDescriptionDrawBoxes);
        _dumpKey = AddAdvanced(config, ConfigSectionDebug, ConfigKeyDumpKey, KeyboardShortcut.Empty, ConfigDescriptionDumpKey);
        _verbose = AddAdvanced(config, ConfigSectionDebug, ConfigKeyVerbose, false, ConfigDescriptionVerbose);
        _verboseCategories = AddAdvanced(config, ConfigSectionDebug, ConfigKeyVerboseCategories, VerboseCategory.All, ConfigDescriptionVerboseCategories);
        _perfCounters = AddAdvanced(config, ConfigSectionDebug, ConfigKeyPerfCounters, false, ConfigDescriptionPerfCounters);

        foreach (ConfigEntryBase entry in Entries)
        {
            LastValues[entry] = entry.GetSerializedValue();
        }

        Refresh();
        config.SettingChanged += OnSettingChanged;
    }

    internal static string Hash()
    {
        uint hash = 2166136261;
        foreach (ConfigEntryBase entry in Entries)
        {
            foreach (char c in entry.GetSerializedValue())
            {
                hash = (hash ^ c) * 16777619;
            }
        }

        return (hash & 0xFFFFFF).ToString("x6");
    }

    internal static string NonDefault()
    {
        List<string> changed = new();
        foreach (ConfigEntryBase entry in Entries)
        {
            string value = entry.GetSerializedValue();
            if (value != TomlTypeConverter.ConvertToString(entry.DefaultValue, entry.SettingType))
            {
                changed.Add($"{entry.Definition.Key}={value}");
            }
        }

        return string.Join(", ", changed);
    }

    private static void OnSettingChanged(object sender, SettingChangedEventArgs args)
    {
        Refresh();
        ConfigEntryBase entry = args.ChangedSetting;
        string now = entry.GetSerializedValue();
        LastValues.TryGetValue(entry, out string before);
        LastValues[entry] = now;
        if (ModLog.IsOn(VerboseCategory.Config))
        {
            ModLog.V(VerboseCategory.Config, $"{entry.Definition.Section}/{entry.Definition.Key}: {before} → {now}");
        }
    }

    private static void Refresh()
    {
        Enabled = _enabled.Value;
        AffectMainPlayer = _affectMainPlayer.Value;
        WorldGuns = _worldGuns.Value;
        HitNotification = _hitNotification.Value;
        CritEnergy = _critEnergy.Value;
        CritChance = _critChance.Value;
        BlastLoss = _blastLoss.Value;
        SlungMultiplier = _slung.Value;
        GroundMultiplier = _ground.Value;
        BotSwitchAway = _botSwitch.Value;
        ImpactEffects = _impactEffects.Value;
        Sparks = _sparks.Value;
        SparkMaterial = _sparkMaterial.Value;
        GunArmor = _gunArmor.Value;
        GunArmorStrength = _gunArmorStrength.Value;
        Formula = new FormulaSettings
        {
            BaseLoss = _baseLoss.Value,
            EnergyRef = _energyRef.Value,
            EnergyExponent = _energyExponent.Value,
            PenetrationRef = _penetrationRef.Value,
            GrazeFactor = _grazeFactor.Value,
            Spread = _spread.Value,
            IgnoreChance = _ignoreChance.Value,
            MinEnergy = _minEnergy.Value,
            MaxShare = _maxShare.Value,
            FragmentJoulesPerDamage = _fragmentEnergy.Value,
        };
        MaxLossPerFrame = _maxLossPerFrame.Value;
        PartMultipliers[(int)PartKind.Barrel] = _barrel.Value;
        PartMultipliers[(int)PartKind.Receiver] = _receiver.Value;
        PartMultipliers[(int)PartKind.Handguard] = _handguard.Value;
        PartMultipliers[(int)PartKind.Magazine] = _magazine.Value;
        PartMultipliers[(int)PartKind.Stock] = _stock.Value;
        PartMultipliers[(int)PartKind.Attachment] = _attachments.Value;
        BotMalfunctions = _botMalfunctions.Value;
        BotDurabilityFloor = _botFloor.Value / 100f;
        DrawPartBoxes = _drawBoxes.Value;
        DumpLayoutKey = _dumpKey.Value;
        Verbose = _verbose.Value;
        VerboseCategories = _verboseCategories.Value;
        PerfCounters = _perfCounters.Value;
        PartBoxDrawer.SetEnabled(DrawPartBoxes);
    }

    private static AcceptableValueRange<float> Range(float min, float max) => new(min, max);

    private static ConfigEntry<T> AddAdvanced<T>(ConfigFile config, string section, string key, T value, string description,
        AcceptableValueBase range = null) =>
        Add(config, section, key, value, description, range, true);

    // F12 sorts by name unless Order is set (higher first); counting down keeps the Bind order.
    private static ConfigEntry<T> Add<T>(ConfigFile config, string section, string key, T value, string description,
        AcceptableValueBase range = null, bool advanced = false)
    {
        ConfigurationManagerAttributes attributes = new() { Order = _order--, IsAdvanced = advanced ? true : null };
        ConfigEntry<T> entry = config.Bind(section, key, value, new ConfigDescription(description, range, attributes));
        Entries.Add(entry);
        return entry;
    }
}
