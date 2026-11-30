using System;
using System.Text;
using Comfort.Common;
using DamageableWeapons.Client.Parts;
using DamageableWeapons.Client.Targets;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace DamageableWeapons.Client.Diagnostics;

// Rebuilds the model of the gun in your hands with details on (bypassing the cache) and writes it as one fenced block.
internal static class LayoutDump
{
    internal static void Run()
    {
        try
        {
            Player player = Singleton<GameWorld>.Instance?.MainPlayer;
            if (player?.HandsController is not Player.FirearmController controller || controller.CCV == null || controller.Item == null)
            {
                ModLog.Info($"Dump: no firearm in your hands");
                return;
            }

            Weapon weapon = controller.Item;
            StringBuilder text = new();
            text.AppendLine(FormattableString.Invariant($"=== {Plugin.Name} dump: {Names.Template(weapon)} ({weapon.TemplateId}, item {weapon.Id}) ==="));
            text.AppendLine(FormattableString.Invariant($"  build hash {BuildHash.Of(weapon):x16}, durability {weapon.Repairable?.Durability:F1}/{weapon.Repairable?.MaxDurability:F1}, slot views {controller.CCV.ContainerBones.Count}"));
            Transform fireport = controller.Fireport?.Original;
            Transform root = controller.CCV.GameObject.transform;
            Transform reference = PartModelBuilder.FindReference(root, controller.CCV, fireport, weapon);
            PartModelBuilder.Build(weapon, root, controller.CCV, reference, fireport, text);
            text.Append("=== end ===");
            ModLog.Info($"{text}");
        }
        catch (Exception exception)
        {
            FeatureGuard.Fail(Feature.Debug, exception);
        }
    }
}
