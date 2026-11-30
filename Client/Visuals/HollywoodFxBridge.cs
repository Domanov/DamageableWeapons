using System;
using System.Linq.Expressions;
using System.Reflection;
using BepInEx.Bootstrap;
using DamageableWeapons.Client.Diagnostics;
using EFT.Ballistics;
using HarmonyLib;
using UnityEngine;
using static DamageableWeapons.Client.Visuals.Constants.HollywoodFxBridge;

namespace DamageableWeapons.Client.Visuals;

// HollywoodFX replaces the game's impact particles (it empties the vanilla particle systems) and plays its own from a
// prefix on Effects.Emit(material, ...). Gun hits use AddEffectEmit to avoid the world decal, which skips that prefix,
// so the same two calls the prefix makes are made here: ImpactStatic.Kinetics.Update(...) and
// Singleton<ImpactController>.Instance.Emit(Kinetics). HollywoodFX normally fills Kinetics.Bullet from the shot the
// game is handling; a gun hit can come before any such shot (Bullet.Info still null, an exception inside HollywoodFX),
// so the bullet data is filled from the shot that hit the gun first. HollywoodFX stays an optional dependency: its members are found
// by name once and compiled into delegates, so a hit costs no reflection or boxing.
internal static class HollywoodFxBridge
{
    private static bool _resolved;
    private static Func<object> _kinetics;
    private static Func<object> _controller;
    private static Func<bool> _isHideout;
    private static Action<object, MaterialType, Vector3, Vector3, bool> _update;
    private static Action<object, object> _emit;
    private static Func<object, object> _bullet;
    private static Action<object, Shot> _bulletUpdate;

    internal static bool Available => Resolve();

    internal static void Emit(Shot shot, MaterialType material, Vector3 position, Vector3 normal)
    {
        if (!Resolve() || (_isHideout != null && _isHideout()))
        {
            return;
        }

        object controller = _controller();
        object kinetics = _kinetics();
        if (controller == null || kinetics == null)
        {
            return;
        }

        object bullet = _bullet(kinetics);
        if (bullet == null)
        {
            return;
        }

        _bulletUpdate(bullet, shot);
        _update(kinetics, material, position, normal, true);
        _emit(controller, kinetics);
    }

    private static bool Resolve()
    {
        if (_resolved)
        {
            return _emit != null;
        }

        _resolved = true;
        if (!Chainloader.PluginInfos.ContainsKey(Client.Constants.Plugin.GuidHollywoodFx))
        {
            return false;
        }

        try
        {
            Type controllerType = AccessTools.TypeByName(TypeImpactController);
            Type kineticsType = AccessTools.TypeByName(TypeImpactKinetics);
            FieldInfo kinetics = AccessTools.Field(AccessTools.TypeByName(TypeImpactStatic), FieldKinetics);
            MethodInfo update = AccessTools.Method(kineticsType, MethodUpdate, new[] { typeof(MaterialType), typeof(Vector3), typeof(Vector3), typeof(bool) });
            PropertyInfo controller = AccessTools.Property(typeof(Comfort.Common.Singleton<>).MakeGenericType(controllerType), PropertyInstance);
            MethodInfo emit = AccessTools.Method(controllerType, MethodEmit, new[] { kineticsType });
            Type bulletType = AccessTools.TypeByName(TypeBulletKinetics);
            FieldInfo bullet = AccessTools.Field(kineticsType, FieldBullet);
            MethodInfo bulletUpdate = AccessTools.Method(bulletType, MethodUpdate, new[] { typeof(Shot) });
            Type hideoutType = AccessTools.TypeByName(TypeGameWorldAwakePrefixPatch);
            FieldInfo hideout = hideoutType != null ? AccessTools.Field(hideoutType, FieldIsHideout) : null;
            if (kinetics == null || update == null || controller == null || emit == null || bullet == null || bulletUpdate == null)
            {
                ModLog.Warn($"HollywoodFX: impact API not found (different version?), gun hits use the game's own effects");
                return false;
            }

            _kinetics = Expression.Lambda<Func<object>>(Expression.Convert(Expression.Field(null, kinetics), typeof(object))).Compile();
            _controller = Expression.Lambda<Func<object>>(Expression.Convert(Expression.Property(null, controller), typeof(object))).Compile();
            _isHideout = hideout != null && hideout.FieldType == typeof(bool) ? Expression.Lambda<Func<bool>>(Expression.Field(null, hideout)).Compile() : null;

            ParameterExpression target = Expression.Parameter(typeof(object));
            ParameterExpression material = Expression.Parameter(typeof(MaterialType));
            ParameterExpression position = Expression.Parameter(typeof(Vector3));
            ParameterExpression normal = Expression.Parameter(typeof(Vector3));
            ParameterExpression visible = Expression.Parameter(typeof(bool));
            _update = Expression.Lambda<Action<object, MaterialType, Vector3, Vector3, bool>>(
                Expression.Call(Expression.Convert(target, kineticsType), update, material, position, normal, visible),
                target, material, position, normal, visible).Compile();

            _bullet = Expression.Lambda<Func<object, object>>(
                Expression.Convert(Expression.Field(Expression.Convert(target, kineticsType), bullet), typeof(object)), target).Compile();

            ParameterExpression shotArg = Expression.Parameter(typeof(Shot));
            _bulletUpdate = Expression.Lambda<Action<object, Shot>>(
                Expression.Call(Expression.Convert(target, bulletType), bulletUpdate, shotArg), target, shotArg).Compile();

            ParameterExpression kineticsArg = Expression.Parameter(typeof(object));
            _emit = Expression.Lambda<Action<object, object>>(
                Expression.Call(Expression.Convert(target, controllerType), emit, Expression.Convert(kineticsArg, kineticsType)),
                target, kineticsArg).Compile();

            return true;
        }
        catch (Exception exception)
        {
            _emit = null;
            ModLog.Warn($"HollywoodFX: impact API could not be bound, gun hits use the game's own effects: {exception.Message}");
            return false;
        }
    }
}
