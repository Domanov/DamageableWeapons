using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;
using System.IO;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Network;
using DamageableWeapons.Client.Patches;
using SPT.Reflection.Patching;
using static DamageableWeapons.Client.Constants.Plugin;

namespace DamageableWeapons.Client;

[BepInPlugin(Guid, Name, Version)]
[BepInDependency(GuidSptCore, BepInDependency.DependencyFlags.HardDependency)]
[BepInDependency(GuidFika, BepInDependency.DependencyFlags.SoftDependency)]
[BepInDependency(GuidHollywoodFx, BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BaseUnityPlugin
{
    public const string Guid = "com.dmnv.damageableweapons";
    public const string Name = "DMNV-DamageableWeapons";
    public const string Version = "0.8.0";

    private readonly List<string> _failedPatches = new();
    private int _patchCount;

    private void Awake()
    {
        ModLog.Init(Logger);
        Settings.Bind(Config);
        Raid.FikaPresent = Chainloader.PluginInfos.ContainsKey(GuidFika);
        if (Raid.FikaPresent)
        {
            FikaBridgeLoader.Load(Path.GetDirectoryName(Info.Location), gameObject);
        }

        Enable(new ShotCollisionPatch(), PatchShotCollision);
        Enable(new MalfunctionGatePatch(), PatchMalfunctionGate);
        Enable(new GameStartedPatch(), PatchGameStarted);
        Enable(new GameWorldDisposePatch(), PatchGameWorldDispose);
        Enable(new GameWorldDestroyPatch(), PatchGameWorldDestroy);
        Enable(new CorpseInitPatch(), PatchCorpseInit);
        Enable(new ExplosionPatch(), PatchExplosion);
        Enable(new ChangeToMainPatch(), PatchChangeToMain);
        Enable(new TryChangeToMainPatch(), PatchTryChangeToMain);

        Runner runner = gameObject.AddComponent<Runner>();
        runner.FailedPatches = _failedPatches;
        runner.PatchCount = _patchCount;
        ModLog.Info($"{Name} {Version} loaded");
    }

    private void Enable(ModulePatch patch, string name)
    {
        _patchCount++;
        try
        {
            patch.Enable();
        }
        catch (Exception exception)
        {
            _failedPatches.Add(name);
            Logger.LogError($"Patch {name} failed: {exception}");
        }
    }
}
