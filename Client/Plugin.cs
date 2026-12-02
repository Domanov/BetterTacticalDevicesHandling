using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BetterTacticalDevicesHandling.Client.Diagnostics;
using BetterTacticalDevicesHandling.Client.Inspect;
using BetterTacticalDevicesHandling.Client.Patches;
using BetterTacticalDevicesHandling.Client.Wheel;
using UnityEngine;
using static BetterTacticalDevicesHandling.Client.Constants.Plugin;

namespace BetterTacticalDevicesHandling.Client;

[BepInPlugin(Guid, Name, Version)]
[BepInDependency(GuidSptCore, BepInDependency.DependencyFlags.HardDependency)]
[BepInDependency(Patches.Constants.AmandsGraphicsGuardPatch.GuidAmandsGraphics, BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BaseUnityPlugin
{
    public const string Guid = "com.dmnv.bettertacticaldeviceshandling";
    public const string Name = "Dmnv-BetterTacticalDevicesHandling";
    public const string Version = "1.2.0";

    internal static ManualLogSource Log;
    internal static ConfigEntry<KeyboardShortcut> WheelKey;
    internal static ConfigEntry<WheelActivation> Activation;
    internal static ConfigEntry<bool> MoveWhileOpen;
    internal static ConfigEntry<bool> TacticalKeyRestores;
    internal static ConfigEntry<bool> InspectPanelEnabled;

    private static readonly ProfileSection KeyCheck = Profiler.Section(ProfileKeyCheck);

    private KeyCode _wheelKey;
    private KeyCode[] _wheelModifiers;

    private void Awake()
    {
        Log = Logger;
        WheelKey = Config.Bind(ConfigSectionWheel, ConfigKeyWheelKey, new KeyboardShortcut(KeyCode.Mouse2), ConfigDescriptionWheelKey);
        WheelKey.SettingChanged += (_, _) => CacheWheelKey();
        CacheWheelKey();
        Activation = Config.Bind(ConfigSectionWheel, ConfigKeyActivation, WheelActivation.Toggle, ConfigDescriptionActivation);
        MoveWhileOpen = Config.Bind(ConfigSectionWheel, ConfigKeyMoveWhileOpen, true, ConfigDescriptionMoveWhileOpen);
        TacticalKeyRestores = Config.Bind(ConfigSectionTacticalKey, ConfigKeyRestoreSetup, true, ConfigDescriptionRestoreSetup);
        InspectPanelEnabled = Config.Bind(ConfigSectionInspect, ConfigKeyInspectPanel, true, ConfigDescriptionInspectPanel);
        InspectPanelEnabled.SettingChanged += (_, _) => InspectPanel.RefreshAll();
        VerboseLog.Init(Logger, Config.Bind(ConfigSectionDebug, ConfigKeyVerboseLogging, false, ConfigDescriptionVerboseLogging));
        Profiler.Init(Logger, gameObject, Config.Bind(ConfigSectionDebug, ConfigKeyProfiling, false, ConfigDescriptionProfiling));
        new InspectShowPatch().Enable();
        new InspectClosePatch().Enable();
        new PreviewBuiltPatch().Enable();
        new FirearmsBeamsPatch().Enable();
        new TacticalKeyPatch().Enable();
        if (AmandsGraphicsGuardPatch.Target() != null)
        {
            new AmandsGraphicsGuardPatch().Enable();
        }

        Log.LogInfo($"{Name} {Version} loaded");
    }

    // Update is the only per-frame work: it stays off without a wheel key, and the modifier check only runs
    // on the frame the main key goes down.
    private void CacheWheelKey()
    {
        _wheelKey = WheelKey.Value.MainKey;
        _wheelModifiers = WheelKey.Value.Modifiers.ToArray();
        enabled = _wheelKey != KeyCode.None;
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
            else if (Input.GetKeyUp(_wheelKey) && Activation.Value == WheelActivation.Hold)
            {
                DeviceWheel.ApplyAndClose();
            }
        }
    }
}
