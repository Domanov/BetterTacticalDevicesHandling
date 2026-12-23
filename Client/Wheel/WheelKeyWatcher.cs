using System;
using System.Linq;
using BepInEx.Unity.IL2CPP.Configuration;
using BetterTacticalDevicesHandling.Client.Diagnostics;
using UnityEngine;
using static BetterTacticalDevicesHandling.Client.Wheel.Constants.WheelKeyWatcher;

namespace BetterTacticalDevicesHandling.Client.Wheel;

// The mod's only per-frame work while no wheel is open: disabled without a wheel key or with the mod off, and the modifier
// check only runs on the frame the main key goes down.
internal sealed class WheelKeyWatcher : MonoBehaviour
{
    private static readonly ProfileSection KeyCheck = Profiler.Section(ProfileKeyCheck);

    private KeyCode _wheelKey;
    private KeyCode[] _wheelModifiers = Array.Empty<KeyCode>();

    public WheelKeyWatcher(IntPtr pointer) : base(pointer)
    {
    }

    public void CacheWheelKey()
    {
        KeyboardShortcut shortcut = Plugin.WheelKey.Value;
        _wheelKey = shortcut.MainKey;
        _wheelModifiers = shortcut.Modifiers.ToArray();
        enabled = _wheelKey != KeyCode.None && ModSwitch.Enabled;
    }

    // KeyboardShortcut.IsDown fails while any other key is held, so the wheel wouldn't open while moving.
    private bool WheelModifiersHeld()
    {
        foreach (KeyCode modifier in _wheelModifiers)
        {
            if (!Input.GetKey(modifier))
            {
                return false;
            }
        }

        return true;
    }

    private void Update()
    {
        using (KeyCheck.Measure())
        {
            if (Input.GetKeyDown(_wheelKey) && WheelModifiersHeld())
            {
                DeviceWheel.Toggle();
            }
            else if (Input.GetKeyUp(_wheelKey) && Plugin.Activation.Value == WheelActivation.Hold)
            {
                DeviceWheel.ApplyAndClose();
            }
        }
    }
}
