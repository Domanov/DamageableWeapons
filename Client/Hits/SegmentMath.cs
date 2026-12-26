using System;
using System.Numerics;

namespace DamageableWeapons.Client.Hits;

internal static class SegmentMath
{
    private const float Epsilon = 1e-8f;

    internal static bool AabbOverlap(Vector3 aMin, Vector3 aMax, Vector3 bMin, Vector3 bMax) =>
        aMin.X <= bMax.X && aMax.X >= bMin.X && aMin.Y <= bMax.Y && aMax.Y >= bMin.Y && aMin.Z <= bMax.Z && aMax.Z >= bMin.Z;

    internal static bool SegmentHitsSphere(Vector3 from, Vector3 to, Vector3 center, float radius)
    {
        Vector3 d = to - from;
        float lengthSq = d.X * d.X + d.Y * d.Y + d.Z * d.Z;
        float t = 0f;
        if (lengthSq > Epsilon)
        {
            t = ((center.X - from.X) * d.X + (center.Y - from.Y) * d.Y + (center.Z - from.Z) * d.Z) / lengthSq;
            t = t < 0f ? 0f : t > 1f ? 1f : t;
        }

        float dx = from.X + d.X * t - center.X;
        float dy = from.Y + d.Y * t - center.Y;
        float dz = from.Z + d.Z * t - center.Z;
        return dx * dx + dy * dy + dz * dz <= radius * radius;
    }

    // Slab test of the segment from + d * t, t in [0, 1]. axis is the box face the segment enters through,
    // or -1 when it starts inside the box.
    internal static bool SegmentHitsBox(Vector3 from, Vector3 d, Vector3 min, Vector3 max, out float enter, out int axis)
    {
        enter = 0f;
        axis = -1;
        float exit = 1f;
        for (int i = 0; i < 3; i++)
        {
            float origin = from[i];
            float direction = d[i];
            if (direction > -Epsilon && direction < Epsilon)
            {
                if (origin < min[i] || origin > max[i])
                {
                    return false;
                }

                continue;
            }

            float inverse = 1f / direction;
            float t1 = (min[i] - origin) * inverse;
            float t2 = (max[i] - origin) * inverse;
            if (t1 > t2)
            {
                (t1, t2) = (t2, t1);
            }

            if (t1 > enter)
            {
                enter = t1;
                axis = i;
            }

            if (t2 < exit)
            {
                exit = t2;
            }

            if (enter > exit)
            {
                return false;
            }
        }

        return true;
    }

    // Unit vector, or zero for a segment without length (Vector3.Normalize would give NaN).
    internal static Vector3 Direction(Vector3 v)
    {
        float length = v.Length();
        return length > Epsilon ? v / length : Vector3.Zero;
    }

    // |cos| between the segment and the normal of the entered face; a segment starting inside counts as square.
    internal static float EntryCosine(Vector3 d, int axis)
    {
        if (axis < 0)
        {
            return 1f;
        }

        float length = d.Length();
        return length > Epsilon ? MathF.Abs(d[axis]) / length : 1f;
    }
}
