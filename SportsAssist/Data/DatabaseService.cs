using Microsoft.Data.Sqlite;
using SportsAssist.Models;

namespace SportsAssist.Data;

public class DatabaseService
{
    private readonly string _dbPath;
    private static readonly byte[] SqliteHeader = "SQLite format 3\0"u8.ToArray();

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
                SilhouetteType TEXT DEFAULT 'Neutral',
                PhotoPath TEXT,
                CardTheme TEXT DEFAULT 'Gold',
                GamesPlayed INTEGER DEFAULT 0,
                Tackles INTEGER DEFAULT 0,
                MvpStars INTEGER DEFAULT 0,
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
                Latitude REAL,
                Longitude REAL,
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
                RsvpStatus TEXT DEFAULT 'Unknown',
                Note TEXT,
                UNIQUE(EventId, PlayerId),
                FOREIGN KEY(EventId) REFERENCES Events(Id),
                FOREIGN KEY(PlayerId) REFERENCES Players(Id)
            );

            CREATE TABLE IF NOT EXISTS Grounds (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                Address TEXT,
                Latitude REAL NOT NULL,
                Longitude REAL NOT NULL
            );

            CREATE TABLE IF NOT EXISTS FormationTemplates (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SeasonId INTEGER NOT NULL,
                Name TEXT NOT NULL,
                Notes TEXT,
                CreatedAt TEXT NOT NULL,
                FOREIGN KEY(SeasonId) REFERENCES Seasons(Id)
            );

            CREATE TABLE IF NOT EXISTS FormationSlots (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                TemplateId INTEGER NOT NULL,
                PlayerId INTEGER NOT NULL,
                NormX REAL NOT NULL,
                NormY REAL NOT NULL,
                UNIQUE(TemplateId, PlayerId),
                FOREIGN KEY(TemplateId) REFERENCES FormationTemplates(Id),
                FOREIGN KEY(PlayerId) REFERENCES Players(Id)
            );

            CREATE TABLE IF NOT EXISTS GameRotations (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                SeasonId INTEGER NOT NULL,
                EventId INTEGER NOT NULL DEFAULT 0,
                PlayerId INTEGER NOT NULL,
                Quarter INTEGER NOT NULL,
                Played INTEGER NOT NULL DEFAULT 1,
                UNIQUE(SeasonId, EventId, PlayerId, Quarter),
                FOREIGN KEY(SeasonId) REFERENCES Seasons(Id),
                FOREIGN KEY(PlayerId) REFERENCES Players(Id)
            );

            CREATE TABLE IF NOT EXISTS EventDuties (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                EventId INTEGER NOT NULL,
                Role TEXT NOT NULL,
                AssignedTo TEXT,
                Notes TEXT,
                FOREIGN KEY(EventId) REFERENCES Events(Id)
            );
        ";
        cmd.ExecuteNonQuery();

        // Safe migrations for existing v1.0.0 databases
        EnsureColumnExists(connection, "Players", "SilhouetteType", "TEXT DEFAULT 'Neutral'");
        EnsureColumnExists(connection, "Players", "PhotoPath", "TEXT");
        EnsureColumnExists(connection, "Players", "CardTheme", "TEXT DEFAULT 'Gold'");
        EnsureColumnExists(connection, "Players", "GamesPlayed", "INTEGER DEFAULT 0");
        EnsureColumnExists(connection, "Players", "Tackles", "INTEGER DEFAULT 0");
        EnsureColumnExists(connection, "Players", "MvpStars", "INTEGER DEFAULT 0");

        EnsureColumnExists(connection, "Events", "Latitude", "REAL");
        EnsureColumnExists(connection, "Events", "Longitude", "REAL");

        EnsureColumnExists(connection, "Attendance", "RsvpStatus", "TEXT DEFAULT 'Unknown'");

        // Seed if empty
        cmd.CommandText = "SELECT COUNT(*) FROM Sports";
        var count = Convert.ToInt32(cmd.ExecuteScalar());
        if (count == 0)
        {
            SeedData(connection);
        }
    }

    private static void EnsureColumnExists(SqliteConnection connection, string table, string column, string definition)
    {
        var checkCmd = connection.CreateCommand();
        checkCmd.CommandText = $"PRAGMA table_info({table});";
        var exists = false;
        using (var reader = checkCmd.ExecuteReader())
        {
            while (reader.Read())
            {
                if (string.Equals(reader.GetString(1), column, StringComparison.OrdinalIgnoreCase))
                {
                    exists = true;
                    break;
                }
            }
        }

        if (!exists)
        {
            var alter = connection.CreateCommand();
            alter.CommandText = $"ALTER TABLE {table} ADD COLUMN {column} {definition};";
            alter.ExecuteNonQuery();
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
            SELECT s.Id, s.SportId, s.Name, s.Year, s.StartDate, s.EndDate, s.Notes, sp.Name
            FROM Seasons s
            JOIN Sports sp ON s.SportId = sp.Id
            ORDER BY s.Year DESC, s.Id DESC";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Season
            {
                Id = reader.GetInt32(0),
                SportId = reader.GetInt32(1),
                Name = reader.GetString(2),
                Year = reader.IsDBNull(3) ? DateTime.Now.Year : reader.GetInt32(3),
                StartDate = reader.IsDBNull(4) ? null : reader.GetString(4),
                EndDate = reader.IsDBNull(5) ? null : reader.GetString(5),
                Notes = reader.IsDBNull(6) ? null : reader.GetString(6),
                SportName = reader.GetString(7)
            });
        }
        return list;
    }

    public Season? GetSeasonById(int seasonId) => GetSeasons().FirstOrDefault(s => s.Id == seasonId);

    public int AddSeason(Season season)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO Seasons (SportId, Name, Year, StartDate, EndDate, Notes)
            VALUES ($sportId, $name, $year, $start, $end, $notes);
            SELECT last_insert_rowid();";
        cmd.Parameters.AddWithValue("$sportId", season.SportId);
        cmd.Parameters.AddWithValue("$name", season.Name);
        cmd.Parameters.AddWithValue("$year", season.Year);
        cmd.Parameters.AddWithValue("$start", (object?)season.StartDate ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$end", (object?)season.EndDate ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$notes", (object?)season.Notes ?? DBNull.Value);
        return Convert.ToInt32(cmd.ExecuteScalar());
    }

    // --- Players ---
    public List<Player> GetPlayers(int seasonId)
    {
        var list = new List<Player>();
        var attMap = GetPlayerAttendanceMap(seasonId);

        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, SeasonId, FirstName, LastName, JerseyNumber, Position, DateOfBirth,
                   ParentName, ParentEmail, ParentPhone, MedicalNotes, EmergencyContact, UniformNotes,
                   Goals, Assists, SilhouetteType, PhotoPath, CardTheme, GamesPlayed, Tackles, MvpStars
            FROM Players
            WHERE SeasonId = $seasonId
            ORDER BY FirstName, LastName";
        cmd.Parameters.AddWithValue("$seasonId", seasonId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var id = reader.GetInt32(0);
            attMap.TryGetValue(id, out var att);
            int attPct = att.Total > 0 ? (int)Math.Round((double)att.Present / att.Total * 100.0) : 0;

            list.Add(new Player
            {
                Id = id,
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
                Assists = reader.IsDBNull(14) ? 0 : reader.GetInt32(14),
                SilhouetteType = reader.IsDBNull(15) ? "Neutral" : reader.GetString(15),
                PhotoPath = reader.IsDBNull(16) ? null : reader.GetString(16),
                CardTheme = reader.IsDBNull(17) ? "Gold" : reader.GetString(17),
                GamesPlayed = reader.IsDBNull(18) ? 0 : reader.GetInt32(18),
                Tackles = reader.IsDBNull(19) ? 0 : reader.GetInt32(19),
                MvpStars = reader.IsDBNull(20) ? 0 : reader.GetInt32(20),
                AttendedSessions = att.Present,
                TotalSessions = att.Total,
                AttendancePercent = attPct
            });
        }
        return list;
    }

    public Dictionary<int, (int Present, int Total)> GetPlayerAttendanceMap(int seasonId)
    {
        var map = new Dictionary<int, (int Present, int Total)>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT a.PlayerId, SUM(CASE WHEN a.Present = 1 THEN 1 ELSE 0 END), COUNT(*)
            FROM Attendance a
            JOIN Events e ON a.EventId = e.Id
            WHERE e.SeasonId = $seasonId
            GROUP BY a.PlayerId";
        cmd.Parameters.AddWithValue("$seasonId", seasonId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            map[reader.GetInt32(0)] = (reader.GetInt32(1), reader.GetInt32(2));
        }
        return map;
    }

    public void SavePlayer(Player p)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        if (p.Id == 0)
        {
            cmd.CommandText = @"
                INSERT INTO Players (
                    SeasonId, FirstName, LastName, JerseyNumber, Position, DateOfBirth,
                    ParentName, ParentEmail, ParentPhone, MedicalNotes, EmergencyContact, UniformNotes,
                    Goals, Assists, SilhouetteType, PhotoPath, CardTheme, GamesPlayed, Tackles, MvpStars
                ) VALUES (
                    $seasonId, $fn, $ln, $jersey, $pos, $dob,
                    $pname, $pemail, $pphone, $med, $emerg, $unif,
                    $goals, $assists, $sil, $photo, $theme, $games, $tackles, $mvp
                );";
        }
        else
        {
            cmd.CommandText = @"
                UPDATE Players SET
                    FirstName = $fn, LastName = $ln, JerseyNumber = $jersey, Position = $pos, DateOfBirth = $dob,
                    ParentName = $pname, ParentEmail = $pemail, ParentPhone = $pphone,
                    MedicalNotes = $med, EmergencyContact = $emerg, UniformNotes = $unif,
                    Goals = $goals, Assists = $assists,
                    SilhouetteType = $sil, PhotoPath = $photo, CardTheme = $theme,
                    GamesPlayed = $games, Tackles = $tackles, MvpStars = $mvp
                WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", p.Id);
        }

        cmd.Parameters.AddWithValue("$seasonId", p.SeasonId);
        cmd.Parameters.AddWithValue("$fn", p.FirstName);
        cmd.Parameters.AddWithValue("$ln", (object?)p.LastName ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$jersey", (object?)p.JerseyNumber ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$pos", (object?)p.Position ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$dob", (object?)p.DateOfBirth ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$pname", (object?)p.ParentName ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$pemail", (object?)p.ParentEmail ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$pphone", (object?)p.ParentPhone ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$med", (object?)p.MedicalNotes ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$emerg", (object?)p.EmergencyContact ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$unif", (object?)p.UniformNotes ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$goals", Math.Max(0, p.Goals));
        cmd.Parameters.AddWithValue("$assists", Math.Max(0, p.Assists));
        cmd.Parameters.AddWithValue("$sil", string.IsNullOrWhiteSpace(p.SilhouetteType) ? "Neutral" : p.SilhouetteType);
        cmd.Parameters.AddWithValue("$photo", (object?)p.PhotoPath ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$theme", string.IsNullOrWhiteSpace(p.CardTheme) ? "Gold" : p.CardTheme);
        cmd.Parameters.AddWithValue("$games", Math.Max(0, p.GamesPlayed));
        cmd.Parameters.AddWithValue("$tackles", Math.Max(0, p.Tackles));
        cmd.Parameters.AddWithValue("$mvp", Math.Max(0, p.MvpStars));
        cmd.ExecuteNonQuery();
    }

    public void IncrementPlayerStat(int playerId, string statColumn, int delta = 1)
    {
        var allowed = new HashSet<string> { "GamesPlayed", "Goals", "Assists", "Tackles", "MvpStars" };
        if (!allowed.Contains(statColumn)) return;

        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = $"UPDATE Players SET {statColumn} = MAX(0, COALESCE({statColumn}, 0) + $delta) WHERE Id = $id";
        cmd.Parameters.AddWithValue("$delta", delta);
        cmd.Parameters.AddWithValue("$id", playerId);
        cmd.ExecuteNonQuery();
    }

    public void DeletePlayer(int playerId)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        using var tx = connection.BeginTransaction();

        var cmd = connection.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            DELETE FROM Attendance WHERE PlayerId = $id;
            DELETE FROM FormationSlots WHERE PlayerId = $id;
            DELETE FROM GameRotations WHERE PlayerId = $id;
            DELETE FROM Players WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", playerId);
        cmd.ExecuteNonQuery();

        tx.Commit();
    }

    public void CopyRoster(int fromSeasonId, int toSeasonId)
    {
        var players = GetPlayers(fromSeasonId);
        foreach (var p in players)
        {
            p.Id = 0;
            p.SeasonId = toSeasonId;
            p.GamesPlayed = 0;
            p.Goals = 0;
            p.Assists = 0;
            p.Tackles = 0;
            p.MvpStars = 0;
            SavePlayer(p);
        }
    }

    // --- Events ---
    public List<GameEvent> GetEvents(int seasonId)
    {
        var list = new List<GameEvent>();
        var rsvpCounts = GetEventRsvpCounts(seasonId);

        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, SeasonId, Type, Title, Date, Time, Location, Latitude, Longitude,
                   Opponent, OurScore, TheirScore, Notes
            FROM Events
            WHERE SeasonId = $seasonId
            ORDER BY Date DESC, Time DESC, Id DESC";
        cmd.Parameters.AddWithValue("$seasonId", seasonId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var id = reader.GetInt32(0);
            string rsvpSummary = "";
            if (rsvpCounts.TryGetValue(id, out var rc) && (rc.In + rc.Maybe + rc.Out) > 0)
            {
                rsvpSummary = $"RSVP: {rc.In} In · {rc.Maybe} Maybe · {rc.Out} Out";
            }

            list.Add(new GameEvent
            {
                Id = id,
                SeasonId = reader.GetInt32(1),
                Type = reader.GetString(2),
                Title = reader.GetString(3),
                Date = reader.GetString(4),
                Time = reader.IsDBNull(5) ? null : reader.GetString(5),
                Location = reader.IsDBNull(6) ? null : reader.GetString(6),
                Latitude = reader.IsDBNull(7) ? null : reader.GetDouble(7),
                Longitude = reader.IsDBNull(8) ? null : reader.GetDouble(8),
                Opponent = reader.IsDBNull(9) ? null : reader.GetString(9),
                OurScore = reader.IsDBNull(10) ? null : reader.GetInt32(10),
                TheirScore = reader.IsDBNull(11) ? null : reader.GetInt32(11),
                Notes = reader.IsDBNull(12) ? null : reader.GetString(12),
                RsvpSummary = rsvpSummary
            });
        }
        return list;
    }

    private Dictionary<int, (int In, int Maybe, int Out)> GetEventRsvpCounts(int seasonId)
    {
        var map = new Dictionary<int, (int In, int Maybe, int Out)>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT a.EventId,
                   SUM(CASE WHEN a.RsvpStatus = 'In' THEN 1 ELSE 0 END),
                   SUM(CASE WHEN a.RsvpStatus = 'Maybe' THEN 1 ELSE 0 END),
                   SUM(CASE WHEN a.RsvpStatus = 'Out' THEN 1 ELSE 0 END)
            FROM Attendance a
            JOIN Events e ON a.EventId = e.Id
            WHERE e.SeasonId = $seasonId
            GROUP BY a.EventId";
        cmd.Parameters.AddWithValue("$seasonId", seasonId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            map[reader.GetInt32(0)] = (reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3));
        }
        return map;
    }

    public int SaveEvent(GameEvent ev)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        if (ev.Id == 0)
        {
            cmd.CommandText = @"
                INSERT INTO Events (SeasonId, Type, Title, Date, Time, Location, Latitude, Longitude, Opponent, OurScore, TheirScore, Notes)
                VALUES ($seasonId, $type, $title, $date, $time, $loc, $lat, $lon, $opp, $our, $their, $notes);
                SELECT last_insert_rowid();";
        }
        else
        {
            cmd.CommandText = @"
                UPDATE Events SET
                    Type = $type, Title = $title, Date = $date, Time = $time,
                    Location = $loc, Latitude = $lat, Longitude = $lon,
                    Opponent = $opp, OurScore = $our, TheirScore = $their, Notes = $notes
                WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", ev.Id);
        }

        cmd.Parameters.AddWithValue("$seasonId", ev.SeasonId);
        cmd.Parameters.AddWithValue("$type", ev.Type);
        cmd.Parameters.AddWithValue("$title", ev.Title);
        cmd.Parameters.AddWithValue("$date", ev.Date);
        cmd.Parameters.AddWithValue("$time", (object?)ev.Time ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$loc", (object?)ev.Location ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$lat", ev.Latitude.HasValue ? ev.Latitude.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$lon", ev.Longitude.HasValue ? ev.Longitude.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$opp", (object?)ev.Opponent ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$our", ev.OurScore.HasValue ? ev.OurScore.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$their", ev.TheirScore.HasValue ? ev.TheirScore.Value : DBNull.Value);
        cmd.Parameters.AddWithValue("$notes", (object?)ev.Notes ?? DBNull.Value);

        if (ev.Id == 0)
        {
            ev.Id = Convert.ToInt32(cmd.ExecuteScalar());
        }
        else
        {
            cmd.ExecuteNonQuery();
        }
        return ev.Id;
    }

    public void UpdateEventScore(int eventId, int ourScore, int theirScore)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "UPDATE Events SET OurScore = $our, TheirScore = $their WHERE Id = $id";
        cmd.Parameters.AddWithValue("$our", ourScore);
        cmd.Parameters.AddWithValue("$their", theirScore);
        cmd.Parameters.AddWithValue("$id", eventId);
        cmd.ExecuteNonQuery();
    }

    public void DeleteEvent(int eventId)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        using var tx = connection.BeginTransaction();
        var cmd = connection.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            DELETE FROM Attendance WHERE EventId = $id;
            DELETE FROM EventDuties WHERE EventId = $id;
            DELETE FROM GameRotations WHERE EventId = $id;
            DELETE FROM Events WHERE Id = $id;";
        cmd.Parameters.AddWithValue("$id", eventId);
        cmd.ExecuteNonQuery();
        tx.Commit();
    }

    // --- Attendance & RSVP ---
    public void EnsureAttendanceRows(int eventId, int seasonId)
    {
        var players = GetPlayers(seasonId);
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        foreach (var p in players)
        {
            var cmd = connection.CreateCommand();
            cmd.CommandText = "INSERT OR IGNORE INTO Attendance (EventId, PlayerId, Present, RsvpStatus) VALUES ($ev, $pl, 0, 'Unknown')";
            cmd.Parameters.AddWithValue("$ev", eventId);
            cmd.Parameters.AddWithValue("$pl", p.Id);
            cmd.ExecuteNonQuery();
        }
    }

    public List<Attendance> GetAttendance(int eventId)
    {
        var list = new List<Attendance>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT a.Id, a.EventId, a.PlayerId, a.Present, COALESCE(a.RsvpStatus, 'Unknown'), a.Note,
                   p.FirstName, p.LastName, p.JerseyNumber
            FROM Attendance a
            JOIN Players p ON a.PlayerId = p.Id
            WHERE a.EventId = $ev
            ORDER BY p.FirstName, p.LastName";
        cmd.Parameters.AddWithValue("$ev", eventId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            var fn = reader.GetString(6);
            var ln = reader.IsDBNull(7) ? "" : reader.GetString(7);
            list.Add(new Attendance
            {
                Id = reader.GetInt32(0),
                EventId = reader.GetInt32(1),
                PlayerId = reader.GetInt32(2),
                Present = reader.GetInt32(3) == 1,
                RsvpStatus = reader.GetString(4),
                Note = reader.IsDBNull(5) ? null : reader.GetString(5),
                PlayerName = $"{fn} {ln}".Trim(),
                JerseyNumber = reader.IsDBNull(8) ? null : reader.GetString(8)
            });
        }
        return list;
    }

    public void SetAttendance(int eventId, int playerId, bool present)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO Attendance (EventId, PlayerId, Present) VALUES ($ev, $pl, $pr)
            ON CONFLICT(EventId, PlayerId) DO UPDATE SET Present = $pr";
        cmd.Parameters.AddWithValue("$ev", eventId);
        cmd.Parameters.AddWithValue("$pl", playerId);
        cmd.Parameters.AddWithValue("$pr", present ? 1 : 0);
        cmd.ExecuteNonQuery();
    }

    public void SetRsvpStatus(int eventId, int playerId, string status)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            INSERT INTO Attendance (EventId, PlayerId, Present, RsvpStatus) VALUES ($ev, $pl, 0, $st)
            ON CONFLICT(EventId, PlayerId) DO UPDATE SET RsvpStatus = $st";
        cmd.Parameters.AddWithValue("$ev", eventId);
        cmd.Parameters.AddWithValue("$pl", playerId);
        cmd.Parameters.AddWithValue("$st", status);
        cmd.ExecuteNonQuery();
    }

    public Dictionary<int, string> GetRsvpMapForEvent(int eventId)
    {
        var map = new Dictionary<int, string>();
        foreach (var a in GetAttendance(eventId))
        {
            map[a.PlayerId] = a.RsvpStatus;
        }
        return map;
    }

    // --- Saved Grounds (OpenStreetMap) ---
    public List<Ground> GetGrounds()
    {
        var list = new List<Ground>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, Name, Address, Latitude, Longitude FROM Grounds ORDER BY Name";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Ground
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Address = reader.IsDBNull(2) ? null : reader.GetString(2),
                Latitude = reader.GetDouble(3),
                Longitude = reader.GetDouble(4)
            });
        }
        return list;
    }

    public void SaveGround(Ground g)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        if (g.Id == 0)
        {
            cmd.CommandText = @"
                INSERT INTO Grounds (Name, Address, Latitude, Longitude)
                VALUES ($name, $addr, $lat, $lon);";
        }
        else
        {
            cmd.CommandText = @"
                UPDATE Grounds SET Name = $name, Address = $addr, Latitude = $lat, Longitude = $lon
                WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", g.Id);
        }
        cmd.Parameters.AddWithValue("$name", g.Name.Trim());
        cmd.Parameters.AddWithValue("$addr", (object?)g.Address ?? DBNull.Value);
        cmd.Parameters.AddWithValue("$lat", g.Latitude);
        cmd.Parameters.AddWithValue("$lon", g.Longitude);
        cmd.ExecuteNonQuery();
    }

    public void DeleteGround(int groundId)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM Grounds WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", groundId);
        cmd.ExecuteNonQuery();
    }

    // --- Formation Templates & Slots ---
    public List<FormationTemplate> GetFormationTemplates(int seasonId)
    {
        var list = new List<FormationTemplate>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, SeasonId, Name, Notes, CreatedAt
            FROM FormationTemplates
            WHERE SeasonId = $seasonId
            ORDER BY Id DESC";
        cmd.Parameters.AddWithValue("$seasonId", seasonId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new FormationTemplate
            {
                Id = reader.GetInt32(0),
                SeasonId = reader.GetInt32(1),
                Name = reader.GetString(2),
                Notes = reader.IsDBNull(3) ? null : reader.GetString(3),
                CreatedAt = reader.GetString(4)
            });
        }
        return list;
    }

    public List<FormationSlot> GetFormationSlots(int templateId)
    {
        var list = new List<FormationSlot>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT Id, TemplateId, PlayerId, NormX, NormY
            FROM FormationSlots
            WHERE TemplateId = $tid";
        cmd.Parameters.AddWithValue("$tid", templateId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new FormationSlot
            {
                Id = reader.GetInt32(0),
                TemplateId = reader.GetInt32(1),
                PlayerId = reader.GetInt32(2),
                NormX = reader.GetDouble(3),
                NormY = reader.GetDouble(4)
            });
        }
        return list;
    }

    public int SaveFormationTemplate(FormationTemplate template, List<FormationSlot> slots)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        using var tx = connection.BeginTransaction();

        var cmd = connection.CreateCommand();
        cmd.Transaction = tx;
        if (template.Id == 0)
        {
            cmd.CommandText = @"
                INSERT INTO FormationTemplates (SeasonId, Name, Notes, CreatedAt)
                VALUES ($seasonId, $name, $notes, $created);
                SELECT last_insert_rowid();";
            cmd.Parameters.AddWithValue("$seasonId", template.SeasonId);
            cmd.Parameters.AddWithValue("$name", template.Name.Trim());
            cmd.Parameters.AddWithValue("$notes", (object?)template.Notes ?? DBNull.Value);
            cmd.Parameters.AddWithValue("$created", string.IsNullOrWhiteSpace(template.CreatedAt) ? DateTime.Now.ToString("yyyy-MM-dd HH:mm") : template.CreatedAt);
            template.Id = Convert.ToInt32(cmd.ExecuteScalar());
        }
        else
        {
            cmd.CommandText = @"
                UPDATE FormationTemplates SET Name = $name, Notes = $notes WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", template.Id);
            cmd.Parameters.AddWithValue("$name", template.Name.Trim());
            cmd.Parameters.AddWithValue("$notes", (object?)template.Notes ?? DBNull.Value);
            cmd.ExecuteNonQuery();
        }

        var del = connection.CreateCommand();
        del.Transaction = tx;
        del.CommandText = "DELETE FROM FormationSlots WHERE TemplateId = $tid";
        del.Parameters.AddWithValue("$tid", template.Id);
        del.ExecuteNonQuery();

        foreach (var s in slots)
        {
            var ins = connection.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = @"
                INSERT INTO FormationSlots (TemplateId, PlayerId, NormX, NormY)
                VALUES ($tid, $pid, $x, $y)";
            ins.Parameters.AddWithValue("$tid", template.Id);
            ins.Parameters.AddWithValue("$pid", s.PlayerId);
            ins.Parameters.AddWithValue("$x", Math.Clamp(s.NormX, 0.05, 0.95));
            ins.Parameters.AddWithValue("$y", Math.Clamp(s.NormY, 0.05, 0.95));
            ins.ExecuteNonQuery();
        }

        tx.Commit();
        return template.Id;
    }

    public void DeleteFormationTemplate(int templateId)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        using var tx = connection.BeginTransaction();
        var cmd = connection.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = @"
            DELETE FROM FormationSlots WHERE TemplateId = $tid;
            DELETE FROM FormationTemplates WHERE Id = $tid;";
        cmd.Parameters.AddWithValue("$tid", templateId);
        cmd.ExecuteNonQuery();
        tx.Commit();
    }

    // --- Fair Game-Time & Bench Rotations ---
    public Dictionary<int, int> GetQuartersPlayedMap(int seasonId, int eventId = 0)
    {
        var map = new Dictionary<int, int>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = @"
            SELECT PlayerId, COUNT(*)
            FROM GameRotations
            WHERE SeasonId = $seasonId AND EventId = $eventId AND Played = 1
            GROUP BY PlayerId";
        cmd.Parameters.AddWithValue("$seasonId", seasonId);
        cmd.Parameters.AddWithValue("$eventId", eventId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            map[reader.GetInt32(0)] = reader.GetInt32(1);
        }
        return map;
    }

    public void LogQuarterPlayed(int seasonId, int eventId, int quarter, IEnumerable<int> onFieldPlayerIds)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        using var tx = connection.BeginTransaction();

        var del = connection.CreateCommand();
        del.Transaction = tx;
        del.CommandText = "DELETE FROM GameRotations WHERE SeasonId = $sid AND EventId = $eid AND Quarter = $q";
        del.Parameters.AddWithValue("$sid", seasonId);
        del.Parameters.AddWithValue("$eid", eventId);
        del.Parameters.AddWithValue("$q", quarter);
        del.ExecuteNonQuery();

        foreach (var pid in onFieldPlayerIds.Distinct())
        {
            var ins = connection.CreateCommand();
            ins.Transaction = tx;
            ins.CommandText = @"
                INSERT INTO GameRotations (SeasonId, EventId, PlayerId, Quarter, Played)
                VALUES ($sid, $eid, $pid, $q, 1)";
            ins.Parameters.AddWithValue("$sid", seasonId);
            ins.Parameters.AddWithValue("$eid", eventId);
            ins.Parameters.AddWithValue("$pid", pid);
            ins.Parameters.AddWithValue("$q", quarter);
            ins.ExecuteNonQuery();
        }

        tx.Commit();
    }

    public void ResetGameRotations(int seasonId, int eventId = 0)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM GameRotations WHERE SeasonId = $sid AND EventId = $eid";
        cmd.Parameters.AddWithValue("$sid", seasonId);
        cmd.Parameters.AddWithValue("$eid", eventId);
        cmd.ExecuteNonQuery();
    }

    // --- Weekly Parent Duty Roster ---
    public List<EventDuty> GetEventDuties(int eventId)
    {
        var list = new List<EventDuty>();
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "SELECT Id, EventId, Role, AssignedTo, Notes FROM EventDuties WHERE EventId = $eid ORDER BY Id";
        cmd.Parameters.AddWithValue("$eid", eventId);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new EventDuty
            {
                Id = reader.GetInt32(0),
                EventId = reader.GetInt32(1),
                Role = reader.GetString(2),
                AssignedTo = reader.IsDBNull(3) ? null : reader.GetString(3),
                Notes = reader.IsDBNull(4) ? null : reader.GetString(4)
            });
        }
        return list;
    }

    public void EnsureDefaultDuties(int eventId)
    {
        if (GetEventDuties(eventId).Count > 0) return;

        var defaults = new[]
        {
            "Oranges / Half-Time Snacks",
            "Bibs / Jersey Wash",
            "First Aid Kit",
            "Goal Umpire / Scorer"
        };

        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        foreach (var role in defaults)
        {
            var cmd = connection.CreateCommand();
            cmd.CommandText = "INSERT INTO EventDuties (EventId, Role, AssignedTo, Notes) VALUES ($eid, $role, '', '')";
            cmd.Parameters.AddWithValue("$eid", eventId);
            cmd.Parameters.AddWithValue("$role", role);
            cmd.ExecuteNonQuery();
        }
    }

    public void SaveEventDuty(EventDuty duty)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        if (duty.Id == 0)
        {
            cmd.CommandText = "INSERT INTO EventDuties (EventId, Role, AssignedTo, Notes) VALUES ($eid, $role, $assigned, $notes)";
            cmd.Parameters.AddWithValue("$eid", duty.EventId);
        }
        else
        {
            cmd.CommandText = "UPDATE EventDuties SET Role = $role, AssignedTo = $assigned, Notes = $notes WHERE Id = $id";
            cmd.Parameters.AddWithValue("$id", duty.Id);
        }
        cmd.Parameters.AddWithValue("$role", duty.Role.Trim());
        cmd.Parameters.AddWithValue("$assigned", (object?)duty.AssignedTo?.Trim() ?? "");
        cmd.Parameters.AddWithValue("$notes", (object?)duty.Notes?.Trim() ?? "");
        cmd.ExecuteNonQuery();
    }

    public void DeleteEventDuty(int dutyId)
    {
        using var connection = new SqliteConnection($"Data Source={_dbPath}");
        connection.Open();
        var cmd = connection.CreateCommand();
        cmd.CommandText = "DELETE FROM EventDuties WHERE Id = $id";
        cmd.Parameters.AddWithValue("$id", dutyId);
        cmd.ExecuteNonQuery();
    }

    // --- Season Summary Report ---
    public SeasonSummaryReport BuildSeasonSummary(int seasonId, string seasonName)
    {
        var season = GetSeasonById(seasonId);
        var events = GetEvents(seasonId);
        var players = GetPlayers(seasonId);

        int wins = 0, losses = 0, draws = 0;
        int scoreFor = 0, scoreAgainst = 0;
        int bestMargin = int.MinValue;
        string bestWin = "—";

        var scoredGames = events.Where(x => x.IsGame && x.OurScore.HasValue && x.TheirScore.HasValue).ToList();
        foreach (var e in scoredGames)
        {
            int us = e.OurScore!.Value;
            int them = e.TheirScore!.Value;
            scoreFor += us;
            scoreAgainst += them;
            if (us > them)
            {
                wins++;
                int margin = us - them;
                if (margin > bestMargin)
                {
                    bestMargin = margin;
                    var opp = string.IsNullOrWhiteSpace(e.Opponent) ? "" : $" vs {e.Opponent}";
                    bestWin = $"{us}–{them}{opp}";
                }
            }
            else if (us < them) losses++;
            else draws++;
        }

        int totalPossible = 0, totalPresent = 0;
        foreach (var e in events)
        {
            var att = GetAttendance(e.Id);
            totalPossible += att.Count;
            totalPresent += att.Count(a => a.Present);
        }
        int avgAtt = totalPossible == 0 ? 0 : (int)Math.Round((double)totalPresent / totalPossible * 100.0);

        var stats = players.Select(p => new PlayerSeasonStat
        {
            PlayerId = p.Id,
            FullName = p.FullName,
            Position = p.DisplayPosition,
            JerseyNumber = p.DisplayJersey,
            GamesPlayed = p.GamesPlayed,
            Goals = p.Goals,
            Assists = p.Assists,
            Tackles = p.Tackles,
            MvpStars = p.MvpStars,
            AttendedSessions = p.AttendedSessions,
            TotalSessions = p.TotalSessions,
            AttendancePercent = p.AttendancePercent,
            OverallRating = p.OverallRating
        })
        .OrderByDescending(s => s.Goals)
        .ThenByDescending(s => s.Assists)
        .ThenBy(s => s.FullName)
        .ToList();

        string topScorer = "—";
        var scorer = stats.OrderByDescending(s => s.Goals).ThenByDescending(s => s.Assists).FirstOrDefault();
        if (scorer != null && (scorer.Goals > 0 || scorer.Assists > 0))
            topScorer = $"{scorer.FullName} — {scorer.Goals}G, {scorer.Assists}A";

        string bestAtt = "—";
        var attLeader = stats.Where(s => s.TotalSessions > 0).OrderByDescending(s => s.AttendancePercent).ThenByDescending(s => s.AttendedSessions).FirstOrDefault();
        if (attLeader != null)
            bestAtt = $"{attLeader.FullName} — {attLeader.AttendancePercent}% ({attLeader.AttendedSessions}/{attLeader.TotalSessions})";

        string mvpLeader = "—";
        var mvp = stats.OrderByDescending(s => s.MvpStars).ThenByDescending(s => s.Tackles).FirstOrDefault();
        if (mvp != null && (mvp.MvpStars > 0 || mvp.Tackles > 0))
            mvpLeader = $"{mvp.FullName} — ★{mvp.MvpStars} ({mvp.Tackles} TCK)";

        return new SeasonSummaryReport
        {
            SeasonName = seasonName,
            SportName = season?.SportName ?? "",
            GamesCount = scoredGames.Count,
            Wins = wins,
            Losses = losses,
            Draws = draws,
            ScoreFor = scoreFor,
            ScoreAgainst = scoreAgainst,
            BestWinText = bestWin,
            AvgAttendancePercent = avgAtt,
            TotalPresent = totalPresent,
            TotalPossible = totalPossible,
            TopScorerText = topScorer,
            BestAttendanceText = bestAtt,
            MvpLeaderText = mvpLeader,
            PlayerStats = stats
        };
    }

    // --- CSV Exports ---
    private static string CsvEscape(string? val)
    {
        var s = (val ?? "").Replace("\"", "\"\"");
        return "\"" + s + "\"";
    }

    public string ExportRosterCsv(int seasonId)
    {
        var players = GetPlayers(seasonId);
        var lines = new List<string>
        {
            "FirstName,LastName,Jersey,Position,Rating,Games,Goals,Assists,Tackles,MvpStars,AttendancePct,ParentName,ParentEmail,ParentPhone,EmergencyContact,MedicalNotes"
        };
        foreach (var p in players)
        {
            lines.Add(string.Join(",",
                CsvEscape(p.FirstName), CsvEscape(p.LastName), CsvEscape(p.JerseyNumber), CsvEscape(p.Position),
                p.OverallRating, p.GamesPlayed, p.Goals, p.Assists, p.Tackles, p.MvpStars, p.AttendancePercent,
                CsvEscape(p.ParentName), CsvEscape(p.ParentEmail), CsvEscape(p.ParentPhone),
                CsvEscape(p.EmergencyContact), CsvEscape(p.MedicalNotes)));
        }
        return string.Join(Environment.NewLine, lines);
    }

    public string ExportAttendanceCsv(int eventId)
    {
        var rows = GetAttendance(eventId);
        var lines = new List<string> { "Player,Jersey,RSVP,Present,Note" };
        foreach (var r in rows)
        {
            lines.Add(string.Join(",",
                CsvEscape(r.PlayerName), CsvEscape(r.JerseyNumber), CsvEscape(r.RsvpStatus),
                r.Present ? "Yes" : "No", CsvEscape(r.Note)));
        }
        return string.Join(Environment.NewLine, lines);
    }

    public string ExportSeasonStatsCsv(int seasonId, string seasonName)
    {
        var report = BuildSeasonSummary(seasonId, seasonName);
        var lines = new List<string>
        {
            "Player,Jersey,Position,Rating,Games,AttendancePct,Goals,Assists,Tackles,MvpStars"
        };
        foreach (var s in report.PlayerStats)
        {
            lines.Add(string.Join(",",
                CsvEscape(s.FullName), CsvEscape(s.JerseyNumber), CsvEscape(s.Position),
                s.OverallRating, s.GamesPlayed, s.AttendancePercent, s.Goals, s.Assists, s.Tackles, s.MvpStars));
        }
        return string.Join(Environment.NewLine, lines);
    }

    // --- Backup & Restore ---
    public string GetDatabasePath() => _dbPath;

    public void FlushConnections() => SqliteConnection.ClearAllPools();

    public async Task<(bool Success, string? Error)> RestoreDatabaseAsync(Stream sourceStream)
    {
        var stagingPath = _dbPath + ".restore_tmp";
        try
        {
            await using (var fs = File.Create(stagingPath))
            {
                await sourceStream.CopyToAsync(fs);
            }

            var info = new FileInfo(stagingPath);
            if (!info.Exists || info.Length < 100)
                return (false, "The selected file is too small to be a valid SQLite database backup.");

            var header = new byte[16];
            await using (var checkStream = File.OpenRead(stagingPath))
            {
                int read = await checkStream.ReadAsync(header.AsMemory(0, 16));
                if (read < 16 || !header.AsSpan().SequenceEqual(SqliteHeader))
                    return (false, "The selected file is not a valid SQLite database backup.");
            }

            SqliteConnection.ClearAllPools();
            foreach (var suffix in new[] { "-wal", "-shm" })
            {
                var sidecar = _dbPath + suffix;
                if (File.Exists(sidecar)) File.Delete(sidecar);
            }

            File.Move(stagingPath, _dbPath, overwrite: true);
            InitializeDatabase(); // Run any migrations needed on restored older backup!
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
        finally
        {
            try { if (File.Exists(stagingPath)) File.Delete(stagingPath); } catch { }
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
