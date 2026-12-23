using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using BepInEx.Unity.IL2CPP.Configuration;
using BetterTacticalDevicesHandling.Client.Diagnostics;
using BetterTacticalDevicesHandling.Client.Inspect;
using BetterTacticalDevicesHandling.Client.Patches;
using BetterTacticalDevicesHandling.Client.Wheel;
using UnityEngine;
using static BetterTacticalDevicesHandling.Client.Constants.Plugin;

namespace BetterTacticalDevicesHandling.Client;

[BepInPlugin(Guid, Name, Version)]
[BepInDependency(GuidSptCore, BepInDependency.DependencyFlags.HardDependency)]
public class Plugin : BasePlugin
{
    public const string Guid = "com.dmnv.bettertacticaldeviceshandling";
    public const string Name = "Dmnv-BetterTacticalDevicesHandling";
    public const string Version = "2.0.0";

    internal static new ManualLogSource Log;
    internal static ConfigEntry<KeyboardShortcut> WheelKey;
    internal static ConfigEntry<WheelActivation> Activation;
    internal static ConfigEntry<bool> MoveWhileOpen;
    internal static ConfigEntry<bool> TacticalKeyRestores;
    internal static ConfigEntry<bool> InspectPanelEnabled;

    private WheelKeyWatcher _keyWatcher;

    public override void Load()
    {
        Log = base.Log;
        ModSwitch.Init(
            Config.Bind(ConfigSectionGeneral, ConfigKeyEnabled, true, ConfigDescriptionEnabled),
            new InspectShowPatch(), new InspectClosePatch(), new PreviewBuiltPatch(), new BeamsUpdatedPatch(), new TacticalKeyPatch());
        ModSwitch.Changed += OnModSwitched;
        WheelKey = Config.Bind(ConfigSectionWheel, ConfigKeyWheelKey, new KeyboardShortcut(KeyCode.Mouse2), ConfigDescriptionWheelKey);
        Activation = Config.Bind(ConfigSectionWheel, ConfigKeyActivation, WheelActivation.Toggle, ConfigDescriptionActivation);
        MoveWhileOpen = Config.Bind(ConfigSectionWheel, ConfigKeyMoveWhileOpen, true, ConfigDescriptionMoveWhileOpen);
        TacticalKeyRestores = Config.Bind(ConfigSectionTacticalKey, ConfigKeyRestoreSetup, true, ConfigDescriptionRestoreSetup);
        InspectPanelEnabled = Config.Bind(ConfigSectionInspect, ConfigKeyInspectPanel, true, ConfigDescriptionInspectPanel);
        InspectPanelEnabled.SettingChanged += (_, _) => InspectPanel.RefreshAll();
        _keyWatcher = AddComponent<WheelKeyWatcher>();
        _keyWatcher.CacheWheelKey();
        WheelKey.SettingChanged += (_, _) => _keyWatcher.CacheWheelKey();
        VerboseLog.Init(Log, Config.Bind(ConfigSectionDebug, ConfigKeyVerboseLogging, false, ConfigDescriptionVerboseLogging));
        Profiler.Init(Log, AddComponent<ProfilerReport>(), Config.Bind(ConfigSectionDebug, ConfigKeyProfiling, false, ConfigDescriptionProfiling));
        Log.LogInfo($"{Name} {Version} loaded");
    }

    // The close and model-built patches are gone while off, so open panels would never be detached.
    private void OnModSwitched(bool enabled)
    {
        _keyWatcher.CacheWheelKey();
        if (!enabled)
        {
            DeviceWheel.CloseOpen();
            InspectPanel.DetachAll();
        }
    }
}
