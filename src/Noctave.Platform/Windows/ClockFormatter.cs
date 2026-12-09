namespace Noctave.Platform.Windows;

/// <summary>Local time as displayed in the top bar (24 h "19:00" or 12 h "7:00 PM").</summary>
public static class ClockFormatter
{
    public static string Format(DateTime now, bool use24Hour)
    {
        if (use24Hour) return $"{now.Hour:00}:{now.Minute:00}";
        int h = now.Hour % 12 == 0 ? 12 : now.Hour % 12;
        return $"{h}:{now.Minute:00} {(now.Hour < 12 ? "AM" : "PM")}";
    }
}
