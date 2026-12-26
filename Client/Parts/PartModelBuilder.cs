using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Maths;
using DamageableWeapons.Client.Targets;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;
using static DamageableWeapons.Client.Parts.Constants.PartModelBuilder;

namespace DamageableWeapons.Client.Parts;

internal static class PartModelBuilder
{
    private const float MaxBoxSize = 2.5f;
    private const float MinBoxSize = 0.005f;
    private const float BarrelLengthShare = 0.35f;
    private const float BarrelMinLength = 0.05f;
    private const float BarrelMaxLength = 0.5f;
    private const float BarrelRadiusShare = 0.15f;
    private const float BarrelMinRadius = 0.015f;
    private const float BarrelMaxRadius = 0.04f;
    private const int CacheLimit = 512;
    private const ulong FireportSalt = 0x9E3779B97F4A7C15UL;
    private const ulong SlotMapSalt = 0xC2B2AE3D27D4EB4FUL;

    private static readonly Dictionary<ulong, PartModel> Cache = new();
    private static readonly Il2CppSystem.Collections.Generic.List<MeshFilter> Meshes = new();
    private static readonly Dictionary<Transform, int> Owners = new();
    private static readonly List<PartKind> Kinds = new();
    private static readonly List<Vector3> Mins = new();
    private static readonly List<Vector3> Maxs = new();
    private static readonly List<bool> Filled = new();
    private static readonly List<float> Multipliers = new();
    private static readonly List<bool> Bores = new();
    private static readonly List<Item> PartItems = new();
    private static readonly List<Transform> PartOwners = new();
    private static readonly List<Transform> PartBones = new();
    private static readonly Dictionary<string, Transform> BonesByName = new();
    private static readonly Vector3[] Corners = new Vector3[8];

    internal static int Builds;
    internal static int CacheHits;

    internal static void ResetCounters()
    {
        Builds = 0;
        CacheHits = 0;
    }

    // The same build can be modelled with or without a fireport (the bore box) and from the slot map or from bone names
    // (which can pick another reference bone), so both are part of the key: a model built from a back or ground copy
    // without a fireport must not be reused for the same gun in someone's hands.
    internal static PartModel GetOrBuild(Weapon weapon, Transform root, ContainerCollectionView view, Transform reference, Transform fireport,
        ulong hash)
    {
        ulong key = hash ^ (fireport != null ? FireportSalt : 0UL) ^ (view != null ? SlotMapSalt : 0UL);
        if (Cache.TryGetValue(key, out PartModel cached))
        {
            CacheHits++;
            return cached;
        }

        if (Cache.Count >= CacheLimit)
        {
            Cache.Clear();
        }

        PartModel model = Build(weapon, root, view, reference, fireport, null);
        Cache[key] = model;
        return model;
    }

    internal static void ClearCache() => Cache.Clear();

    // The pooled root of a held gun stays attached to the body while the animator moves the bones under it, so boxes
    // are stored relative to the nearest common ancestor of the slot bones and the fireport: the bone the gun moves with.
    // The same rule on a gun lying on the ground or carried on the back gives the same bone, so cached models fit all.
    internal static Transform FindReference(Transform root, ContainerCollectionView view, Transform fireport, Weapon weapon)
    {
        CollectParts(root, view, weapon);
        Transform reference = fireport != null && fireport.IsChildOf(root) ? fireport.parent : null;
        for (int i = 0; i < PartBones.Count; i++)
        {
            Transform bone = PartBones[i];
            if (bone != null && bone != root && bone.IsChildOf(root))
            {
                reference = reference == null ? bone.parent : CommonAncestor(reference, bone.parent, root);
            }
        }

        ClearParts();
        return reference != null ? reference : root;
    }

