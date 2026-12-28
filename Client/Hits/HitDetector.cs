using System;
using System.Collections.Generic;
using System.Text;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Maths;
using DamageableWeapons.Client.Network;
using DamageableWeapons.Client.Parts;
using DamageableWeapons.Client.Targets;
using DamageableWeapons.Client.Visuals;
using EFT.Ballistics;
using EFT.InventoryLogic;
using Random = UnityEngine.Random;
using Vector3 = System.Numerics.Vector3;

namespace DamageableWeapons.Client.Hits;

// Runs for every simulation step of every projectile. The common case (nothing near the segment) leaves after two box
// tests; everything that costs more than a few comparisons happens only after a target's sphere is hit.
// Guns crossed in one step are handled nearest first, because a gun that stops the bullet shields everything behind it.
internal static class HitDetector
{
    private const int MaxCandidates = 8;
    private const float Epsilon = 1e-6f;

    private static readonly List<TrackedGun> Nearby = new();
    private static readonly Candidate[] Candidates = new Candidate[MaxCandidates];
    private static int _candidateCount;

    private struct Candidate
    {
        public TrackedGun Target;
        public Vector3 LocalFrom;
        public Vector3 LocalDelta;
        public float Enter;
        public int Part;
        public int Axis;
    }

    // True when a gun stopped the bullet; stopPoint is where, in world space.
    internal static bool OnSegment(Shot shot, Vector3 from, Vector3 to, bool collided, out Vector3 stopPoint)
    {
        stopPoint = default;
        PerfCounters.Segments++;
        WeaponTargets.EnsureFresh();

        // A bullet stopped by a wall must not hit a gun behind it.
        if (collided)
        {
            to = shot.HitPoint.ToNumerics();
        }

        Vector3 min = Vector3.Min(from, to);
        Vector3 max = Vector3.Max(from, to);
        _candidateCount = 0;
        List<TrackedGun> dynamic = WeaponTargets.Dynamic;
        if (dynamic.Count > 0 && SegmentMath.AabbOverlap(min, max, WeaponTargets.DynamicMin, WeaponTargets.DynamicMax))
        {
            for (int i = 0; i < dynamic.Count; i++)
            {
                TestSphere(shot, from, to, dynamic[i]);
            }
        }

        // Left over only if the last pass threw.
        Nearby.Clear();
        StaticGrid.Query(min, max, Nearby);
        for (int i = 0; i < Nearby.Count; i++)
        {
            TestSphere(shot, from, to, Nearby[i]);
        }

        Nearby.Clear();
        if (_candidateCount == 0)
        {
            return false;
        }

        SortByEnter();
        bool stopped = false;
        for (int i = 0; i < _candidateCount && !stopped; i++)
        {
            stopped = Hit(shot, from, to, ref Candidates[i], out stopPoint);
        }

        Array.Clear(Candidates, 0, _candidateCount);
        _candidateCount = 0;
        return stopped;
    }

    private static void TestSphere(Shot shot, Vector3 from, Vector3 to, TrackedGun target)
    {
        if (!target.Dead && SegmentMath.SegmentHitsSphere(from, to, target.Center, target.Radius))
        {
            PerfCounters.BroadPasses++;
            TestTarget(shot, from, to, target);
        }
    }

    private static void TestTarget(Shot shot, Vector3 from, Vector3 to, TrackedGun target)
    {
        if (shot.BulletMassGram <= 0f || _candidateCount == MaxCandidates)
        {
            return;
        }

        // A bullet starts inside its shooter's own barrel, so the shooter's guns are skipped for bullets; grenade fragments
        // carry the thrower's id too, but a grenade can damage its thrower's guns.
        if (target.Owner != null
            && ((shot.PlayerRaidId == target.Owner.RaidId && SourceOf(shot) == HitSource.Bullet) || (target.Owner.IsYourPlayer && !Settings.AffectMainPlayer)))
        {
            return;
        }

        if (HitDedup.Seen(shot, target.Weapon))
        {
            return;
        }

        if (target.Static && !target.IsValid())
        {
            WeaponTargets.Remove(target);
            return;
        }

        // Lazily built targets were placed as a rough sphere; place the real boxes before testing them.
        if (target.Model == null)
        {
            if (!target.EnsureModel())
            {
                return;
            }

            target.Place();
        }

        PerfCounters.NarrowTests++;
        Affine toLocal = target.ToLocal;
        Vector3 a = toLocal.Point(from);
        Vector3 d = toLocal.Point(to) - a;
        PartModel model = target.Model;

        int best = -1;
        int bestAxis = -1;
        float bestMultiplier = -1f;
        float bestEnter = float.MaxValue;
        for (int p = 0; p < model.Count; p++)
        {
            if (!SegmentMath.SegmentHitsBox(a, d, model.Mins[p], model.Maxs[p], out float enter, out int axis))
            {
                continue;
            }

            // A bullet through the handguard also goes through the barrel inside it: the most critical part decides.
            float multiplier = model.Multiplier(p);
            if (multiplier > bestMultiplier || (multiplier == bestMultiplier && enter < bestEnter))
            {
                best = p;
                bestAxis = axis;
                bestMultiplier = multiplier;
                bestEnter = enter;
            }
        }

        if (best >= 0)
        {
            Candidates[_candidateCount++] = new Candidate
            {
                Target = target, LocalFrom = a, LocalDelta = d, Enter = bestEnter, Part = best, Axis = bestAxis,
            };
        }
    }

