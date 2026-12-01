using System.Collections.Generic;
using EFT;
using EFT.InventoryLogic;
using HarmonyLib;
using static BetterTacticalDevicesHandling.Client.Devices.Constants.HelmetLights;

namespace BetterTacticalDevicesHandling.Client.Devices;

// Helmet devices go through the same calls as the head light key (Player.SwitchHeadLights), which sets every helmet
// device itself: here only one device changes, then the packet (Fika sends all helmet states) and the animation, whose
// coroutine updates the beams.
internal static class HelmetLights
{
    private static readonly AccessTools.FieldRef<Player, IEnumerable<TacticalComboVisualController>> ControllersRef =
        AccessTools.FieldRefAccess<Player, IEnumerable<TacticalComboVisualController>>(FieldHelmetLightControllers);

    private static readonly AccessTools.FieldRef<Player, bool> AnimationActiveRef =
        AccessTools.FieldRefAccess<Player, bool>(FieldHeadLightsAnimationActive);

    // Rebuilt by the game whenever the headwear view changes, so a new reference means the helmet changed.
    public static IEnumerable<TacticalComboVisualController> Controllers(Player player) => ControllersRef(player);

    // Refused like the head light key while its animation plays or the hands are busy (sprint, reload).
    public static void Apply(Player player, LightComponent light, LightsState state)
    {
        if (AnimationActiveRef(player) || !player.StateIsSuitableForHandInput || !light.SetLightState(state))
        {
            return;
        }

        player.SendHeadlightsPacket(false);
        player.SwitchHeadLightsAnimation();
    }
}
