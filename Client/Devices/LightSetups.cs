using System.Collections.Generic;

namespace BetterTacticalDevicesHandling.Client.Devices;

// The last setup with something on, per weapon item id, for the T master switch. Session memory only.
internal static class LightSetups
{
    private static readonly Dictionary<string, DeviceState[]> Setups = new Dictionary<string, DeviceState[]>();

    public static void Remember(string weaponId, DeviceState[] states)
    {
        foreach (DeviceState state in states)
        {
            if (state.IsActive)
            {
                Setups[weaponId] = (DeviceState[])states.Clone();
                return;
            }
        }
    }

    // Copies the remembered state onto matching devices; false when nothing remembered would be on.
    public static bool TryRestore(string weaponId, DeviceState[] states)
    {
        if (!Setups.TryGetValue(weaponId, out DeviceState[] saved))
        {
            return false;
        }

        bool anyOn = false;
        for (int i = 0; i < states.Length; i++)
        {
            foreach (DeviceState state in saved)
            {
                if (state.Id == states[i].Id)
                {
                    states[i] = state;
                    anyOn |= state.IsActive;
                }
            }
        }

        return anyOn;
    }
}
