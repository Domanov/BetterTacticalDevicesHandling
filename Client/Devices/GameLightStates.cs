using System;
using System.Collections.Generic;
using System.Linq;
using EFT;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace BetterTacticalDevicesHandling.Client.Devices;

internal static class GameLightStates
{
    public static DeviceState ToDeviceState(this LightsState state) => new DeviceState(state.Id, state.IsActive, state.LightMode);

    public static LightsState ToGame(this DeviceState state) => new LightsState(state.Id, state.IsActive, state.Mode);

    public static DeviceState[] ToDeviceStates(this Il2CppReferenceArray<LightsState> states) =>
        states != null ? states.Select(ToDeviceState).ToArray() : Array.Empty<DeviceState>();

    public static Il2CppReferenceArray<LightsState> ToGame(this IEnumerable<DeviceState> states) => states.Select(ToGame).ToArray();
}
