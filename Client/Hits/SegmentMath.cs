using UnityEngine;

namespace DamageableWeapons.Client.Hits;

internal static class SegmentMath
{
    private const float Epsilon = 1e-8f;

    internal static bool AabbOverlap(Vector3 aMin, Vector3 aMax, Vector3 bMin, Vector3 bMax) =>
        aMin.x <= bMax.x && aMax.x >= bMin.x && aMin.y <= bMax.y && aMax.y >= bMin.y && aMin.z <= bMax.z && aMax.z >= bMin.z;

    internal static bool SegmentHitsSphere(Vector3 from, Vector3 to, Vector3 center, float radius)
    {
        Vector3 d = to - from;
        float lengthSq = d.x * d.x + d.y * d.y + d.z * d.z;
        float t = 0f;
        if (lengthSq > Epsilon)
        {
            t = ((center.x - from.x) * d.x + (center.y - from.y) * d.y + (center.z - from.z) * d.z) / lengthSq;
            t = t < 0f ? 0f : t > 1f ? 1f : t;
        }

        float dx = from.x + d.x * t - center.x;
        float dy = from.y + d.y * t - center.y;
        float dz = from.z + d.z * t - center.z;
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

    // Inverse of a transform matrix (rotation, scale, translation; bottom row 0 0 0 1), without a call into the engine.
    internal static Matrix4x4 AffineInverse(Matrix4x4 m)
    {
        float a = m.m00, b = m.m01, c = m.m02;
        float d = m.m10, e = m.m11, f = m.m12;
        float g = m.m20, h = m.m21, i = m.m22;
        float c00 = e * i - f * h;
        float c01 = f * g - d * i;
        float c02 = d * h - e * g;
        float det = a * c00 + b * c01 + c * c02;
        if (det > -Epsilon && det < Epsilon)
        {
            return Matrix4x4.identity;
        }

        float inv = 1f / det;
        Matrix4x4 r = default;
        r.m00 = c00 * inv;
        r.m01 = (c * h - b * i) * inv;
        r.m02 = (b * f - c * e) * inv;
        r.m10 = c01 * inv;
        r.m11 = (a * i - c * g) * inv;
        r.m12 = (c * d - a * f) * inv;
        r.m20 = c02 * inv;
        r.m21 = (b * g - a * h) * inv;
        r.m22 = (a * e - b * d) * inv;
        float tx = m.m03, ty = m.m13, tz = m.m23;
        r.m03 = -(r.m00 * tx + r.m01 * ty + r.m02 * tz);
        r.m13 = -(r.m10 * tx + r.m11 * ty + r.m12 * tz);
        r.m23 = -(r.m20 * tx + r.m21 * ty + r.m22 * tz);
        r.m33 = 1f;
        return r;
    }

    // |cos| between the segment and the normal of the entered face; a segment starting inside counts as square.
    internal static float EntryCosine(Vector3 d, int axis)
    {
        if (axis < 0)
        {
            return 1f;
        }

        float length = d.magnitude;
        return length > Epsilon ? Mathf.Abs(d[axis]) / length : 1f;
    }
}
