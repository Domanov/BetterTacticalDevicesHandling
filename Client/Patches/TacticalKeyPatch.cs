using System.Reflection;
using EFT;
using EFT.InputSystem;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
using BetterTacticalDevicesHandling.Client.Devices;
using BetterTacticalDevicesHandling.Client.Diagnostics;
using static BetterTacticalDevicesHandling.Client.Patches.Constants.TacticalKeyPatch;

namespace BetterTacticalDevicesHandling.Client.Patches;

// Runs for every command the player sends, so the command is checked before anything else.
public class TacticalKeyPatch : ModulePatch
{
    private static readonly ProfileSection Section = Profiler.Section(ProfileCommandCheck);

    protected override MethodBase GetTargetMethod() =>
        AccessTools.Method(typeof(FirearmHandsInputTranslator), nameof(FirearmHandsInputTranslator.TranslateCommand));

    [PatchPrefix]
    public static bool PatchPrefix(FirearmHandsInputTranslator __instance, ECommand command, ref InputNode.ETranslateResult __result)
    {
        using (Section.Measure())
        {
            if (command != ECommand.ToggleTacticalDevice || !Plugin.TacticalKeyRestores.Value || !TacticalKeySwitch.Toggle(__instance))
            {
                return true;
            }

            __result = InputNode.ETranslateResult.Ignore;
            return false;
        }
    }
}
