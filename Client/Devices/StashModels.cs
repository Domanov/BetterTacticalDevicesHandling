using System.Collections.Generic;
using EFT.InventoryLogic;
using UnityEngine;

namespace BetterTacticalDevicesHandling.Client.Devices;

// Hideout models of stash items (weapon rack, stands) come from ObjectsFactory.CreateItemAsync, which points each
// controller's LightMod at the item's own LightComponent and draws the beams once; nothing redraws them later.
internal static class StashModels
{
    public static void RefreshBeams(IEnumerable<string> itemIds, Transform skip)
    {
        HashSet<string> ids = new HashSet<string>(itemIds);
        foreach (TacticalComboVisualController visual in Object.FindObjectsOfType<TacticalComboVisualController>())
        {
            LightComponent light = visual.LightMod;
            if (light != null && ids.Contains(light.Item.Id) && (skip == null || !visual.transform.IsChildOf(skip)))
            {
                visual.UpdateBeams(false);
            }
        }
    }
}
