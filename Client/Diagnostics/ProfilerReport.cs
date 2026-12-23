using System;
using UnityEngine;

namespace BetterTacticalDevicesHandling.Client.Diagnostics;

// Only enabled while profiling, so it counts frames for the report.
internal sealed class ProfilerReport : MonoBehaviour
{
    private int _frames;
    private float _started;

    public ProfilerReport(IntPtr pointer) : base(pointer)
    {
    }

    public void Restart()
    {
        _frames = 0;
        _started = Time.realtimeSinceStartup;
        Profiler.Reset();
    }

    private void Update()
    {
        _frames++;
        float seconds = Time.realtimeSinceStartup - _started;
        if (seconds < Profiler.ReportSeconds)
        {
            return;
        }

        Profiler.Report(_frames, seconds);
        Restart();
    }
}
