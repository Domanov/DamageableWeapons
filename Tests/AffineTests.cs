using System;
using System.Numerics;
using DamageableWeapons.Client.Maths;

namespace DamageableWeapons.Tests;

public class AffineTests
{
    private static readonly Vector3[] Points = { Vector3.Zero, new(0.3f, -1.2f, 4f), new(-7f, 2f, 0.5f) };

    // Rotation about y, uneven scale and an offset.
    private static Affine Sample(float angle, float scale) => new()
    {
        M00 = 2f * MathF.Cos(angle), M02 = scale * MathF.Sin(angle), M03 = 1f,
        M11 = 0.5f, M13 = -2f,
        M20 = -2f * MathF.Sin(angle), M22 = scale * MathF.Cos(angle), M23 = 3f,
    };

    private static void Near(Vector3 expected, Vector3 actual)
    {
        Assert.Equal(expected.X, actual.X, 4);
        Assert.Equal(expected.Y, actual.Y, 4);
        Assert.Equal(expected.Z, actual.Z, 4);
    }

    [Fact]
    public void PointScalesRotatesAndMoves()
    {
        Affine quarterTurn = Sample(MathF.PI / 2f, 1.5f);

        Near(new Vector3(5.5f, -1f, 1f), quarterTurn.Point(new Vector3(1f, 2f, 3f)));
        Near(new Vector3(4.5f, 1f, -2f), quarterTurn.Direction(new Vector3(1f, 2f, 3f)));
    }

    [Fact]
    public void InverseUndoesRotationScaleAndTranslation()
    {
        Affine m = Sample(0.5f, 1.5f);
        Affine inverse = m.Inverse();

        foreach (Vector3 point in Points)
        {
            Near(point, inverse.Point(m.Point(point)));
        }
    }

    [Fact]
    public void ProductAppliesTheRightSideFirst()
    {
        Affine a = Sample(0.5f, 1.5f);
        Affine b = Sample(-1.1f, 0.7f);

        foreach (Vector3 point in Points)
        {
            Near(a.Point(b.Point(point)), (a * b).Point(point));
        }
    }

    [Fact]
    public void MaxScaleIsTheLongestAxis() => Assert.Equal(2f, Sample(0.5f, 1.5f).MaxScale(), 4);

    [Fact]
    public void FlatMatrixInvertsToIdentity() => Near(Points[1], default(Affine).Inverse().Point(Points[1]));
}
