namespace SportsAssist.Models;

public class Sport
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class Season
{
    public int Id { get; set; }
    public int SportId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Year { get; set; }
    public string? StartDate { get; set; }
    public string? EndDate { get; set; }
    public string SportName { get; set; } = string.Empty;
    public string? Notes { get; set; }

    public string DisplaySubtitle => $"{SportName} • {Year}";
}

public class Player
{
    public int Id { get; set; }
    public int SeasonId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string? JerseyNumber { get; set; }
    public string? Position { get; set; }
    public string? DateOfBirth { get; set; }
    public string? ParentName { get; set; }
    public string? ParentEmail { get; set; }
    public string? ParentPhone { get; set; }
    public string? MedicalNotes { get; set; }
    public string? EmergencyContact { get; set; }
    public string? UniformNotes { get; set; }

    // v1.1.0 card & stats fields
    public string SilhouetteType { get; set; } = "Neutral"; // Neutral, Male, Female
    public string? PhotoPath { get; set; }
    public string CardTheme { get; set; } = "Gold"; // Gold, Emerald, Royal, Silver
    public int GamesPlayed { get; set; }
    public int Goals { get; set; }
    public int Assists { get; set; }
    public int Tackles { get; set; }
    public int MvpStars { get; set; }

    // Runtime computed fields (not persisted in Players table)
    public int AttendancePercent { get; set; }
    public int AttendedSessions { get; set; }
    public int TotalSessions { get; set; }
    public int QuartersPlayed { get; set; }
    public string RsvpStatus { get; set; } = "Unknown";
    public int FieldSeconds { get; set; }
    public int BenchSeconds { get; set; }
    public int AccoladeCount { get; set; }
    public string PositionBreakdownText { get; set; } = string.Empty;
    public string TopAccoladesText { get; set; } = string.Empty;

    public string FieldMinutesText => SportsAssist.Services.SportProfile.FormatMinutes(FieldSeconds);
    public string BenchMinutesText => SportsAssist.Services.SportProfile.FormatMinutes(BenchSeconds);
    public string PlayingTimeBadge => $"On {FieldMinutesText} • Bench {BenchMinutesText}";

    public string FullName => $"{FirstName} {LastName}".Trim();
    public string UpperFullName => FullName.ToUpperInvariant();

    public string ShortOvalName
    {
        get
        {
            var fn = (FirstName ?? "").Trim();
            var ln = (LastName ?? "").Trim();
            if (string.IsNullOrEmpty(ln)) return fn;
            return $"{fn} {char.ToUpperInvariant(ln[0])}.";
        }
    }

    public string DotBadgeText
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(JerseyNumber))
                return JerseyNumber.Trim();
            var f = !string.IsNullOrWhiteSpace(FirstName) ? char.ToUpperInvariant(FirstName.Trim()[0]).ToString() : "?";
            var l = !string.IsNullOrWhiteSpace(LastName) ? char.ToUpperInvariant(LastName.Trim()[0]).ToString() : "";
            return f + l;
        }
    }

    public string DisplayPosition => string.IsNullOrWhiteSpace(Position) ? "PLY" : Position.Trim().ToUpperInvariant();
    public string DisplayJersey => string.IsNullOrWhiteSpace(JerseyNumber) ? "--" : $"#{JerseyNumber.Trim()}";

    public int OverallRating
    {
        get
        {
            int raw = 50 + (GamesPlayed * 2) + (Goals * 5) + (Assists * 4) + (Tackles * 2) + (MvpStars * 6) + (AttendancePercent / 5);
            return Math.Clamp(raw, 50, 99);
        }
    }

    public string StarDisplay
    {
        get
        {
            if (MvpStars <= 0) return "☆";
            if (MvpStars <= 5) return new string('★', MvpStars);
            return $"★★★★★ +{MvpStars - 5}";
        }
    }

    public string AttendanceText => $"{AttendancePercent}%";
    public bool HasMedicalNotes => !string.IsNullOrWhiteSpace(MedicalNotes);
    public string MedicalBadgeText => HasMedicalNotes ? "✚ MEDICAL" : "";

    public string PortraitImageSource
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(PhotoPath) && File.Exists(PhotoPath))
                return PhotoPath;
            return (SilhouetteType ?? "Neutral") switch
            {
                "Male" => "silhouette_male.png",
                "Female" => "silhouette_female.png",
                _ => "silhouette_neutral.png"
            };
        }
    }

    public string CardBorderHex => (CardTheme ?? "Gold") switch
    {
        "Emerald" => "#10B981",
        "Royal" => "#A78BFA",
        "Silver" => "#CBD5E1",
        _ => "#F59E0B"
    };

    public string CardHeaderHex => (CardTheme ?? "Gold") switch
    {
        "Emerald" => "#064E3B",
        "Royal" => "#3B1D6E",
        "Silver" => "#334155",
        _ => "#452A06"
    };

    public string CardTierLabel => (CardTheme ?? "Gold") switch
    {
        "Emerald" => "EMERALD",
        "Royal" => "ROYAL",
        "Silver" => "SILVER",
        _ => "GOLD"
    };
}

