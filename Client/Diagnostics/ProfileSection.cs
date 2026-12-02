using System;
using System.Diagnostics;

namespace BetterTacticalDevicesHandling.Client.Diagnostics;

// Declare once as a static field (Profiler.Section) and wrap the measured code in using (Section.Measure()).
internal sealed class ProfileSection
{
    private static readonly double MsPerTick = 1000d / Stopwatch.Frequency;

    public readonly string Name;

    private long _ticks;
    private long _maxTicks;

    internal ProfileSection(string name)
    {
        Name = name;
    }

    public int Calls { get; private set; }

    public double TotalMs => _ticks * MsPerTick;

    public double MaxMs => _maxTicks * MsPerTick;

    public ProfileScope Measure() =>
        Profiler.Enabled ? new ProfileScope(this, Stopwatch.GetTimestamp()) : default;

    internal void Add(long ticks)
    {
        _ticks += ticks;
        Calls++;
        if (ticks > _maxTicks)
        {
            _maxTicks = ticks;
        }
    }

    internal void Reset()
    {
        _ticks = 0;
        _maxTicks = 0;
        Calls = 0;
    }
}

// A struct, so using (...) neither boxes nor allocates.
internal readonly struct ProfileScope : IDisposable
{
    private readonly ProfileSection _section;
    private readonly long _start;

    internal ProfileScope(ProfileSection section, long start)
    {
        _section = section;
        _start = start;
    }

    public void Dispose()
    {
        _section?.Add(Stopwatch.GetTimestamp() - _start);
    }
}
