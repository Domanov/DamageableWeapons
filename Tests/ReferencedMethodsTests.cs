using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using DamageableWeapons.Client.Diagnostics;

namespace DamageableWeapons.Tests;

public class ReferencedMethodsTests
{
    private static readonly MethodBase[] Methods = ReferencedMethods.Of(typeof(ReferencedMethodsTests).Module).ToArray();

    [Fact]
    public void Finds_methods_the_module_calls()
    {
        Assert.Contains(typeof(RuntimeHelpers).GetMethod(nameof(RuntimeHelpers.RunClassConstructor)), Methods);
    }

    [Fact]
    public void Finds_methods_of_generic_types_with_their_arguments()
    {
        Assert.Contains(Methods, method => method.DeclaringType is { IsGenericType: true, ContainsGenericParameters: false });
    }

    [Fact]
    public void Leaves_out_the_modules_own_methods()
    {
        Assert.DoesNotContain(Methods, method => method.Module == typeof(ReferencedMethodsTests).Module && method.DeclaringType is { IsGenericType: false } && !method.IsGenericMethod);
    }

    [Fact]
    public void Everything_found_can_be_prepared()
    {
        foreach (MethodBase method in Methods)
        {
            ReferencedMethods.Prepare(method);
        }
    }
}
