using System.Reflection;
using EFT;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using BetterTacticalDevicesHandling.Client.Devices;
using BetterTacticalDevicesHandling.Client.Diagnostics;
using static BetterTacticalDevicesHandling.Client.Patches.Constants.BeamsUpdatedPatch;

namespace BetterTacticalDevicesHandling.Client.Patches;

// Every light change ends in Firearms.UpdateBeams, which IL2CPP inlines into this method, its only caller.
public class BeamsUpdatedPatch : ModulePatch
{
    private static readonly ProfileSection Section = Profiler.Section(ProfileBeamRefresh);

    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(Player.FirearmController.FirearmOperation), nameof(Player.FirearmController.FirearmOperation.SetLightsState));

    [PatchPostfix]
    public static void PatchPostfix(Player.FirearmController.FirearmOperation __instance)
    {
        Firearms firearms = __instance.Firearms;
        using (Section.Measure())
        {
            MissedBeams.Refresh(firearms);
        }

        if (VerboseLog.Enabled && firearms.Player != null && firearms.Player.IsYourPlayer
            && firearms.Player.HandsController is Player.FirearmController firearm && firearm.Firearms == firearms)
        {
            DeviceDiagnostics.Log(firearms, firearm.Item, "beams refreshed");
        }
    }
}
