using DamageableWeapons.Client.Hits;
using UnityEngine;

namespace DamageableWeapons.Tests;

public class SegmentMathTests
{
    private static readonly Vector3 BoxMin = new(-0.5f, -0.05f, -0.02f);
    private static readonly Vector3 BoxMax = new(0.5f, 0.05f, 0.02f);

    [Fact]
    public void SegmentThroughBoxHitsOnEnteredFace()
    {
        Vector3 from = new(0f, 1f, 0f);
        Vector3 d = new(0f, -2f, 0f);

        Assert.True(SegmentMath.SegmentHitsBox(from, d, BoxMin, BoxMax, out float enter, out int axis));
        Assert.Equal(1, axis);
        Assert.Equal(0.475f, enter, 4);
    }

    [Fact]
    public void SegmentStoppingShortMisses()
    {
        Vector3 from = new(0f, 1f, 0f);
        Vector3 d = new(0f, -0.5f, 0f);

        Assert.False(SegmentMath.SegmentHitsBox(from, d, BoxMin, BoxMax, out _, out _));
    }

    [Fact]
    public void ParallelSegmentOutsideMisses()
    {
        Vector3 from = new(-1f, 0.2f, 0f);
        Vector3 d = new(2f, 0f, 0f);

        Assert.False(SegmentMath.SegmentHitsBox(from, d, BoxMin, BoxMax, out _, out _));
    }

    [Fact]
    public void SegmentStartingInsideCountsAsSquare()
    {
        Vector3 from = Vector3.zero;
        Vector3 d = new(0f, 1f, 1f);

        Assert.True(SegmentMath.SegmentHitsBox(from, d, BoxMin, BoxMax, out float enter, out int axis));
        Assert.Equal(0f, enter);
        Assert.Equal(-1, axis);
        Assert.Equal(1f, SegmentMath.EntryCosine(d, axis));
    }

    [Fact]
    public void DiagonalEntryGivesCosineOfFaceAngle()
    {
        Vector3 d = new(1f, -1f, 0f);

        Assert.Equal(Mathf.Sqrt(0.5f), SegmentMath.EntryCosine(d, 1), 4);
    }

    [Fact]
    public void SphereTestUsesClosestPointOnSegment()
    {
        Vector3 center = new(0f, 0.3f, 0f);

        Assert.True(SegmentMath.SegmentHitsSphere(new Vector3(-1f, 0f, 0f), new Vector3(1f, 0f, 0f), center, 0.31f));
        Assert.False(SegmentMath.SegmentHitsSphere(new Vector3(-1f, 0f, 0f), new Vector3(1f, 0f, 0f), center, 0.29f));
        Assert.False(SegmentMath.SegmentHitsSphere(new Vector3(1f, 0f, 0f), new Vector3(2f, 0f, 0f), center, 0.5f));
    }

    [Fact]
    public void AffineInverseUndoesRotationScaleAndTranslation()
    {
        float cos = Mathf.Cos(0.5f), sin = Mathf.Sin(0.5f);
        Matrix4x4 m = Matrix4x4.identity;
        m.m00 = 2f * cos;
        m.m02 = 2f * sin;
        m.m11 = 0.5f;
        m.m20 = -1.5f * sin;
        m.m22 = 1.5f * cos;
        m.m03 = 1f;
        m.m13 = -2f;
        m.m23 = 3f;

        Matrix4x4 inverse = SegmentMath.AffineInverse(m);

        foreach (Vector3 point in new[] { Vector3.zero, new Vector3(0.3f, -1.2f, 4f), new Vector3(-7f, 2f, 0.5f) })
        {
            Vector3 back = inverse.MultiplyPoint3x4(m.MultiplyPoint3x4(point));
            Assert.Equal(point.x, back.x, 4);
            Assert.Equal(point.y, back.y, 4);
            Assert.Equal(point.z, back.z, 4);
        }
    }

    [Fact]
    public void AabbOverlapIncludesTouchingEdges()
    {
        Assert.True(SegmentMath.AabbOverlap(Vector3.zero, Vector3.one, Vector3.one, new Vector3(2f, 2f, 2f)));
        Assert.False(SegmentMath.AabbOverlap(Vector3.zero, Vector3.one, new Vector3(1.01f, 0f, 0f), new Vector3(2f, 1f, 1f)));
    }
}
