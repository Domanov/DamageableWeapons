using System;
using DamageableWeapons.Client.Maths;
using DamageableWeapons.Client.Parts;
using DamageableWeapons.Client.Targets;
using UnityEngine;
using UnityEngine.Rendering;
using static DamageableWeapons.Client.Diagnostics.Constants.PartBoxDrawer;
using Vector3 = System.Numerics.Vector3;

namespace DamageableWeapons.Client.Diagnostics;

// Debug view: GL lines over every tracked gun, drawn through walls so hidden guns can be checked too.
internal static class PartBoxDrawer
{
    private static readonly Color[] Colors =
    {
        new(1f, 0.85f, 0.1f),
        new(1f, 0.2f, 0.2f),
        new(0.2f, 0.9f, 0.3f),
        new(0.3f, 0.6f, 1f),
        new(0.8f, 0.4f, 1f),
        new(0.6f, 0.6f, 0.6f),
    };

    private static Material _material;
    private static bool _subscribed;

    internal static void SetEnabled(bool enabled)
    {
        if (enabled == _subscribed)
        {
            return;
        }

        _subscribed = enabled;
        if (enabled)
        {
            Camera.onPostRender += (Camera.CameraCallback)Draw;
        }
        else
        {
            Camera.onPostRender -= (Camera.CameraCallback)Draw;
        }
    }

    private static void Draw(Camera camera)
    {
        if (!Raid.Active || camera != Camera.main || FeatureGuard.IsOff(Feature.Debug))
        {
            return;
        }

        try
        {
            WeaponTargets.EnsureFresh();
            if (!EnsureMaterial())
            {
                return;
            }

            _material.SetPass(0);
            foreach (TrackedGun target in WeaponTargets.Dynamic)
            {
                DrawTarget(target);
            }

            foreach (TrackedGun target in StaticGrid.All)
            {
                DrawTarget(target);
            }
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Debug, exception);
        }
    }

    // Drawing builds lazily-built models on purpose: the debug view should show every gun's boxes, not only shot ones.
    private static void DrawTarget(TrackedGun target)
    {
        if (target.Dead || target.Root == null)
        {
            return;
        }

        if (target.Model == null)
        {
            if (!target.EnsureModel())
            {
                return;
            }

            target.Place();
        }

        PartModel model = target.Model;
        GL.Begin(GL.LINES);
        for (int p = 0; p < model.Count; p++)
        {
            GL.Color(Colors[(int)model.Kinds[p]]);
            Box(target.ToWorld, model.Mins[p], model.Maxs[p]);
        }

        GL.End();
    }

    private static bool EnsureMaterial()
    {
        if (_material != null)
        {
            return true;
        }

        Shader shader = Shader.Find(ShaderInternalColored);
        if (shader == null)
        {
            return false;
        }

        _material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        _material.SetInt(ShaderPropertyZTest, (int)CompareFunction.Always);
        _material.SetInt(ShaderPropertyZWrite, 0);
        _material.SetInt(ShaderPropertyCull, (int)CullMode.Off);
        return true;
    }

    private static void Box(in Affine toWorld, Vector3 min, Vector3 max)
    {
        Vector3 a = toWorld.Point(new Vector3(min.X, min.Y, min.Z));
        Vector3 b = toWorld.Point(new Vector3(max.X, min.Y, min.Z));
        Vector3 c = toWorld.Point(new Vector3(max.X, max.Y, min.Z));
        Vector3 d = toWorld.Point(new Vector3(min.X, max.Y, min.Z));
        Vector3 e = toWorld.Point(new Vector3(min.X, min.Y, max.Z));
        Vector3 f = toWorld.Point(new Vector3(max.X, min.Y, max.Z));
        Vector3 g = toWorld.Point(new Vector3(max.X, max.Y, max.Z));
        Vector3 h = toWorld.Point(new Vector3(min.X, max.Y, max.Z));
        Line(a, b); Line(b, c); Line(c, d); Line(d, a);
        Line(e, f); Line(f, g); Line(g, h); Line(h, e);
        Line(a, e); Line(b, f); Line(c, g); Line(d, h);
    }

    private static void Line(Vector3 from, Vector3 to)
    {
        GL.Vertex3(from.X, from.Y, from.Z);
        GL.Vertex3(to.X, to.Y, to.Z);
    }
}
