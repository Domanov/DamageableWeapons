using System;
using System.Collections.Generic;
using System.Diagnostics;
using BepInEx.Configuration;
using DamageableWeapons.Client.Bots;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Hits;
using DamageableWeapons.Client.Targets;
using UnityEngine;

namespace DamageableWeapons.Client;

internal sealed class Runner : MonoBehaviour
{
    internal List<string> FailedPatches;
    internal int PatchCount;

    // Start runs on the first frame after loading, when every plugin is in Chainloader.PluginInfos.
    private void Start()
    {
        EnvironmentReport.Log(FailedPatches, PatchCount);
        Warmup.Run();
        if (Visuals.HollywoodFxBridge.Available)
        {
            ModLog.Info($"HollywoodFX: gun hits use its impact effects");
        }
    }

    private void OnEnable() => Application.onBeforeRender += AfterLateUpdate;

    private void OnDisable() => Application.onBeforeRender -= AfterLateUpdate;

    // Runs after every LateUpdate, once the game has posed the guns in players' hands.
    private static void AfterLateUpdate()
    {
        if (!Raid.HitsAllowed || !Settings.Enabled)
        {
            return;
        }

        long start = Settings.PerfCounters ? Stopwatch.GetTimestamp() : 0;
        WeaponTargets.Snapshot();
        if (start != 0)
        {
            PerfCounters.AddTicks(Stopwatch.GetTimestamp() - start);
        }
    }

    private void Update()
    {
        if (Raid.HitsAllowed && Settings.Enabled)
        {
            long start = Settings.PerfCounters ? Stopwatch.GetTimestamp() : 0;
            WeaponTargets.Tick();
            BotSwitch.Tick();
            if (start != 0)
            {
                PerfCounters.AddTicks(Stopwatch.GetTimestamp() - start);
            }
        }

        KeyboardShortcut key = Settings.DumpLayoutKey;
        if (key.MainKey != KeyCode.None && key.IsDown())
        {
            LayoutDump.Run();
        }
    }

    private void LateUpdate()
    {
        try
        {
            PendingHits.Flush();
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Hits, exception);
        }

        PerfCounters.EndFrame();
    }

    private void OnGUI()
    {
        if (Settings.PerfCounters && Raid.Active)
        {
            PerfCounters.DrawOverlay();
        }
    }
}
