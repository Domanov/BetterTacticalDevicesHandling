using BepInEx.Configuration;
using BepInEx.Logging;

namespace BetterTacticalDevicesHandling.Client.Diagnostics;

// Extra detail for bug reports, off by default. Wrap messages that are costly to build in if (VerboseLog.Enabled).
internal static class VerboseLog
{
    private static ManualLogSource _log;

    public static bool Enabled { get; private set; }

    public static void Init(ManualLogSource log, ConfigEntry<bool> setting)
    {
        _log = log;
        setting.SettingChanged += (_, _) => Enabled = setting.Value;
        Enabled = setting.Value;
    }

    public static void Info(string message)
    {
        if (Enabled)
        {
            _log.LogInfo(message);
        }
    }
}
