using System;
using System.Collections.Generic;
using System.Numerics;

namespace DamageableWeapons.Client.Targets;

// Guns that lie still (ground loot, settled corpses). A target sits in the cell of its center; queries are widened by
// the largest gun radius, so a gun reaching over a cell border is still found.
internal static class StaticGrid
{
    private const float CellSize = 4f;
    private const float QueryMargin = 1.5f;
    private const int MaxCellsPerQuery = 64;
    private const int CoordinateBits = 21;
    private const long CoordinateMask = (1L << CoordinateBits) - 1;

    private static readonly Dictionary<long, List<TrackedGun>> Cells = new();
    private static readonly Stack<List<TrackedGun>> FreeLists = new();

    internal static readonly List<TrackedGun> All = new();
    internal static Vector3 Min;
    internal static Vector3 Max;

    internal static int Count => All.Count;

    internal static void Insert(TrackedGun target)
    {
        Vector3 c = target.Center;
        long key = Key(Cell(c.X), Cell(c.Y), Cell(c.Z));
        if (!Cells.TryGetValue(key, out List<TrackedGun> list))
        {
            list = FreeLists.Count > 0 ? FreeLists.Pop() : new List<TrackedGun>();
            Cells[key] = list;
        }

        list.Add(target);
        All.Add(target);
        target.Static = true;
        target.Cell = key;
        Vector3 extent = new(target.Radius, target.Radius, target.Radius);
        if (All.Count == 1)
        {
            Min = c - extent;
            Max = c + extent;
        }
        else
        {
            Min = Vector3.Min(Min, c - extent);
            Max = Vector3.Max(Max, c + extent);
        }
    }

    internal static void Remove(TrackedGun target)
    {
        if (!target.Static)
        {
            return;
        }

        target.Static = false;
        All.Remove(target);
        if (Cells.TryGetValue(target.Cell, out List<TrackedGun> list))
        {
            list.Remove(target);
            if (list.Count == 0)
            {
                Cells.Remove(target.Cell);
                FreeLists.Push(list);
            }
        }
    }

    internal static void Query(Vector3 min, Vector3 max, List<TrackedGun> results)
    {
        if (All.Count == 0 || !Hits.SegmentMath.AabbOverlap(min, max, Min, Max))
        {
            return;
        }

        int x0 = Cell(min.X - QueryMargin), x1 = Cell(max.X + QueryMargin);
        int y0 = Cell(min.Y - QueryMargin), y1 = Cell(max.Y + QueryMargin);
        int z0 = Cell(min.Z - QueryMargin), z1 = Cell(max.Z + QueryMargin);
        long cells = (long)(x1 - x0 + 1) * (y1 - y0 + 1) * (z1 - z0 + 1);
        if (cells > MaxCellsPerQuery || cells > Cells.Count)
        {
            results.AddRange(All);
            return;
        }

        for (int x = x0; x <= x1; x++)
        {
            for (int y = y0; y <= y1; y++)
            {
                for (int z = z0; z <= z1; z++)
                {
                    if (Cells.TryGetValue(Key(x, y, z), out List<TrackedGun> list))
                    {
                        results.AddRange(list);
                    }
                }
            }
        }
    }

    internal static void Clear()
    {
        foreach (List<TrackedGun> list in Cells.Values)
        {
            list.Clear();
            FreeLists.Push(list);
        }

        Cells.Clear();
        All.Clear();
    }

    private static int Cell(float value) => (int)MathF.Floor(value / CellSize);

    private static long Key(int x, int y, int z) =>
        ((x & CoordinateMask) << (2 * CoordinateBits)) | ((y & CoordinateMask) << CoordinateBits) | (z & CoordinateMask);
}
