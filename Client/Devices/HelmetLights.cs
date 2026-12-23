using System.Collections.Generic;
using EFT;
using EFT.InventoryLogic;

namespace BetterTacticalDevicesHandling.Client.Devices;

// Helmet devices go through the same calls as the head light key (Player.SwitchHeadLights), which sets every helmet
// device itself: here only the given devices change, then the packet (Fika sends all helmet states) and the animation,
// whose coroutine updates the beams.
internal static class HelmetLights
{
    // Rebuilt by the game whenever the headwear view changes, so a new reference means the helmet changed.
    public static Il2CppSystem.Collections.Generic.IEnumerable<TacticalComboVisualController> Controllers(Player player) =>
        player._helmetLightControllers;

    // Refused like the head light key while its animation plays or the hands are busy (sprint, reload).
    public static void Apply(Player player, IEnumerable<(LightComponent Light, DeviceState State)> changes)
    {
        if (player.IsHeadLightsAnimationActive || !player.StateIsSuitableForHandInput)
        {
            return;
        }

        bool changed = false;
        foreach ((LightComponent light, DeviceState state) in changes)
        {
            changed |= light.SetLightState(state.ToGame());
        }

        if (changed)
        {
            player.SendHeadlightsPacket(false);
            player.SwitchHeadLightsAnimation();
        }
    }
}
