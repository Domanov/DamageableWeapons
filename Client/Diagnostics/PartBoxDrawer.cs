using System;
using DamageableWeapons.Client.Parts;
using DamageableWeapons.Client.Targets;
using UnityEngine;
using UnityEngine.Rendering;
using static DamageableWeapons.Client.Diagnostics.Constants.PartBoxDrawer;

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
            Camera.onPostRender += Draw;
        }
        else
        {
            Camera.onPostRender -= Draw;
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
        GL.PushMatrix();
        GL.MultMatrix(target.ToWorld);
        GL.Begin(GL.LINES);
        for (int p = 0; p < model.Count; p++)
        {
            GL.Color(Colors[(int)model.Kinds[p]]);
            Box(model.Mins[p], model.Maxs[p]);
        }

        GL.End();
        GL.PopMatrix();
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

    private static void Box(Vector3 min, Vector3 max)
    {
        Vector3 a = new(min.x, min.y, min.z);
        Vector3 b = new(max.x, min.y, min.z);
        Vector3 c = new(max.x, max.y, min.z);
        Vector3 d = new(min.x, max.y, min.z);
        Vector3 e = new(min.x, min.y, max.z);
        Vector3 f = new(max.x, min.y, max.z);
        Vector3 g = new(max.x, max.y, max.z);
        Vector3 h = new(min.x, max.y, max.z);
        Line(a, b); Line(b, c); Line(c, d); Line(d, a);
        Line(e, f); Line(f, g); Line(g, h); Line(h, e);
        Line(a, e); Line(b, f); Line(c, g); Line(d, h);
    }

    private static void Line(Vector3 from, Vector3 to)
    {
        GL.Vertex(from);
        GL.Vertex(to);
    }
}
