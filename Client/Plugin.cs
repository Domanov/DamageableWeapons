using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using System.IO;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Network;
using DamageableWeapons.Client.Patches;
using SPTushonka.Reflection.Patching;
using static DamageableWeapons.Client.Constants.Plugin;

namespace DamageableWeapons.Client;

[BepInPlugin(Guid, Name, Version)]
[BepInDependency(GuidSptCore, BepInDependency.DependencyFlags.HardDependency)]
[BepInDependency(GuidFika, BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BasePlugin
{
    public const string Guid = "com.dmnv.damageableweapons";
    public const string Name = "DMNV-DamageableWeapons";
    public const string Version = "0.8.1";

    private readonly List<string> _failedPatches = new();
    private int _patchCount;

    public override void Load()
    {
        ModLog.Init(Log);
        Settings.Bind(Config);
        Raid.FikaPresent = IL2CPPChainloader.Instance.Plugins.ContainsKey(GuidFika);
        if (Raid.FikaPresent)
        {
            FikaBridgeLoader.Load(Path.GetDirectoryName(typeof(Plugin).Assembly.Location));
        }

        Enable(new ShotCollisionPatch(), PatchShotCollision);
        Enable(new MalfunctionGatePatch(), PatchMalfunctionGate);
        Enable(new GameStartedPatch(), PatchGameStarted);
        Enable(new GameWorldDisposePatch(), PatchGameWorldDispose);
        Enable(new GameWorldDestroyPatch(), PatchGameWorldDestroy);
        Enable(new CorpseInitPatch(), PatchCorpseInit);
        Enable(new ExplosionPatch(), PatchExplosion);
        Enable(new BotChangeSlotPatch(), PatchBotChangeSlot);

        Runner runner = AddComponent<Runner>();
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
            Log.LogError($"Patch {name} failed: {exception}");
        }
    }
}