    // dump != null writes the per-part details for the layout dump; it never touches the cache.
    internal static PartModel Build(Weapon weapon, Transform root, ContainerCollectionView view, Transform reference, Transform fireport,
        StringBuilder dump)
    {
        long start = Stopwatch.GetTimestamp();
        Builds++;
        string name = Names.Template(weapon);
        Reset();
        AddPart(PartKind.Receiver, Overrides.Multiplier(weapon));

        CollectParts(root, view, weapon);
        dump?.AppendLine(Inv($"  parts found via {(view != null ? "slot map" : "slot names")}: {PartItems.Count}"));
        for (int i = 0; i < PartItems.Count; i++)
        {
            Item item = PartItems[i];
            Transform owner = PartOwners[i];
            if (owner == null || Owners.ContainsKey(owner))
            {
                continue;
            }

            PartKind kind = Overrides.Kind(item, PartClassifier.Classify(item));
            Owners[owner] = AddPart(kind, Overrides.Multiplier(item));
            Bores[Bores.Count - 1] = kind == PartKind.Barrel && item is not MuzzleMod && item is not Gasblock;
            dump?.AppendLine(Inv($"  slot part #{Kinds.Count - 1}: {Names.Template(item)} ({item.GetType().Name}) → {Kinds[Kinds.Count - 1]}"));
        }

        ClearParts();
        Affine toRoot = reference.worldToLocalMatrix.ToAffine();
        int outside = 0;
        root.GetComponentsInChildren(false, Meshes);
        for (int i = 0; i < Meshes.Count; i++)
        {
            MeshFilter filter = Meshes[i];
            Mesh mesh = filter.sharedMesh;
            if (mesh == null)
            {
                continue;
            }

            if (!filter.transform.IsChildOf(reference))
            {
                outside++;
                continue;
            }

            Encapsulate(FindOwner(filter.transform, root), mesh.bounds, toRoot * filter.transform.localToWorldMatrix.ToAffine());
        }

        Meshes.Clear();
        ModelFallback fallbacks = ModelFallback.None;
        int dropped = DropBrokenBoxes(dump);
        if (dropped > 0)
        {
            fallbacks |= ModelFallback.DroppedBoxes;
        }

        if (!HasBore())
        {
            if (fireport != null && Filled[0])
            {
                AddFireportBarrel(toRoot.Point(fireport.position.ToNumerics()));
                fallbacks |= ModelFallback.FireportBarrel;
            }
            else
            {
                fallbacks |= ModelFallback.NoBarrel;
            }
        }

        PartModel model = ToModel(fallbacks);
        double ms = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
        if (model == null)
        {
            ModLog.WarnOnce(KeyNoMeshes + weapon.TemplateId, $"Models: {name} ({weapon.TemplateId}) has no usable meshes, it can't be hit");
        }
        else if (ModLog.IsOn(VerboseCategory.Models))
        {
            ModLog.V(VerboseCategory.Models, $"built {name} ({weapon.TemplateId}): {model.Count} boxes, fallbacks={fallbacks}, dropped={dropped}, meshes outside reference={outside}, {ms:F2} ms");
        }

        if (model != null && fallbacks != ModelFallback.None)
        {
            RaidStats.NoteFallback(name, fallbacks);
        }

        dump?.AppendLine(Inv($"  reference: {PathOf(reference, root)}, meshes outside it: {outside}"));
        dump?.AppendLine(Inv($"  build: {ms:F2} ms, fallbacks={fallbacks}"));
        if (dump != null && model != null)
        {
            for (int i = 0; i < model.Count; i++)
            {
                Vector3 size = model.Maxs[i] - model.Mins[i];
                dump.AppendLine(Inv($"  box {i}: {model.Kinds[i]} size {size.X * 100f:F1} x {size.Y * 100f:F1} x {size.Z * 100f:F1} cm"));
            }
        }

        return model;
    }

    // Prefers the game's own slot map; a model without one (some loot and body models) is matched by slot bone names,
    // which is how the game itself names the bones mods attach to.
    private static void CollectParts(Transform root, ContainerCollectionView view, Weapon weapon)
    {
        ClearParts();
        if (view != null)
        {
            foreach (ContainerCollectionView.SlotView slotView in view.ContainerBones.Values)
            {
                if (slotView.Item != null && slotView.Item is not Ammo && slotView.ItemView != null)
                {
                    PartItems.Add(slotView.Item);
                    PartOwners.Add(slotView.ItemView);
                    PartBones.Add(slotView.Bone);
                }
            }

            return;
        }

        IndexBones(root);
        CollectByName(weapon.Slots);
        BonesByName.Clear();
    }

