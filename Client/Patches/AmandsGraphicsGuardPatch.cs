using System;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using SPT.Reflection.Patching;
using static BetterTacticalDevicesHandling.Client.Patches.Constants.AmandsGraphicsGuardPatch;

namespace BetterTacticalDevicesHandling.Client.Patches;

// Amands's Graphics 1.8.0 postfixes TacticalComboVisualController.UpdateBeams and reads the field "light_0", which is
// "_lights" in this game version. The null array throws out of UpdateBeams, which ends Firearms.UpdateBeams' loop after
// the first device: every other device changes state but never draws. Swallowing it lets the loop carry on.
public class AmandsGraphicsGuardPatch : ModulePatch
{
    private static bool _logged;

    public static MethodBase Target() =>
        Chainloader.PluginInfos.ContainsKey(GuidAmandsGraphics)
            ? AccessTools.Method(AccessTools.TypeByName(TypeAmandsBeamsPatch), MethodAmandsBeamsPostfix)
            : null;

    protected override MethodBase GetTargetMethod() => Target();

    [PatchFinalizer]
    public static Exception PatchFinalizer(Exception __exception)
    {
        if (__exception != null && !_logged)
        {
            _logged = true;
            Plugin.Log.LogWarning($"Amands's Graphics device light patch failed, devices keep drawing without its flashlight range: {__exception.Message}");
        }

        return null;
    }
}
