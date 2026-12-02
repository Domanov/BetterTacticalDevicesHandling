using UnityEngine;

namespace BetterTacticalDevicesHandling.Client.Diagnostics;

// Sits on the plugin's GameObject and is only enabled while profiling, so it counts frames for the report.
internal sealed class ProfilerReport : MonoBehaviour
{
    private int _frames;
    private float _started;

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
