using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace DamageableWeapons.Client.Diagnostics;

// Every method outside a module that its code calls, read from the module's own reference tables, so the list can't fall
// behind the code.
internal static class ReferencedMethods
{
    private const int TableMemberRef = 0x0A000000;
    private const int TableMethodSpec = 0x2B000000;

    internal static IEnumerable<MethodBase> Of(Module module) =>
        Table(module, TableMemberRef).Concat(Table(module, TableMethodSpec));

    internal static void Prepare(MethodBase method)
    {
        Type type = method.DeclaringType;
        if (type == null || type.ContainsGenericParameters || method.ContainsGenericParameters)
        {
            return;
        }

        RuntimeHelpers.RunClassConstructor(type.TypeHandle);
        if (method.IsAbstract)
        {
            return;
        }

        Type[] methodArguments = method.IsGenericMethod ? method.GetGenericArguments() : Type.EmptyTypes;
        RuntimeTypeHandle[] instantiation = type.GetGenericArguments().Concat(methodArguments).Select(argument => argument.TypeHandle).ToArray();
        RuntimeHelpers.PrepareMethod(method.MethodHandle, instantiation.Length == 0 ? null : instantiation);
    }

    private static IEnumerable<MethodBase> Table(Module module, int table)
    {
        for (int token = table + 1; TryResolve(module, token, out MethodBase method); token++)
        {
            if (method != null)
            {
                yield return method;
            }
        }
    }

    // False past the end of the table. Rows that aren't methods, or that only make sense inside generic code, give null.
    private static bool TryResolve(Module module, int token, out MethodBase method)
    {
        method = null;
        try
        {
            method = module.ResolveMember(token) as MethodBase;
            return true;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
        catch (Exception)
        {
            return true;
        }
    }
}
