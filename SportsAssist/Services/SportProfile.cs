namespace SportsAssist.Services;

public enum FieldSurface
{
    Oval,
    RectanglePitch,
    Basketball,
    Netball,
    Generic
}

public static class SportProfile
{
    public static FieldSurface DetectSurface(string? sportName)
    {
        if (string.IsNullOrWhiteSpace(sportName)) return FieldSurface.Generic;
        var s = sportName.Trim().ToLowerInvariant();

        if (s.Contains("afl") || s.Contains("australian rules") || s.Contains("aussie rules") || s.Contains("cricket"))
            return FieldSurface.Oval;

        if (s.Contains("basketball"))
            return FieldSurface.Basketball;

        if (s.Contains("netball"))
            return FieldSurface.Netball;

        if (s.Contains("soccer") || s.Contains("football") || s.Contains("rugby") ||
            s.Contains("league") || s.Contains("union") || s.Contains("hockey") || s.Contains("touch"))
            return FieldSurface.RectanglePitch;

        return FieldSurface.Generic;
    }

    public static string GetSurfaceDisplayName(FieldSurface surface) => surface switch
    {
        FieldSurface.Oval => "AFL / Cricket Oval",
        FieldSurface.Basketball => "Basketball Court",
        FieldSurface.Netball => "Netball Court",
        FieldSurface.RectanglePitch => "Rectangular Pitch",
        _ => "Generic Field"
    };

    public static string GetSurfaceNoun(FieldSurface surface) => surface switch
    {
        FieldSurface.Oval => "oval",
        FieldSurface.Basketball => "court",
        FieldSurface.Netball => "court",
        FieldSurface.RectanglePitch => "pitch",
        _ => "field"
    };

    public static string GetZoneLabel(FieldSurface surface, double normX, double normY) => surface switch
    {
        FieldSurface.Oval => normY < 0.34 ? "Forward" : normY > 0.66 ? "Defence" : "Midfield",
        FieldSurface.Netball => normY < 0.333 ? "Attack Third" : normY > 0.667 ? "Defence Third" : "Centre Third",
        FieldSurface.Basketball => normY < 0.50 ? "Frontcourt" : "Backcourt",
        FieldSurface.RectanglePitch => normY < 0.32 ? "Attack" : normY < 0.64 ? "Midfield" : normY < 0.85 ? "Defence" : "Goalkeeper / Back",
        _ => normY < 0.34 ? "Attack" : normY > 0.66 ? "Defence" : "Midfield"
    };

    public static string[] GetPositionPresets(FieldSurface surface) => surface switch
    {
        FieldSurface.Oval => new[] { "Forward", "Full Forward", "Half Forward", "Midfield", "Ruck", "Wing", "Half Back", "Defence", "Full Back" },
        FieldSurface.Netball => new[] { "GS (Goal Shooter)", "GA (Goal Attack)", "WA (Wing Attack)", "C (Centre)", "WD (Wing Defence)", "GD (Goal Defence)", "GK (Goal Keeper)" },
        FieldSurface.Basketball => new[] { "PG (Point Guard)", "SG (Shooting Guard)", "SF (Small Forward)", "PF (Power Forward)", "C (Centre)" },
        FieldSurface.RectanglePitch => new[] { "Attack", "Striker", "Winger", "Midfield", "Defence", "Fullback", "Goalkeeper" },
        _ => new[] { "Attack", "Midfield", "Defence", "Utility" }
    };

    public static string[] GetAccoladePresets(string? sportName)
    {
        var s = (sportName ?? "").Trim().ToLowerInvariant();

        if (s.Contains("afl") || s.Contains("australian rules") || s.Contains("aussie rules"))
            return new[] { "Best Mark", "Longest Kick", "Best Tackle", "Best Team Player", "Coach's Award", "Most Improved", "Best on Ground" };

        if (s.Contains("soccer"))
            return new[] { "Best Goal", "Best Save", "Playmaker", "Best Tackle", "Best Team Player", "Coach's Award", "Most Improved" };

        if (s.Contains("basketball"))
            return new[] { "Best 3-Pointer", "Best Rebounder", "Hustle Award", "Best Assist", "Best Team Player", "Coach's Award", "Most Improved" };

        if (s.Contains("netball"))
            return new[] { "Best Intercept", "Sharpest Shooter", "Best Centre Court", "Best Team Player", "Coach's Award", "Most Improved" };

        if (s.Contains("rugby") || s.Contains("league") || s.Contains("union") || s.Contains("touch"))
            return new[] { "Best Try", "Biggest Tackle", "Best Pass", "Best Team Player", "Coach's Award", "Most Improved" };

        if (s.Contains("cricket"))
            return new[] { "Best Catch", "Best Batting", "Best Bowling", "Best Fielding", "Coach's Award", "Most Improved" };

        if (s.Contains("hockey"))
            return new[] { "Best Goal", "Best Save", "Best Tackle", "Best Team Player", "Coach's Award", "Most Improved" };

        return new[] { "Best Play", "Best Team Player", "Coach's Award", "Most Improved", "Sportsmanship" };
    }

    public static string FormatMinutes(int totalSeconds)
    {
        if (totalSeconds <= 0) return "0m";
        if (totalSeconds < 60) return $"{totalSeconds}s";
        int mins = totalSeconds / 60;
        int secs = totalSeconds % 60;
        return secs >= 30 ? $"{mins + 1}m" : $"{mins}m";
    }

    public static string FormatMinutesExact(int totalSeconds)
    {
        if (totalSeconds <= 0) return "0:00";
        int mins = totalSeconds / 60;
        int secs = totalSeconds % 60;
        return $"{mins}:{secs:00}";
    }
}
