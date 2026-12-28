using System;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Maths;
using DamageableWeapons.Client.Parts;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using UnityEngine;
using Vector3 = System.Numerics.Vector3;

namespace DamageableWeapons.Client.Targets;

// One gun model in the world. Owner is set only while a living player carries it (hands or back).
// The box model is built lazily, the first time something comes close, except for guns in hands.
internal sealed class TrackedGun
{
    private const float RoughRadius = 1.2f;
    private const float SphereMargin = 1.1f;

    internal TargetKind Kind;
    internal Player Owner;
    internal Weapon Weapon;
    internal Transform Root;
    internal ContainerCollectionView View;
    internal Transform Fireport;

    // Ground, back and corpse guns look up their slot map and fireport only when the model is built: most of them are
    // never shot, and the fireport search walks the whole model comparing bone names.
    internal bool LookupPending;
    internal LootItem Loot;
    internal Corpse Corpse;
    internal PlayerBody.SlotView BodySlot;

    internal Transform Reference;
    internal PartModel Model;
    internal bool ModelTried;
    internal ulong Hash;
    internal int HashFrame;

    internal Affine ToWorld;
    private Affine _toLocal;
    private bool _toLocalValid;
    internal Vector3 Center;
    internal float Radius;

    internal bool Static;
    internal bool Dead;
    internal long Cell;
    internal float SettleAt;
    internal bool Settling;

    internal float KindMultiplier => Kind switch
    {
        TargetKind.InHands => 1f,
        TargetKind.Slung => Settings.SlungMultiplier,
        _ => Settings.GroundMultiplier,
    };

    internal void Reset(Weapon weapon, Transform root, ContainerCollectionView view, Transform fireport)
    {
        Weapon = weapon;
        Root = root;
        View = view;
        Fireport = fireport;
        LookupPending = false;
        Reference = null;
        Model = null;
        ModelTried = false;
    }

    internal bool EnsureModel()
    {
        if (ModelTried)
        {
            return Model != null;
        }

        ModelTried = true;
        if (FeatureGuard.IsOff(Feature.Models) || Root == null)
        {
            return false;
        }

        try
        {
            Hash = BuildHash.Of(Weapon);
            if (Overrides.IsIgnored(Weapon))
            {
                return false;
            }

            if (LookupPending)
            {
                LookupPending = false;
                View ??= ViewOf(Root);
                Fireport = FindChild(Root, WeaponPrefab.BONE_FIREPORT);
            }

            Reference = PartModelBuilder.FindReference(Root, View, Fireport, Weapon);
            Model = PartModelBuilder.GetOrBuild(Weapon, Root, View, Reference, Fireport, Hash);
        }
        catch (Exception exception)
        {
            Model = null;
            FeatureGuard.Fail(Feature.Models, exception);
        }

        if (ModLog.IsOn(VerboseCategory.Targets))
        {
            ModLog.V(VerboseCategory.Targets, $"{Kind} {Names.Weapon(Weapon)} ({Names.Owner(this)}) boxes={Model?.Count ?? 0}");
        }

        return Model != null;
    }

    // Before the model exists the target is a rough sphere around the gun, big enough for any rifle.
    internal void Place()
    {
        if (Model != null && Reference != null)
        {
            ToWorld = Reference.localToWorldMatrix.ToAffine();
            _toLocalValid = false;
            Center = ToWorld.Point(Model.SphereCenter);
            Radius = Model.SphereRadius * ToWorld.MaxScale() * SphereMargin;
            return;
        }

        if (Loot != null && Loot._boundCollider != null)
        {
            Bounds bounds = Loot._boundCollider.bounds;
            Center = bounds.m_Center.ToNumerics();
            Radius = bounds.m_Extents.ToNumerics().Length() * SphereMargin;
            return;
        }

        Center = Root.position.ToNumerics();
        Radius = RoughRadius;
    }

    // Only needed once a bullet passes the sphere test, so the inverse is worked out then, not on every placement.
    internal Affine ToLocal
    {
        get
        {
            if (!_toLocalValid)
            {
                _toLocal = ToWorld.Inverse();
                _toLocalValid = true;
            }

            return _toLocal;
        }
    }

    // A gun whose slot map and fireport are found by EnsureModel; view may already be known (corpse gun in hands).
    internal void ResetLazy(Weapon weapon, Transform root, ContainerCollectionView view = null)
    {
        Reset(weapon, root, view, null);
        LookupPending = true;
    }

    private static ContainerCollectionView ViewOf(Transform root)
    {
        EFT.AssetsManager.AssetPoolObject poolObject = root.GetComponent<EFT.AssetsManager.AssetPoolObject>();
        return poolObject != null ? poolObject.ContainerCollectionView : null;
    }

    private static Transform FindChild(Transform parent, string name)
    {
        for (int i = 0; i < parent.childCount; i++)
        {
            Transform child = parent.GetChild(i);
            if (child.name == name)
            {
                return child;
            }

            Transform found = FindChild(child, name);
            if (found != null)
            {
                return found;
            }
        }

        return null;
    }

    internal bool IsValid() => Kind switch
    {
        TargetKind.Ground => Loot != null && Loot.gameObject.activeInHierarchy && Loot.Item == Weapon && Root != null,
        TargetKind.Corpse when BodySlot != null => Corpse != null && BodySlot.ContainedItem.Value == Weapon && Root != null && Root.gameObject.activeInHierarchy,
        TargetKind.Corpse => Corpse != null && Corpse.ItemInHands.Value == Weapon && Root != null,
        _ => Root != null,
    };
}