    private static void SortByEnter()
    {
        for (int i = 1; i < _candidateCount; i++)
        {
            Candidate current = Candidates[i];
            int j = i - 1;
            while (j >= 0 && Candidates[j].Enter > current.Enter)
            {
                Candidates[j + 1] = Candidates[j];
                j--;
            }

            Candidates[j + 1] = current;
        }
    }

    // The segment parameter is the same in local and world space (the transform is affine), so the world entry point
    // comes straight from it.
    private static bool Hit(Shot shot, Vector3 from, Vector3 to, ref Candidate hit, out Vector3 point)
    {
        TrackedGun target = hit.Target;
        PartModel model = target.Model;
        PartKind kind = model.Kinds[hit.Part];
        Vector3 d = hit.LocalDelta;
        point = from + (to - from) * hit.Enter;
        Vector3 localNormal = hit.Axis < 0 ? -SegmentMath.Direction(d) : Axis(hit.Axis, d[hit.Axis] > 0f ? -1f : 1f);
        Vector3 normal = SegmentMath.Direction(target.ToWorld.Direction(localNormal));

        HitDedup.Remember(shot, target.Weapon);
        if (ModLog.IsOn(VerboseCategory.Hits))
        {
            LogGeometry(target, model, hit.LocalFrom, d, hit.Part, hit.Enter);
        }

        HitSource source = SourceOf(shot);
        float penetration = shot.PenetrationPower;
        if (NetLink.Decides(shot, source, target.Owner))
        {
            Damage(shot, target, kind, source, d, hit.Axis, model.Multiplier(hit.Part));
        }

        ImpactEffects.Play(target, kind, point, normal, SegmentMath.Direction(to - from));
        ArmorOutcome armor = ShotArmor.Apply(shot, kind);
        if (armor.Stopped || armor.DamageFactor < 1f)
        {
            RaidStats.NoteArmor(armor.Stopped);
            if (ModLog.IsOn(VerboseCategory.Hits) && armor.Stopped)
            {
                ModLog.V(VerboseCategory.Hits, $"{Names.Weapon(target.Weapon)} {kind} stopped the {source} (pen {penetration:F0})");
            }
            else if (ModLog.IsOn(VerboseCategory.Hits))
            {
                ModLog.V(VerboseCategory.Hits, $"{Names.Weapon(target.Weapon)} {kind} slowed the {source}: pen {penetration:F0}→{shot.PenetrationPower:F0}, damage x{armor.DamageFactor:F2}");
            }
        }

        return armor.Stopped;
    }

    // Only on the machine that decides this hit (see NetLink); every machine still plays the effects and runs the armor.
    private static void Damage(Shot shot, TrackedGun target, PartKind kind, HitSource source, Vector3 d, int axis, float partMultiplier)
    {
        HitInput input = new()
        {
            Fragment = source == HitSource.Fragment,
            Damage = shot.Damage,
            MassGram = shot.BulletMassGram,
            SpeedSqr = shot.VelocitySqrMagnitude,
            Penetration = shot.PenetrationPower,
            Cosine = SegmentMath.EntryCosine(d, axis),
            PartMultiplier = partMultiplier * target.KindMultiplier,
            SpreadRoll = Random.value,
            IgnoreRoll = Random.value,
        };
        HitOutcome outcome = HitDamage.Compute(in input, in Settings.Formula);
        PendingHits.Add(target, kind, source, shot.Ammo, in outcome);
    }

    private static Vector3 Axis(int axis, float sign) => axis switch
    {
        0 => new Vector3(sign, 0f, 0f),
        1 => new Vector3(0f, sign, 0f),
        _ => new Vector3(0f, 0f, sign),
    };

    // Positions in the gun's reference space, in cm: where the bullet entered the winning box, how far the segment passes
    // from each barrel box's centre, and the barrel boxes themselves. Shows directly whether a "barrel" shot missed the box.
    private static void LogGeometry(TrackedGun target, PartModel model, Vector3 a, Vector3 d, int best, float enter)
    {
        StringBuilder text = new();
        for (int p = 0; p < model.Count; p++)
        {
            if (model.Kinds[p] != PartKind.Barrel)
            {
                continue;
            }

            Vector3 center = (model.Mins[p] + model.Maxs[p]) * 0.5f;
            Vector3 size = model.Maxs[p] - model.Mins[p];
            float t = Math.Clamp(Vector3.Dot(center - a, d) / MathF.Max(d.LengthSquared(), Epsilon), 0f, 1f);
            float miss = Vector3.Distance(a + d * t, center);
            text.Append(FormattableString.Invariant($" barrel#{p} c={Cm(center)} size={Cm(size)} pass={miss * 100f:F1}cm;"));
        }

        Vector3 entry = a + d * enter;
        ModLog.V(VerboseCategory.Hits, $"geometry {Names.Weapon(target.Weapon)}: hit {model.Kinds[best]}#{best} at {Cm(entry)} dir={Cm(SegmentMath.Direction(d) * 0.01f)}{text}");
    }

    private static string Cm(Vector3 v) => FormattableString.Invariant($"({v.X * 100f:F1},{v.Y * 100f:F1},{v.Z * 100f:F1})");

    // Explosion fragments get a fragment number and have no parent shot (a bullet breaking up in a body does have one).
    // Shotgun pellets also get one (pellet index x 2, BallisticsCalculator.CreateMultiProjectileShot) but come from
    // multi-projectile ammo; grenade shrapnel has none.
    private static HitSource SourceOf(Shot shot) =>
        shot.Weapon is ThrowWeap or GrenadeLauncher
        || (shot.FragmentIndex != 0 && shot.Parent == null && shot.Ammo is not Ammo { ProjectileCount: > 1 })
            ? HitSource.Fragment
            : HitSource.Bullet;
}