public class GameEvent
{
    public int Id { get; set; }
    public int SeasonId { get; set; }
    public string Type { get; set; } = "Game"; // Game or Training
    public string Title { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
    public string? Time { get; set; }
    public string? Location { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string? Opponent { get; set; }
    public int? OurScore { get; set; }
    public int? TheirScore { get; set; }
    public string? Notes { get; set; }

    // Runtime summary
    public string RsvpSummary { get; set; } = string.Empty;

    public bool IsGame => string.Equals(Type, "Game", StringComparison.OrdinalIgnoreCase);
    public bool HasCoordinates => Latitude.HasValue && Longitude.HasValue;
    public bool HasResult => OurScore.HasValue && TheirScore.HasValue;
    public bool HasOpponent => !string.IsNullOrWhiteSpace(Opponent);
    public bool HasRsvpSummary => !string.IsNullOrWhiteSpace(RsvpSummary);

    public string TypeBadge => IsGame ? "🏆 GAME" : "🏃 TRAINING";
    public string TypeBadgeColor => IsGame ? "#F59E0B" : "#38BDF8";
    public string DateTimeDisplay => string.IsNullOrWhiteSpace(Time) ? Date : $"{Date} • {Time}";
    public string LocationDisplay => string.IsNullOrWhiteSpace(Location) ? "No ground set" : Location;
    public string OpponentDisplay => string.IsNullOrWhiteSpace(Opponent) ? "" : $"vs {Opponent}";
    public string Result => HasResult ? $"{OurScore} – {TheirScore}" : "—";
}

public class Attendance
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public int PlayerId { get; set; }
    public bool Present { get; set; }
    public string RsvpStatus { get; set; } = "Unknown"; // Unknown, In, Out, Maybe
    public string? Note { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public string? JerseyNumber { get; set; }

    public string DisplayJersey => string.IsNullOrWhiteSpace(JerseyNumber) ? "" : $"#{JerseyNumber}";
    public string RsvpBadge => RsvpStatus switch
    {
        "In" => "✓ IN",
        "Maybe" => "? MAYBE",
        "Out" => "✕ OUT",
        _ => "— PENDING"
    };
    public string RsvpBadgeColor => RsvpStatus switch
    {
        "In" => "#10B981",
        "Maybe" => "#F59E0B",
        "Out" => "#F87171",
        _ => "#64748B"
    };
}

public class Ground
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    public string DisplayCoords => $"{Latitude:0.0000}, {Longitude:0.0000}";
}

public class FormationTemplate
{
    public int Id { get; set; }
    public int SeasonId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public string CreatedAt { get; set; } = string.Empty;
}

public class FormationSlot
{
    public int Id { get; set; }
    public int TemplateId { get; set; }
    public int PlayerId { get; set; }
    public double NormX { get; set; }
    public double NormY { get; set; }
}

public class EventDuty
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public string Role { get; set; } = string.Empty;
    public string? AssignedTo { get; set; }
    public string? Notes { get; set; }
}

public class PlayerSeasonStat
{
    public int PlayerId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Position { get; set; } = "PLY";
    public string JerseyNumber { get; set; } = "--";
    public int GamesPlayed { get; set; }
    public int Goals { get; set; }
    public int Assists { get; set; }
    public int Tackles { get; set; }
    public int MvpStars { get; set; }
    public int AttendedSessions { get; set; }
    public int TotalSessions { get; set; }
    public int AttendancePercent { get; set; }
    public int OverallRating { get; set; }

    public int FieldSeconds { get; set; }
    public int BenchSeconds { get; set; }
    public string PositionBreakdown { get; set; } = "—";
    public int AccoladeCount { get; set; }
    public string AccoladesSummary { get; set; } = string.Empty;

