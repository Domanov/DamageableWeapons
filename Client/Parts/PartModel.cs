using System;
using System.Numerics;

namespace DamageableWeapons.Client.Parts;

[Flags]
internal enum ModelFallback
{
    None = 0,
    FireportBarrel = 1,
    NoBarrel = 2,
    DroppedBoxes = 4,
}

// Boxes are axis-aligned in the space of the gun's reference bone (PartModelBuilder.FindReference), so one matrix per gun
// per frame places all of them.
// Instances are shared between every gun with the same build and never change after construction.
internal sealed class PartModel
{
    internal readonly Vector3[] Mins;
    internal readonly Vector3[] Maxs;
    internal readonly PartKind[] Kinds;

    // NaN = use the part-class multiplier from the settings; a number comes from the override file.
    internal readonly float[] Multipliers;
    internal readonly Vector3 SphereCenter;
    internal readonly float SphereRadius;
    internal readonly ModelFallback Fallbacks;

    internal PartModel(Vector3[] mins, Vector3[] maxs, PartKind[] kinds, float[] multipliers, ModelFallback fallbacks)
    {
        Multipliers = multipliers;
        Mins = mins;
        Maxs = maxs;
        Kinds = kinds;
        Fallbacks = fallbacks;

        Vector3 min = mins[0];
        Vector3 max = maxs[0];
        for (int i = 1; i < mins.Length; i++)
        {
            min = Vector3.Min(min, mins[i]);
            max = Vector3.Max(max, maxs[i]);
        }

        SphereCenter = (min + max) * 0.5f;
        SphereRadius = (max - min).Length() * 0.5f;
    }

    internal int Count => Kinds.Length;

    internal float Multiplier(int part)
    {
        float multiplier = Multipliers[part];
        return float.IsNaN(multiplier) ? Settings.PartMultipliers[(int)Kinds[part]] : multiplier;
    }
}
