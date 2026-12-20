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
                Notes TEXT,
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
                EmergencyContact TEXT,
                UniformNotes TEXT,
                Goals INTEGER DEFAULT 0,
                Assists INTEGER DEFAULT 0,
                FOREIGN KEY(SeasonId) REFERENCES Seasons(Id)
            );

            CREATE TABLE IF NOT EXISTS Events (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SeasonId INTEGER NOT NULL,
                Type TEXT NOT NULL,
                Title TEXT NOT NULL,
                Date TEXT NOT NULL,
                Time TEXT,
                Location TEXT,
                Opponent TEXT,
                OurScore INTEGER,
                TheirScore INTEGER,
                Notes TEXT,
                FOREIGN KEY(SeasonId) REFERENCES Seasons(Id)
            );

            CREATE TABLE IF NOT EXISTS Attendance (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                EventId INTEGER NOT NULL,
                PlayerId INTEGER NOT NULL,
                Present INTEGER DEFAULT 0,
                Note TEXT,
                UNIQUE(EventId, PlayerId),
                FOREIGN KEY(EventId) REFERENCES Events(Id),
                FOREIGN KEY(PlayerId) REFERENCES Players(Id)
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
            INSERT INTO Sports (Name) VALUES ('Soccer'), ('Basketball'), ('Netball'), ('AFL'), ('Cricket'), ('Rugby'), ('Hockey'), ('Touch Football');
            INSERT INTO Seasons (SportId, Name, Year, Notes) VALUES (1, '2026 Winter U10', 2026, 'Sample season');
        ";
        cmd.ExecuteNonQuery();
    }

    // --- Sports ---
    public List<Sport> GetSports()
    {
        var list = new List<Sport>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, Name FROM Sports ORDER BY Name";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            list.Add(new Sport { Id = reader.GetInt32(0), Name = reader.GetString(1) });
        return list;
    }

    public void AddSport(string name)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT OR IGNORE INTO Sports (Name) VALUES ($name)";
        cmd.Parameters.AddWithValue("$name", name.Trim());
        cmd.ExecuteNonQuery();
    }

    // --- Seasons ---
    public List<Season> GetSeasons()
    {
        var list = new List<Season>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT s.Id, s.SportId, s.Name, s.Year, s.StartDate, s.EndDate, sp.Name, s.Notes
            FROM Seasons s JOIN Sports sp ON s.SportId = sp.Id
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
                SportName = reader.GetString(6),
                Notes = reader.IsDBNull(7) ? null : reader.GetString(7)
            });
        }
        return list;
    }

    public void AddSeason(Season season)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "INSERT INTO Seasons (SportId, Name, Year, StartDate, EndDate, Notes) VALUES ($sportId, $name, $year, $start, $end, $notes)";
        cmd.Parameters.AddWithValue("$sportId", season.SportId);
        cmd.Parameters.AddWithValue("$name", season.Name);
        cmd.Parameters.AddWithValue("$year", season.Year);
        cmd.Parameters.AddWithValue("$start", season.StartDate ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$end", season.EndDate ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$notes", season.Notes ?? (object)DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public void UpdateSeasonNotes(int seasonId, string notes)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE Seasons SET Notes = $notes WHERE Id = $id";
        cmd.Parameters.AddWithValue("$notes", notes);
        cmd.Parameters.AddWithValue("$id", seasonId);
        cmd.ExecuteNonQuery();
    }

    // --- Players ---
    public List<Player> GetPlayers(int seasonId)
    {
        var list = new List<Player>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, SeasonId, FirstName, LastName, JerseyNumber, Position, DateOfBirth, ParentName, ParentEmail, ParentPhone, MedicalNotes, EmergencyContact, UniformNotes, Goals, Assists FROM Players WHERE SeasonId = $sid ORDER BY LastName, FirstName";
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
                MedicalNotes = reader.IsDBNull(10) ? null : reader.GetString(10),
                EmergencyContact = reader.IsDBNull(11) ? null : reader.GetString(11),
                UniformNotes = reader.IsDBNull(12) ? null : reader.GetString(12),
                Goals = reader.IsDBNull(13) ? 0 : reader.GetInt32(13),
                Assists = reader.IsDBNull(14) ? 0 : reader.GetInt32(14)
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
            cmd.CommandText = @"INSERT INTO Players (SeasonId, FirstName, LastName, JerseyNumber, Position, DateOfBirth, ParentName, ParentEmail, ParentPhone, MedicalNotes, EmergencyContact, UniformNotes, Goals, Assists)
                                VALUES ($sid, $fn, $ln, $jn, $pos, $dob, $pn, $pe, $pp, $mn, $ec, $un, $goals, $assists)";
        }
        else
        {
            cmd.CommandText = @"UPDATE Players SET FirstName=$fn, LastName=$ln, JerseyNumber=$jn, Position=$pos, DateOfBirth=$dob,
                                ParentName=$pn, ParentEmail=$pe, ParentPhone=$pp, MedicalNotes=$mn, EmergencyContact=$ec, UniformNotes=$un, Goals=$goals, Assists=$assists WHERE Id=$id";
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
        cmd.Parameters.AddWithValue("$ec", player.EmergencyContact ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$un", player.UniformNotes ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$goals", player.Goals);
        cmd.Parameters.AddWithValue("$assists", player.Assists);
        cmd.ExecuteNonQuery();
    }

    public void DeletePlayer(int id)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        using var tx = connection.BeginTransaction();
        var cmd = connection.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "PRAGMA foreign_keys = ON; DELETE FROM Attendance WHERE PlayerId = $id; DELETE FROM Players WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
        tx.Commit();
    }

    public void CopyRosterToSeason(int fromSeasonId, int toSeasonId)
    {
        var players = GetPlayers(fromSeasonId);
        foreach (var p in players)
        {
            p.Id = 0;
            p.SeasonId = toSeasonId;
            SavePlayer(p);
        }
    }

    // --- Events ---
    public List<GameEvent> GetEvents(int seasonId)
    {
        var list = new List<GameEvent>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, SeasonId, Type, Title, Date, Time, Location, Opponent, OurScore, TheirScore, Notes FROM Events WHERE SeasonId = $sid ORDER BY Date DESC";
        cmd.Parameters.AddWithValue("$sid", seasonId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new GameEvent
            {
                Id = reader.GetInt32(0),
                SeasonId = reader.GetInt32(1),
                Type = reader.GetString(2),
                Title = reader.GetString(3),
                Date = reader.GetString(4),
                Time = reader.IsDBNull(5) ? null : reader.GetString(5),
                Location = reader.IsDBNull(6) ? null : reader.GetString(6),
                Opponent = reader.IsDBNull(7) ? null : reader.GetString(7),
                OurScore = reader.IsDBNull(8) ? null : reader.GetInt32(8),
                TheirScore = reader.IsDBNull(9) ? null : reader.GetInt32(9),
                Notes = reader.IsDBNull(10) ? null : reader.GetString(10)
            });
        }
        return list;
    }

    public void SaveEvent(GameEvent ev)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        if (ev.Id == 0)
        {
            cmd.CommandText = @"INSERT INTO Events (SeasonId, Type, Title, Date, Time, Location, Opponent, OurScore, TheirScore, Notes)
                                VALUES ($sid, $type, $title, $date, $time, $loc, $opp, $os, $ts, $notes)";
        }
        else
        {
            cmd.CommandText = @"UPDATE Events SET Type=$type, Title=$title, Date=$date, Time=$time, Location=$loc, Opponent=$opp,
                                OurScore=$os, TheirScore=$ts, Notes=$notes WHERE Id=$id";
            cmd.Parameters.AddWithValue("$id", ev.Id);
        }
        cmd.Parameters.AddWithValue("$sid", ev.SeasonId);
        cmd.Parameters.AddWithValue("$type", ev.Type);
        cmd.Parameters.AddWithValue("$title", ev.Title);
        cmd.Parameters.AddWithValue("$date", ev.Date);
        cmd.Parameters.AddWithValue("$time", ev.Time ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$loc", ev.Location ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$opp", ev.Opponent ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$os", ev.OurScore ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$ts", ev.TheirScore ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("$notes", ev.Notes ?? (object)DBNull.Value);
        cmd.ExecuteNonQuery();
    }

    public void DeleteEvent(int id)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        using var tx = connection.BeginTransaction();
        var cmd = connection.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = "PRAGMA foreign_keys = ON; DELETE FROM Attendance WHERE EventId = $id; DELETE FROM Events WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", id);
        cmd.ExecuteNonQuery();
        tx.Commit();
    }

    // --- Attendance ---
    public List<Attendance> GetAttendance(int eventId)
    {
        var list = new List<Attendance>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT a.Id, a.EventId, a.PlayerId, a.Present, a.Note, p.FirstName || ' ' || COALESCE(p.LastName,'') , p.JerseyNumber
            FROM Attendance a
            JOIN Players p ON a.PlayerId = p.Id
            WHERE a.EventId = $eid
            ORDER BY p.LastName, p.FirstName
        ";
        cmd.Parameters.AddWithValue("$eid", eventId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Attendance
            {
                Id = reader.GetInt32(0),
                EventId = reader.GetInt32(1),
                PlayerId = reader.GetInt32(2),
                Present = reader.GetInt32(3) == 1,
                Note = reader.IsDBNull(4) ? null : reader.GetString(4),
                PlayerName = reader.GetString(5).Trim(),
                JerseyNumber = reader.IsDBNull(6) ? null : reader.GetString(6)
            });
        }
        return list;
    }

    public void EnsureAttendanceRows(int eventId, int seasonId)
    {
        var players = GetPlayers(seasonId);
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        foreach (var p in players)
        {
            var cmd = connection.CreateCommand();
            cmd.CommandText = "INSERT OR IGNORE INTO Attendance (EventId, PlayerId, Present) VALUES ($eid, $pid, 0)";
            cmd.Parameters.AddWithValue("$eid", eventId);
            cmd.Parameters.AddWithValue("$pid", p.Id);
            cmd.ExecuteNonQuery();
        }
    }

    public void SetAttendance(int eventId, int playerId, bool present)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE Attendance SET Present = $present WHERE EventId = $eid AND PlayerId = $pid";
        cmd.Parameters.AddWithValue("$present", present ? 1 : 0);
        cmd.Parameters.AddWithValue("$eid", eventId);
        cmd.Parameters.AddWithValue("$pid", playerId);
        cmd.ExecuteNonQuery();
    }

    // --- Exports ---
    public string ExportRosterCsv(int seasonId)
    {
        var players = GetPlayers(seasonId);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Jersey,FirstName,LastName,Position,DateOfBirth,ParentName,ParentEmail,ParentPhone,EmergencyContact,MedicalNotes,UniformNotes");
        foreach (var p in players)
        {
            sb.AppendLine($"\"{Escape(p.JerseyNumber)}\",\"{Escape(p.FirstName)}\",\"{Escape(p.LastName)}\",\"{Escape(p.Position)}\",\"{Escape(p.DateOfBirth)}\",\"{Escape(p.ParentName)}\",\"{Escape(p.ParentEmail)}\",\"{Escape(p.ParentPhone)}\",\"{Escape(p.EmergencyContact)}\",\"{Escape(p.MedicalNotes)}\",\"{Escape(p.UniformNotes)}\"");
        }
        return sb.ToString();
    }

    public string ExportAttendanceCsv(int eventId)
    {
        var att = GetAttendance(eventId);
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Jersey,Player,Present,Note");
        foreach (var a in att)
            sb.AppendLine($"\"{Escape(a.JerseyNumber)}\",\"{Escape(a.PlayerName)}\",\"{(a.Present ? "Yes" : "No")}\",\"{Escape(a.Note)}\"");
        return sb.ToString();
    }

    private static string Escape(string? s) => (s ?? "").Replace("\"", "\"\"");

    // --- Backup, Restore & Export Helpers ---
    public string GetDatabasePath() => _dbPath;

    public void FlushConnections() => SqliteConnection.ClearAllPools();

    private static readonly byte[] SqliteHeader = "SQLite format 3\0"u8.ToArray();

    public async Task<(bool Success, string? ErrorMessage)> RestoreDatabaseAsync(Stream sourceStream)
    {
        var stagingPath = Path.Combine(
            Path.GetDirectoryName(_dbPath) ?? FileSystem.AppDataDirectory,
            $"SportsAssist.restore.{Guid.NewGuid():N}.tmp");

        try
        {
            await using (var tempFile = File.Create(stagingPath))
            {
                await sourceStream.CopyToAsync(tempFile);
            }

            var fileInfo = new FileInfo(stagingPath);
            if (!fileInfo.Exists || fileInfo.Length < 100)
            {
                return (false, "The selected file is too small to be a valid SQLite database backup.");
            }

            var header = new byte[16];
            await using (var checkStream = File.OpenRead(stagingPath))
            {
                int read = await checkStream.ReadAsync(header.AsMemory(0, 16));
                if (read < 16 || !header.AsSpan().SequenceEqual(SqliteHeader))
                {
                    return (false, "The selected file is not a valid SQLite database backup.");
                }
            }

            SqliteConnection.ClearAllPools();

            foreach (var suffix in new[] { "-wal", "-shm" })
            {
                var sidecar = _dbPath + suffix;
                if (File.Exists(sidecar))
                {
                    File.Delete(sidecar);
                }
            }

            File.Move(stagingPath, _dbPath, overwrite: true);
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
        finally
        {
            try
            {
                if (File.Exists(stagingPath))
                {
                    File.Delete(stagingPath);
                }
            }
            catch
            {
                // Ignore cleanup failure
            }
        }
    }

    public static string SanitizeFileName(string? input, string fallback = "Export")
    {
        if (string.IsNullOrWhiteSpace(input)) return fallback;

        var invalidChars = Path.GetInvalidFileNameChars()
            .Concat(new[] { '/', '\\', ':', '*', '?', '"', '<', '>', '|' })
            .ToHashSet();

        var chars = input.Trim().Select(c =>
            char.IsWhiteSpace(c) || invalidChars.Contains(c) ? '_' : c).ToArray();

        var cleaned = new string(chars).Trim('_', '.');
        return string.IsNullOrWhiteSpace(cleaned) ? fallback : cleaned;
    }
}
