using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.WeaponModding;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using BetterTacticalDevicesHandling.Client.Diagnostics;
using BetterTacticalDevicesHandling.Client.Inspect;
using static BetterTacticalDevicesHandling.Client.Patches.Constants.InspectShowPatch;

namespace BetterTacticalDevicesHandling.Client.Patches;

public class InspectShowPatch : ModulePatch
{
    private static readonly ProfileSection Section = Profiler.Section(ProfileInspectPanel);

    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(ItemSpecificationPanel), nameof(ItemSpecificationPanel.Show));

    [PatchPostfix]
    public static void PatchPostfix(ItemSpecificationPanel __instance, ItemContext itemContext)
    {
        WeaponPreview preview = __instance._weaponPreview;
        // Devices sit in slots: backpacks, rigs and other containers without slots never get a panel.
        if (itemContext.Item is CompoundItem item && item.Slots.Length > 0 && preview != null)
        {
            using (Section.Measure())
            {
                InspectPanel.Attach(__instance._itemLabels._previewPanel, preview, item);
            }
        }
    }
}

// Before the vanilla Close returns the preview to its pool.
public class InspectClosePatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(ItemSpecificationPanel), nameof(ItemSpecificationPanel.Close));

    [PatchPrefix]
    public static void PatchPrefix(ItemSpecificationPanel __instance)
    {
        InspectPanel.Detach(__instance._weaponPreview);
    }
}

// Runs right after the preview model is built and positioned.
public class PreviewBuiltPatch : ModulePatch
{
    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(WeaponPreview), nameof(WeaponPreview.SetPreviewMaskToChildrenLights));

    [PatchPostfix]
    public static void PatchPostfix(WeaponPreview __instance)
    {
        InspectPanel.OnModelBuilt(__instance);
    }
}