    public string AttendanceText => $"{AttendancePercent}%";
    public string StarsText => MvpStars > 0 ? $"★{MvpStars}" : "0";
    public string FieldMinutesText => SportsAssist.Services.SportProfile.FormatMinutes(FieldSeconds);
    public string BenchMinutesText => SportsAssist.Services.SportProfile.FormatMinutes(BenchSeconds);
    public string TimeSummaryText => $"Field {FieldMinutesText} • Bench {BenchMinutesText}";
    public bool HasPositionBreakdown => !string.IsNullOrWhiteSpace(PositionBreakdown) && PositionBreakdown != "—";
    public bool HasAccolades => AccoladeCount > 0;
}

public class SeasonSummaryReport
{
    public string SeasonName { get; set; } = string.Empty;
    public string SportName { get; set; } = string.Empty;
    public int GamesCount { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int Draws { get; set; }
    public int ScoreFor { get; set; }
    public int ScoreAgainst { get; set; }
    public int ScoreDiff => ScoreFor - ScoreAgainst;
    public string BestWinText { get; set; } = "—";
    public int AvgAttendancePercent { get; set; }
    public int TotalPresent { get; set; }
    public int TotalPossible { get; set; }
    public string TopScorerText { get; set; } = "—";
    public string BestAttendanceText { get; set; } = "—";
    public string MvpLeaderText { get; set; } = "—";
    public string MostFieldTimeText { get; set; } = "—";
    public string LeastFieldTimeText { get; set; } = "—";
    public string MostBenchTimeText { get; set; } = "—";
    public string FairnessSummaryText { get; set; } = "Start the Match-Day timer with players on the field to track playing-time fairness.";
    public List<PlayerSeasonStat> PlayerStats { get; set; } = new();
    public List<PlayerAccolade> Accolades { get; set; } = new();
}

public class LeaderboardEntry
{
    public int Rank { get; set; }
    public Player Player { get; set; } = new();
    public string MetricLabel { get; set; } = string.Empty;
    public string MetricValue { get; set; } = string.Empty;
    public string RankBadge => Rank switch
    {
        1 => "🥇 #1",
        2 => "🥈 #2",
        3 => "🥉 #3",
        _ => $"#{Rank}"
    };
    public string RankColor => Rank switch
    {
        1 => "#F59E0B",
        2 => "#CBD5E1",
        3 => "#FB923C",
        _ => "#94A3B8"
    };
}


public class FormationQuarterSlot
{
    public int Id { get; set; }
    public int SeasonId { get; set; }
    public int EventId { get; set; }
    public int Quarter { get; set; }
    public int PlayerId { get; set; }
    public double NormX { get; set; }
    public double NormY { get; set; }
    public string? PositionLabel { get; set; }
}

public class PlayerStint
{
    public int Id { get; set; }
    public int SeasonId { get; set; }
    public int EventId { get; set; }
    public int Quarter { get; set; }
    public int PlayerId { get; set; }
    public string ZoneLabel { get; set; } = string.Empty;
    public bool IsBench { get; set; }
    public int DurationSeconds { get; set; }
    public string RecordedUtc { get; set; } = string.Empty;
}

public class PlayerPlayingTimeSummary
{
    public int PlayerId { get; set; }
    public int FieldSeconds { get; set; }
    public int BenchSeconds { get; set; }
    public Dictionary<string, int> PositionSeconds { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public string FieldMinutesDisplay => SportsAssist.Services.SportProfile.FormatMinutes(FieldSeconds);
    public string BenchMinutesDisplay => SportsAssist.Services.SportProfile.FormatMinutes(BenchSeconds);

    public string PositionBreakdownText
    {
        get
        {
            if (PositionSeconds.Count == 0) return "—";
            return string.Join(", ", PositionSeconds
                .OrderByDescending(kv => kv.Value)
                .Select(kv => $"{kv.Key}: {SportsAssist.Services.SportProfile.FormatMinutes(kv.Value)}"));
        }
    }
}

public class PlayerAccolade
{
    public int Id { get; set; }
    public int SeasonId { get; set; }
    public int EventId { get; set; }
    public int PlayerId { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Note { get; set; }
    public string RecordedDate { get; set; } = string.Empty;

    public bool HasNote => !string.IsNullOrWhiteSpace(Note);
    public string DisplayHeadline => string.IsNullOrWhiteSpace(PlayerName) ? $"🏅 {Category}" : $"🏅 {Category} — {PlayerName}";
    public string DisplaySubtitle => string.IsNullOrWhiteSpace(Note) ? RecordedDate : $"{Note} ({RecordedDate})";
}
