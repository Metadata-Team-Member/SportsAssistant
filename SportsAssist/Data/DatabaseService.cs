using Microsoft.Data.Sqlite;
using SportsAssist.Models;

namespace SportsAssist.Data;

public class DatabaseService
{
    private readonly string _dbPath;

    public DatabaseService()
    {
        _dbPath = Path.Combine(FileSystem.AppDataDirectory, "SportsAssist.db");
        InitializeDatabase();
    }

    private void InitializeDatabase()
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();

        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            CREATE TABLE IF NOT EXISTS Sports (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL UNIQUE
            );

            CREATE TABLE IF NOT EXISTS Seasons (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SportId INTEGER NOT NULL,
                Name TEXT NOT NULL,
                Year INTEGER,
                StartDate TEXT,
                EndDate TEXT,
                FOREIGN KEY(SportId) REFERENCES Sports(Id)
            );

            CREATE TABLE IF NOT EXISTS Players (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SeasonId INTEGER NOT NULL,
                FirstName TEXT NOT NULL,
                LastName TEXT,
                JerseyNumber TEXT,
                Position TEXT,
                DateOfBirth TEXT,
                ParentName TEXT,
                ParentEmail TEXT,
                ParentPhone TEXT,
                MedicalNotes TEXT,
                FOREIGN KEY(SeasonId) REFERENCES Seasons(Id)
            );

            CREATE TABLE IF NOT EXISTS Events (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SeasonId INTEGER NOT NULL,
                Type TEXT NOT NULL,
                Title TEXT NOT NULL,
                Date TEXT NOT NULL,
                Opponent TEXT,
                OurScore INTEGER,
                TheirScore INTEGER,
                Notes TEXT,
                FOREIGN KEY(SeasonId) REFERENCES Seasons(Id)
            );
        ";
        cmd.ExecuteNonQuery();

        // Seed if empty
        cmd.CommandText = "SELECT COUNT(*) FROM Sports";
        var count = Convert.ToInt32(cmd.ExecuteScalar());
        if (count == 0)
        {
            SeedData(connection);
        }
    }

    private void SeedData(SqliteConnection connection)
    {
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO Sports (Name) VALUES ('Soccer'), ('Basketball'), ('Netball'), ('AFL'), ('Cricket'), ('Rugby');
            INSERT INTO Seasons (SportId, Name, Year) VALUES (1, '2026 Winter U10', 2026);
        ";
        cmd.ExecuteNonQuery();
    }

    // Sports
    public List<Sport> GetSports()
    {
        var list = new List<Sport>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, Name FROM Sports ORDER BY Name";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Sport { Id = reader.GetInt32(0), Name = reader.GetString(1) });
        }
        return list;
    }

    public void AddSport(string name)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO Sports (Name) VALUES ($name)";
        cmd.Parameters.AddWithValue("$name", name.Trim());
        cmd.ExecuteNonQuery();
    }

    // Seasons
    public List<Season> GetSeasons()
    {
        var list = new List<Season>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT s.Id, s.SportId, s.Name, s.Year, s.StartDate, s.EndDate, sp.Name
            FROM Seasons s
            JOIN Sports sp ON s.SportId = sp.Id
            ORDER BY s.Year DESC, s.Name
        ";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Season
            {
                Id = reader.GetInt32(0),
                SportId = reader.GetInt32(1),
                Name = reader.GetString(2),
                Year = reader.IsDBNull(3) ? 0 : reader.GetInt32(3),
                StartDate = reader.IsDBNull(4) ? null : reader.GetString(4),
                EndDate = reader.IsDBNull(5) ? null : reader.GetString(5),
                SportName = reader.GetString(6)
            });
        }
        return list;
    }

    public void AddSeason(Season season)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO Seasons (SportId, Name, Year, StartDate, EndDate) VALUES ($sportId, $name, $year, $start, $end)";
        cmd.Parameters.AddWithValue("$sportId", season.SportId);
        cmd.Parameters.AddWithValue("$name", season.Name);
        cmd.Parameters.AddWithValue("$year", season.Year);
        cmd.Parameters.AddWithValue("$start", season.StartDate ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$end", season.EndDate ?? (object)DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    // Players
    public List<Player> GetPlayers(int seasonId)
    {
        var list = new List<Player>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT * FROM Players WHERE SeasonId = $sid ORDER BY LastName, FirstName";
        cmd.Parameters.AddWithValue("$sid", seasonId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Player
            {
                Id = reader.GetInt32(0),
                SeasonId = reader.GetInt32(1),
                FirstName = reader.GetString(2),
                LastName = reader.IsDBNull(3) ? null : reader.GetString(3),
                JerseyNumber = reader.IsDBNull(4) ? null : reader.GetString(4),
                Position = reader.IsDBNull(5) ? null : reader.GetString(5),
                DateOfBirth = reader.IsDBNull(6) ? null : reader.GetString(6),
                ParentName = reader.IsDBNull(7) ? null : reader.GetString(7),
                ParentEmail = reader.IsDBNull(8) ? null : reader.GetString(8),
                ParentPhone = reader.IsDBNull(9) ? null : reader.GetString(9),
                MedicalNotes = reader.IsDBNull(10) ? null : reader.GetString(10)
            });
        }
        return list;
    }

    public void SavePlayer(Player player)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        if (player.Id == 0)
        {
            cmd.CommandText = @"
                INSERT INTO Players (SeasonId, FirstName, LastName, JerseyNumber, Position, DateOfBirth, ParentName, ParentEmail, ParentPhone, MedicalNotes)
                VALUES ($sid, $fn, $ln, $jn, $pos, $dob, $pn, $pe, $pp, $mn)
            ";
        }
        else
        {
            cmd.CommandText = @"
                UPDATE Players SET FirstName=$fn, LastName=$ln, JerseyNumber=$jn, Position=$pos, DateOfBirth=$dob,
                ParentName=$pn, ParentEmail=$pe, ParentPhone=$pp, MedicalNotes=$mn WHERE Id=$id
            ";
            cmd.Parameters.AddWithValue("$id", player.Id);
        }
        cmd.Parameters.AddWithValue("$sid", player.SeasonId);
        cmd.Parameters.AddWithValue("$fn", player.FirstName);
        cmd.Parameters.AddWithValue("$ln", player.LastName ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$jn", player.JerseyNumber ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$pos", player.Position ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$dob", player.DateOfBirth ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$pn", player.ParentName ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$pe", player.ParentEmail ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$pp", player.ParentPhone ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$mn", player.MedicalNotes ?? (object)DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public void DeletePlayer(int id)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM Players WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
    }

    public string ExportRosterCsv(int seasonId)
    {
        var players = GetPlayers(seasonId);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Jersey,FirstName,LastName,Position,DateOfBirth,ParentName,ParentEmail,ParentPhone,MedicalNotes");
        foreach (var p in players)
        {
            sb.AppendLine($"\"{p.JerseyNumber}\",\"{p.FirstName}\",\"{p.LastName}\",\"{p.Position}\",\"{p.DateOfBirth}\",\"{p.ParentName}\",\"{p.ParentEmail}\",\"{p.ParentPhone}\",\"{p.MedicalNotes}\"");
        }
        return sb.ToString();
    }
}
