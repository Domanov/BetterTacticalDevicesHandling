using System.Reflection;
using EFT;
using HarmonyLib;
using SPT.Reflection.Patching;
using BetterTacticalDevicesHandling.Client.Devices;
using BetterTacticalDevicesHandling.Client.Diagnostics;
using static BetterTacticalDevicesHandling.Client.Patches.Constants.FirearmsBeamsPatch;

namespace BetterTacticalDevicesHandling.Client.Patches;

// Every light change (own player, Fika's observed players) ends in Firearms.UpdateBeams.
public class FirearmsBeamsPatch : ModulePatch
{
    private static readonly ProfileSection Section = Profiler.Section(ProfileBeamRefresh);

    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(Firearms), nameof(Firearms.UpdateBeams));

    [PatchPostfix]
    public static void PatchPostfix(Firearms __instance)
    {
        using (Section.Measure())
        {
            MissedBeams.Refresh(__instance);
        }

        if (VerboseLog.Enabled && __instance.Player != null && __instance.Player.IsYourPlayer
            && __instance.Player.HandsController is Player.FirearmController firearm && firearm.Firearms == __instance)
        {
            DeviceDiagnostics.Log(__instance, firearm.Item, "beams refreshed");
        }
    }
}
