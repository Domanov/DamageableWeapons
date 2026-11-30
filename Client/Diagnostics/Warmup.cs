using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace DamageableWeapons.Client.Diagnostics;

// Mono compiles a method the first time it runs, and static setup (Harmony field accessors) runs on first use; together
// that cost ~12 ms on the first gun hit of a raid. Doing it all once in the main menu keeps raids free of that hitch.
internal static class Warmup
{
    private const BindingFlags AllDeclared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;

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

        double ms = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
        ModLog.Info($"Warmup: {methods} methods compiled in {ms:F0} ms{(failed > 0 ? $", {failed} skipped" : string.Empty)}");
    }
}
