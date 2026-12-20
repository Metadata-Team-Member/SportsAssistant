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
    public int Goals { get; set; }
    public int Assists { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();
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
    public string? Opponent { get; set; }
    public int? OurScore { get; set; }
    public int? TheirScore { get; set; }
    public string? Notes { get; set; }
    public string Result => OurScore.HasValue && TheirScore.HasValue
        ? $"{OurScore}-{TheirScore}"
        : "—";
}

public class Attendance
{
    public int Id { get; set; }
    public int EventId { get; set; }
    public int PlayerId { get; set; }
    public bool Present { get; set; }
    public string? Note { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public string? JerseyNumber { get; set; }
}
