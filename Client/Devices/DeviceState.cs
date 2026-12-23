namespace BetterTacticalDevicesHandling.Client.Devices;

// The game's LightsState is a class in the interop and its arrays hand out copies, so changing an element does nothing.
// The mod keeps states in this struct and converts them only when calling the game (GameLightStates).
internal readonly record struct DeviceState(string Id, bool IsActive, int Mode);
