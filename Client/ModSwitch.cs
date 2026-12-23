using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using SPTushonka.Reflection.Patching;

namespace BetterTacticalDevicesHandling.Client;

// F12 master switch. Off unpatches every registered patch (ModulePatch.Disable unpatches by its own Harmony id,
// Enable patches again) and raises Changed, so the mod can drop what it already created and stop its Update work.
internal static class ModSwitch
{
    private static readonly List<ModulePatch> Patches = new List<ModulePatch>();

    public static bool Enabled { get; private set; }

    public static event Action<bool> Changed;

    public static void Init(ConfigEntry<bool> setting, params ModulePatch[] patches)
    {
        Patches.AddRange(patches);
        Enabled = setting.Value;
        if (Enabled)
        {
            foreach (ModulePatch patch in Patches)
            {
                patch.Enable();
            }
        }

        setting.SettingChanged += (_, _) => Apply(setting.Value);
    }

    private static void Apply(bool enabled)
    {
        if (enabled == Enabled)
        {
            return;
        }

        Enabled = enabled;
        foreach (ModulePatch patch in Patches)
        {
            if (enabled)
            {
                patch.Enable();
            }
            else
            {
                patch.Disable();
            }
        }

        Changed?.Invoke(enabled);
    }
}
