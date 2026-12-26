using System.Numerics;

namespace DamageableWeapons.Client.Maths;

// Rotation, scale and translation (the bottom row 0 0 0 1 is implied). Unity's own vector and matrix math is a native
// call that boxes its result under IL2CPP, too slow for something that runs per bullet step, so the mod does its own.
internal struct Affine
{
    private const float Epsilon = 1e-8f;

    internal float M00, M01, M02, M03;
    internal float M10, M11, M12, M13;
    internal float M20, M21, M22, M23;

    internal static Affine Identity => new() { M00 = 1f, M11 = 1f, M22 = 1f };

    internal readonly Vector3 Point(Vector3 p) => new(
        M00 * p.X + M01 * p.Y + M02 * p.Z + M03,
        M10 * p.X + M11 * p.Y + M12 * p.Z + M13,
        M20 * p.X + M21 * p.Y + M22 * p.Z + M23);

    internal readonly Vector3 Direction(Vector3 d) => new(
        M00 * d.X + M01 * d.Y + M02 * d.Z,
        M10 * d.X + M11 * d.Y + M12 * d.Z,
        M20 * d.X + M21 * d.Y + M22 * d.Z);

    internal readonly float MaxScale()
    {
        float x = M00 * M00 + M10 * M10 + M20 * M20;
        float y = M01 * M01 + M11 * M11 + M21 * M21;
        float z = M02 * M02 + M12 * M12 + M22 * M22;
        return System.MathF.Sqrt(System.MathF.Max(x, System.MathF.Max(y, z)));
    }

    // Applies b first, then a, like Matrix4x4 multiplication.
    public static Affine operator *(in Affine a, in Affine b)
    {
        Vector3 x = a.Direction(new Vector3(b.M00, b.M10, b.M20));
        Vector3 y = a.Direction(new Vector3(b.M01, b.M11, b.M21));
        Vector3 z = a.Direction(new Vector3(b.M02, b.M12, b.M22));
        Vector3 t = a.Point(new Vector3(b.M03, b.M13, b.M23));
        return new Affine
        {
            M00 = x.X, M01 = y.X, M02 = z.X, M03 = t.X,
            M10 = x.Y, M11 = y.Y, M12 = z.Y, M13 = t.Y,
            M20 = x.Z, M21 = y.Z, M22 = z.Z, M23 = t.Z,
        };
    }

    // Identity for a matrix that can't be inverted (a model scaled to zero).
    internal readonly Affine Inverse()
    {
        float c00 = M11 * M22 - M12 * M21;
        float c01 = M12 * M20 - M10 * M22;
        float c02 = M10 * M21 - M11 * M20;
        float det = M00 * c00 + M01 * c01 + M02 * c02;
        if (det > -Epsilon && det < Epsilon)
        {
            return Identity;
        }

        float inv = 1f / det;
        Affine r = new()
        {
            M00 = c00 * inv,
            M01 = (M02 * M21 - M01 * M22) * inv,
            M02 = (M01 * M12 - M02 * M11) * inv,
            M10 = c01 * inv,
            M11 = (M00 * M22 - M02 * M20) * inv,
            M12 = (M02 * M10 - M00 * M12) * inv,
            M20 = c02 * inv,
            M21 = (M01 * M20 - M00 * M21) * inv,
            M22 = (M00 * M11 - M01 * M10) * inv,
        };
        Vector3 t = r.Direction(new Vector3(M03, M13, M23));
        r.M03 = -t.X;
        r.M13 = -t.Y;
        r.M23 = -t.Z;
        return r;
    }
}
