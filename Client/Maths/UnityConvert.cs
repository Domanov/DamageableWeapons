using System.Numerics;

namespace DamageableWeapons.Client.Maths;

// The border between the game's types and the mod's math. Copies plain fields only: even the Unity constructors are
// native calls.
internal static class UnityConvert
{
    internal static Vector3 ToNumerics(this UnityEngine.Vector3 v) => new(v.x, v.y, v.z);

    internal static UnityEngine.Vector3 ToUnity(this Vector3 v)
    {
        UnityEngine.Vector3 result = default;
        result.x = v.X;
        result.y = v.Y;
        result.z = v.Z;
        return result;
    }

    internal static Affine ToAffine(this UnityEngine.Matrix4x4 m) => new()
    {
        M00 = m.m00, M01 = m.m01, M02 = m.m02, M03 = m.m03,
        M10 = m.m10, M11 = m.m11, M12 = m.m12, M13 = m.m13,
        M20 = m.m20, M21 = m.m21, M22 = m.m22, M23 = m.m23,
    };
}