    private static void IndexBones(Transform parent)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (!BonesByName.ContainsKey(child.name))
            {
                BonesByName[child.name] = child;
            }

            IndexBones(child);
        }
    }

    private static void CollectByName(Il2CppReferenceArray<Slot> slots)
    {
        if (slots == null)
        {
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            Slot slot = slots[i];
            Item item = slot.ContainedItem;
            if (item == null || item is Ammo || !BonesByName.TryGetValue(slot.ID, out Transform bone))
            {
                continue;
            }

            PartItems.Add(item);
            PartOwners.Add(bone);
            PartBones.Add(bone);
            if (item is CompoundItem compound)
            {
                CollectByName(compound.Slots);
            }
        }
    }

    private static void ClearParts()
    {
        PartItems.Clear();
        PartOwners.Clear();
        PartBones.Clear();
    }

    private static Transform CommonAncestor(Transform a, Transform b, Transform root)
    {
        for (Transform candidate = a; candidate != null; candidate = candidate.parent)
        {
            if (b == candidate || b.IsChildOf(candidate))
            {
                return candidate;
            }

            if (candidate == root)
            {
                break;
            }
        }

        return root;
    }

    private static string PathOf(Transform transform, Transform root)
    {
        string path = transform.name;
        for (Transform current = transform; current != root && current.parent != null; current = current.parent)
        {
            path = current.parent.name + "/" + path;
        }

        return path;
    }

    private static string Inv(FormattableString text) => FormattableString.Invariant(text);

    private static void Reset()
    {
        Owners.Clear();
        Kinds.Clear();
        Multipliers.Clear();
        Bores.Clear();
        Mins.Clear();
        Maxs.Clear();
        Filled.Clear();
    }

    private static int AddPart(PartKind kind, float multiplier = float.NaN)
    {
        Kinds.Add(kind);
        Multipliers.Add(multiplier);
        Bores.Add(false);
        Mins.Add(Vector3.Zero);
        Maxs.Add(Vector3.Zero);
        Filled.Add(false);
        return Kinds.Count - 1;
    }

    // The nearest mod model above a mesh owns it, so a light on a handguard rail counts as the light, not the handguard.
    private static int FindOwner(Transform transform, Transform root)
    {
        for (Transform current = transform; current != null && current != root; current = current.parent)
        {
            if (Owners.TryGetValue(current, out int owner))
            {
                return owner;
            }
        }

        return 0;
    }

    private static void Encapsulate(int part, Bounds bounds, in Affine toRoot)
    {
        Vector3 c = bounds.m_Center.ToNumerics();
        Vector3 e = bounds.m_Extents.ToNumerics();
        Corners[0] = new Vector3(c.X - e.X, c.Y - e.Y, c.Z - e.Z);
        Corners[1] = new Vector3(c.X + e.X, c.Y - e.Y, c.Z - e.Z);
        Corners[2] = new Vector3(c.X - e.X, c.Y + e.Y, c.Z - e.Z);
        Corners[3] = new Vector3(c.X + e.X, c.Y + e.Y, c.Z - e.Z);
        Corners[4] = new Vector3(c.X - e.X, c.Y - e.Y, c.Z + e.Z);
        Corners[5] = new Vector3(c.X + e.X, c.Y - e.Y, c.Z + e.Z);
        Corners[6] = new Vector3(c.X - e.X, c.Y + e.Y, c.Z + e.Z);
        Corners[7] = new Vector3(c.X + e.X, c.Y + e.Y, c.Z + e.Z);

        Vector3 min = toRoot.Point(Corners[0]);
        Vector3 max = min;
        for (int i = 1; i < Corners.Length; i++)
        {
            Vector3 p = toRoot.Point(Corners[i]);
            min = Vector3.Min(min, p);
            max = Vector3.Max(max, p);
        }

        if (Filled[part])
        {
            min = Vector3.Min(min, Mins[part]);
            max = Vector3.Max(max, Maxs[part]);
        }

        Mins[part] = min;
        Maxs[part] = max;
        Filled[part] = true;
    }

    // Custom meshes sometimes carry a far-off pivot or huge unused geometry; such boxes would swallow whole players.
    private static int DropBrokenBoxes(StringBuilder dump)
    {
        int dropped = 0;
        for (int i = 0; i < Kinds.Count; i++)
        {
            if (!Filled[i])
            {
                continue;
            }

            Vector3 size = Maxs[i] - Mins[i];
            bool tooBig = size.X > MaxBoxSize || size.Y > MaxBoxSize || size.Z > MaxBoxSize;
            bool degenerate = size.X < MinBoxSize && size.Y < MinBoxSize && size.Z < MinBoxSize;
            if (tooBig || degenerate)
            {
                Filled[i] = false;
                dropped++;
                dump?.AppendLine(Inv($"  dropped part #{i} ({Kinds[i]}): {(tooBig ? "too big" : "degenerate")}, size {size.X:F3} x {size.Y:F3} x {size.Z:F3} m"));
            }
        }

        return dropped;
    }

    // Muzzle devices and gas blocks count as barrel parts but don't cover the bore: AK-family guns have the barrel built
    // into the receiver, and without a bore box the exposed barrel behind the muzzle device counted as receiver.
    private static bool HasBore()
    {
        for (int i = 0; i < Kinds.Count; i++)
        {
            if (Filled[i] && Bores[i])
            {
                return true;
            }
        }

        return false;
    }

    // Integrated barrels have no item of their own: carve a bore box out of the receiver, running back from the muzzle
    // along the receiver's longest axis.
    private static void AddFireportBarrel(Vector3 fireport)
    {
        Vector3 receiverMin = Mins[0];
        Vector3 receiverMax = Maxs[0];
        Vector3 size = receiverMax - receiverMin;
        int axis = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
        float center = (receiverMin[axis] + receiverMax[axis]) * 0.5f;
        float back = center >= fireport[axis] ? 1f : -1f;
        float length = Math.Clamp(size[axis] * BarrelLengthShare, BarrelMinLength, BarrelMaxLength);
        float cross = MathF.Min(size[(axis + 1) % 3], size[(axis + 2) % 3]);
        float radius = Math.Clamp(cross * BarrelRadiusShare, BarrelMinRadius, BarrelMaxRadius);

        Vector3 min = fireport - new Vector3(radius, radius, radius);
        Vector3 max = fireport + new Vector3(radius, radius, radius);
        float end = fireport[axis] + back * length;
        min[axis] = MathF.Min(fireport[axis], end);
        max[axis] = MathF.Max(fireport[axis], end);

        int part = AddPart(PartKind.Barrel);
        Mins[part] = min;
        Maxs[part] = max;
        Filled[part] = true;
    }

    private static PartModel ToModel(ModelFallback fallbacks)
    {
        int count = 0;
        for (int i = 0; i < Filled.Count; i++)
        {
            if (Filled[i])
            {
                count++;
            }
        }

        if (count == 0)
        {
            return null;
        }

        Vector3[] mins = new Vector3[count];
        Vector3[] maxs = new Vector3[count];
        PartKind[] kinds = new PartKind[count];
        float[] multipliers = new float[count];
        int next = 0;
        for (int i = 0; i < Filled.Count; i++)
        {
            if (!Filled[i])
            {
                continue;
            }

            mins[next] = Mins[i];
            maxs[next] = Maxs[i];
            kinds[next] = Kinds[i];
            multipliers[next] = Multipliers[i];
            next++;
        }

        return new PartModel(mins, maxs, kinds, multipliers, fallbacks);
    }
}
