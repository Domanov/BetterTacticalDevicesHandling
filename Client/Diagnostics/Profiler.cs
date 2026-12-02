using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;

namespace BetterTacticalDevicesHandling.Client.Diagnostics;

// Times named sections while the Profiling setting is on and logs their averages every few seconds.
// Off, a measured section costs one bool check and no allocation.
internal static class Profiler
{
    internal const float ReportSeconds = 10f;

    private static readonly List<ProfileSection> Sections = new List<ProfileSection>();
    private static ManualLogSource _log;
    private static ProfilerReport _report;

    public static bool Enabled { get; private set; }

    public static ProfileSection Section(string name)
    {
        ProfileSection section = new ProfileSection(name);
        Sections.Add(section);
        return section;
    }

    public static void Init(ManualLogSource log, GameObject host, ConfigEntry<bool> setting)
    {
        _log = log;
        _report = host.AddComponent<ProfilerReport>();
        setting.SettingChanged += (_, _) => Apply(setting.Value);
        Apply(setting.Value);
    }

    private static void Apply(bool enabled)
    {
        Enabled = enabled;
        _report.enabled = enabled;
        _report.Restart();
    }

    internal static void Reset()
    {
        foreach (ProfileSection section in Sections)
        {
            section.Reset();
        }
    }

    internal static void Report(int frames, float seconds)
    {
        double total = 0d;
        foreach (ProfileSection section in Sections)
        {
            if (section.Calls == 0)
            {
                _log.LogInfo($"[Profile] {section.Name}: not called");
                continue;
            }

            total += section.TotalMs;
            _log.LogInfo($"[Profile] {section.Name}: {section.TotalMs / frames:F4} ms/frame, {section.TotalMs / section.Calls:F4} ms/call, "
                + $"{section.MaxMs:F4} ms max, {section.Calls} calls");
        }

        _log.LogInfo($"[Profile] {frames} frames in {seconds:F1} s ({frames / seconds:F0} fps), sum {total / frames:F4} ms/frame (nested sections count twice)");
    }
}
