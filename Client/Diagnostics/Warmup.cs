using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using DamageableWeapons.Client.Targets;

namespace DamageableWeapons.Client.Diagnostics;

// A method is compiled the first time it runs and static setup runs on first use; on 4.1 that cost ~12 ms on the first gun
// hit of a raid. Doing it all once in the main menu keeps raids free of that hitch.
internal static class Warmup
{
    private const BindingFlags AllDeclared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    private static bool _calledMethodsDone;

    internal static void Run()
    {
        long start = Stopwatch.GetTimestamp();
        int methods = 0;
        int failed = 0;
        foreach (Type type in typeof(Warmup).Assembly.GetTypes())
        {
            if (type.ContainsGenericParameters)
            {
                continue;
            }

            try
            {
                RuntimeHelpers.RunClassConstructor(type.TypeHandle);
            }
            catch (Exception)
            {
                failed++;
            }

            foreach (MethodInfo method in type.GetMethods(AllDeclared))
            {
                if (method.IsAbstract || method.ContainsGenericParameters)
                {
                    continue;
                }

                try
                {
                    RuntimeHelpers.PrepareMethod(method.MethodHandle);
                    methods++;
                }
                catch (Exception)
                {
                    failed++;
                }
            }
        }

        ModLog.Info($"Warmup: {methods} methods compiled in {MsSince(start):F0} ms{(failed > 0 ? $", {failed} skipped" : string.Empty)}");
    }

    // The game's methods are native: the first use of each class looks up all its methods, and each first call compiles a
    // wrapper. Left alone, that all lands on the first shot of the session. It runs at raid start, not in the menu,
    // because it can also run the game class's own static setup, which may need a loaded game.
    internal static void BeforeFirstShot()
    {
        long start = Stopwatch.GetTimestamp();
        int methods = 0;
        int failed = 0;
        if (!_calledMethodsDone)
        {
            _calledMethodsDone = true;
            foreach (MethodBase method in ReferencedMethods.Of(typeof(Warmup).Module))
            {
                try
                {
                    ReferencedMethods.Prepare(method);
                    methods++;
                }
                catch (Exception)
                {
                    failed++;
                }
            }
        }

        double methodsMs = MsSince(start);
        long gunsStart = Stopwatch.GetTimestamp();
        WeaponTargets.Prewarm();
        ModLog.Info($"Raid warmup: {methods} called methods in {methodsMs:F0} ms{(failed > 0 ? $", {failed} skipped" : string.Empty)}, guns in {MsSince(gunsStart):F0} ms");
    }

    private static double MsSince(long start) => (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
}
