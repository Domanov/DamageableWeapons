using System;
using System.Numerics;
using DamageableWeapons.Client.Hits;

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
        Vector3 from = Vector3.Zero;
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

        Assert.Equal(MathF.Sqrt(0.5f), SegmentMath.EntryCosine(d, 1), 4);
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
    public void DirectionOfAnEmptySegmentIsZeroNotNaN()
    {
        Assert.Equal(Vector3.Zero, SegmentMath.Direction(Vector3.Zero));
        Assert.Equal(new Vector3(0f, -1f, 0f), SegmentMath.Direction(new Vector3(0f, -3f, 0f)));
    }

    [Fact]
    public void AabbOverlapIncludesTouchingEdges()
    {
        Assert.True(SegmentMath.AabbOverlap(Vector3.Zero, Vector3.One, Vector3.One, new Vector3(2f, 2f, 2f)));
        Assert.False(SegmentMath.AabbOverlap(Vector3.Zero, Vector3.One, new Vector3(1.01f, 0f, 0f), new Vector3(2f, 1f, 1f)));
    }
}
