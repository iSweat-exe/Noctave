using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Noctave.Platform.Windows;

/// <summary>Windows-specific process tuning for stable frame pacing and low input latency.</summary>
public static class WindowsTuning
{
    private static bool _timerRaised;

    public static void Apply()
    {
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            // 1 ms system timer so Sleep/waits used by the frame limiter are accurate.
            if (timeBeginPeriod(1) == 0) _timerRaised = true;
            using var process = Process.GetCurrentProcess();
            process.PriorityClass = ProcessPriorityClass.High;
            SetProcessDpiAwarenessContext(new IntPtr(-4)); // per-monitor v2
        }
        catch (Exception)
        {
            // Best effort only.
        }
    }

    public static void Release()
    {
        if (OperatingSystem.IsWindows() && _timerRaised)
        {
            try { timeEndPeriod(1); } catch (Exception) { }
            _timerRaised = false;
        }
    }

    [DllImport("winmm.dll")]
    private static extern uint timeBeginPeriod(uint ms);

    [DllImport("winmm.dll")]
    private static extern uint timeEndPeriod(uint ms);

    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr value);
}
