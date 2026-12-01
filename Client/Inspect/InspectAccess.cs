using System.Collections.Generic;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using BetterTacticalDevicesHandling.Client.Devices;

namespace BetterTacticalDevicesHandling.Client.Inspect;

internal enum InspectAccess
{
    Hidden,
    // In raid, own weapon not in hands or own helmet not worn: only the hands controller and the head lights sync
    // light changes to Fika, so it stays read-only.
    Locked,
    InHands,
    // In raid, a worn helmet: switched through the head-light path.
    Worn,
    // Out of raid or in the hideout: changed locally and saved through the server route.
    Stash
}

internal static class InspectAccessRules
{
    public static InspectAccess For(CompoundItem item)
    {
        if (!Singleton<GameWorld>.Instantiated || Singleton<GameWorld>.Instance is HideoutGameWorld)
        {
            return item.Owner is InventoryController ? InspectAccess.Stash : InspectAccess.Hidden;
        }

        Player player = Singleton<GameWorld>.Instance.MainPlayer;
        if (player == null)
        {
            return InspectAccess.Hidden;
        }

        if (item is Weapon && player.HandsController is Player.FirearmController firearm && firearm.Item == item)
        {
            return InspectAccess.InHands;
        }

        if (!(item is Weapon) && IsWorn(player, item))
        {
            return InspectAccess.Worn;
        }

        return ReferenceEquals(item.Owner, player.InventoryController) ? InspectAccess.Locked : InspectAccess.Hidden;
    }

    // Worn means the game drives one of its devices as a head light.
    private static bool IsWorn(Player player, CompoundItem item)
    {
        IEnumerable<TacticalComboVisualController> controllers = HelmetLights.Controllers(player);
        if (controllers == null)
        {
            return false;
        }

        foreach (TacticalComboVisualController visual in controllers)
        {
            if (visual != null && visual.LightMod != null && IsPartOf(visual.LightMod.Item, item))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsPartOf(Item device, CompoundItem item)
    {
        foreach (Slot slot in item.AllSlots)
        {
            if (slot.ContainedItem == device)
            {
                return true;
            }
        }

        return false;
    }
}
