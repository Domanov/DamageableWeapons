using System;
using System.Collections.Generic;
using DamageableWeapons.Client.Diagnostics;
using DamageableWeapons.Client.Targets;
using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace DamageableWeapons.Client.Bots;

// Makes a bot put away a gun that was shot out of action: second primary or pistol if it has one, melee otherwise.
// SAIN and the vanilla selector call the same BotWeaponSelector methods, so this works with and without SAIN.
internal static class BotSwitch
{
    private const float RetrySeconds = 1f;
    private const float GiveUpSeconds = 30f;

    private static readonly Dictionary<Player, Pending> Bots = new();
    private static readonly List<Player> Keys = new();

    // Bots that have nothing to switch to, or never got ready within GiveUpSeconds: RefreshHands sees them holding the
    // disabled gun every frame, so without this they would be queued again at once, all raid.
    private static readonly HashSet<Player> Settled = new();

    private enum Outcome
    {
        Switched,
        NotReady,
        Nothing,
    }

    private struct Pending
    {
        public float NextTry;
        public float GiveUpAt;
    }

    internal static void Disable(Player bot, Weapon weapon)
    {
        if (!Settings.BotSwitchDisabled || !DisabledWeapons.Add(weapon.Id))
        {
            return;
        }

        RaidStats.NoteDisabled();
        if (ModLog.IsOn(VerboseCategory.Bots))
        {
            ModLog.V(VerboseCategory.Bots, $"disabled {Names.Weapon(weapon)} ({Names.Owner(bot)}) dur={weapon.Repairable?.Durability:F1}");
        }

        Retry(bot);
    }

    // Also called while a bot holds a disabled gun again (another switch, e.g. an empty pistol, can bring it back out).
    internal static void Retry(Player bot)
    {
        if (!Settled.Contains(bot) && !Bots.ContainsKey(bot))
        {
            Bots[bot] = new Pending { NextTry = 0f, GiveUpAt = Time.time + GiveUpSeconds };
        }
    }

    // Every frame during a raid: the switch is refused while the bot reloads, changes weapons or is in its change
    // cooldown, so it's retried until the hands hold something else.
    internal static void Tick()
    {
        if (Bots.Count == 0 || FeatureGuard.IsOff(Feature.Bots))
        {
            return;
        }

        float now = Time.time;
        try
        {
            Keys.Clear();
            Keys.AddRange(Bots.Keys);
            foreach (Player bot in Keys)
            {
                Pending pending = Bots[bot];
                if (bot == null || !bot.HealthController.IsAlive || !HoldsDisabledGun(bot))
                {
                    Bots.Remove(bot);
                }
                else if (now >= pending.GiveUpAt)
                {
                    Bots.Remove(bot);
                    Settled.Add(bot);
                }
                else if (now >= pending.NextTry)
                {
                    Outcome outcome = TrySwitch(bot);
                    if (outcome == Outcome.NotReady)
                    {
                        pending.NextTry = now + RetrySeconds;
                        Bots[bot] = pending;
                    }
                    else
                    {
                        Bots.Remove(bot);
                        if (outcome == Outcome.Nothing)
                        {
                            Settled.Add(bot);
                        }
                    }
                }
            }
        }
        catch (Exception exception)
        {
            Bots.Clear();
            FeatureGuard.Fail(Feature.Bots, exception);
        }
    }

    internal static void Clear()
    {
        Bots.Clear();
        Settled.Clear();
    }

    private static bool HoldsDisabledGun(Player bot) =>
        bot.HandsController is Player.FirearmController controller && controller.Item != null && DisabledWeapons.Contains(controller.Item.Id);

    private static Outcome TrySwitch(Player bot)
    {
        BotWeaponSelector selector = bot.AIData?.BotOwner?.WeaponManager?.Selector;
        if (selector == null || selector.IsChanging)
        {
            return Outcome.NotReady;
        }

        // The selector only caches the guns of slots the bot type may use, so read the real equipment.
        InventoryEquipment equipment = bot.Equipment;
        Item second = equipment?.GetSlot(EquipmentSlot.SecondPrimaryWeapon).ContainedItem;
        Item holster = equipment?.GetSlot(EquipmentSlot.Holster).ContainedItem;
        bool hasGun = Usable(second) || Usable(holster);
        EquipmentSlot? slot = TrySlot(selector, EquipmentSlot.SecondPrimaryWeapon, second) ?? TrySlot(selector, EquipmentSlot.Holster, holster);
        bool melee = !hasGun && selector.CanChangeToMeleeWeapons && selector.TryChangeToSlot(EquipmentSlot.Scabbard, true, null);
        if (ModLog.IsOn(VerboseCategory.Bots))
        {
            string result = slot != null ? slot.ToString() : melee ? "melee" : hasGun ? "not ready, retrying" : "nothing to switch to";
            ModLog.V(VerboseCategory.Bots, $"switch away from disabled gun ({Names.Owner(bot)}): {result}");
        }

        if (slot != null || melee)
        {
            return Outcome.Switched;
        }

        return hasGun || selector.CanChangeToMeleeWeapons ? Outcome.NotReady : Outcome.Nothing;
    }

    private static bool Usable(Item item) => item is Weapon weapon && !DisabledWeapons.Contains(weapon.Id);

    // changeToMain = true skips the selector's per-slot permission (CanChangeToSecondWeapons / support weapons), which is
    // off for many scavs; the readiness, reload and cooldown checks still apply.
    private static EquipmentSlot? TrySlot(BotWeaponSelector selector, EquipmentSlot slot, Item item) =>
        Usable(item) && selector.TryChangeToSlot(slot, true, null) ? slot : null;
}
