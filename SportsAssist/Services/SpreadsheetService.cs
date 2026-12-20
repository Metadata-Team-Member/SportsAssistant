using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using SportsAssist.Data;
using SportsAssist.Models;

namespace SportsAssist.Services;

public class ImportPreviewData
{
    public string SourceFileName { get; set; } = string.Empty;
    public List<Player> Players { get; set; } = new();
    public List<GameEvent> Events { get; set; } = new();
    public List<Ground> Grounds { get; set; } = new();
    public List<(string EventTitle, EventDuty Duty)> Duties { get; set; } = new();
    public List<string> Warnings { get; set; } = new();

    public int TotalItems => Players.Count + Events.Count + Grounds.Count + Duties.Count;
}

public static class SpreadsheetService
{
    public static string BuildPlayersCsvTemplate()
    {
        return string.Join(Environment.NewLine, new[]
        {
            "Name,JerseyNumber,Position,SilhouetteType,CardTheme,ParentName,ParentPhone,EmergencyContact,MedicalNotes,GamesPlayed,Goals,Assists,Tackles,MvpStars",
            "\"Sam Riley\",\"7\",\"MID\",\"Neutral\",\"Gold\",\"Alex Riley\",\"0400 000 111\",\"Alex Riley 0400 000 111\",\"Example row - replace or delete\",0,0,0,0,0",
            "\"Mia Chen\",\"10\",\"FWD\",\"Female\",\"Emerald\",\"Pat Chen\",\"0400 000 222\",\"Pat Chen 0400 000 222\",\"\",0,0,0,0,0"
        });
    }

    public static string BuildEventsCsvTemplate()
    {
        return string.Join(Environment.NewLine, new[]
        {
            "Type,Title,Date,Time,Location,Opponent,TeamScore,OpponentScore,Latitude,Longitude",
            "\"Game\",\"Round 1 vs Rovers\",\"2026-05-02\",\"09:30\",\"Central Park Oval\",\"Rovers\",\"\",\"\",\"\",\"\"",
            "\"Training\",\"Thursday Training\",\"2026-04-30\",\"17:30\",\"Central Park Oval\",\"\",\"\",\"\",\"\",\"\""
        });
    }

    public static string GenerateStarterXlsxTemplate(string fileName = "SportsAssist_Starter_Template.xlsx")
    {
        var outPath = Path.Combine(FileSystem.CacheDirectory, fileName);

        var sheets = new List<(string Name, List<string[]> Rows)>
        {
            ("Players", new List<string[]>
            {
                new[] { "Name", "JerseyNumber", "Position", "SilhouetteType", "CardTheme", "ParentName", "ParentPhone", "EmergencyContact", "MedicalNotes", "GamesPlayed", "Goals", "Assists", "Tackles", "MvpStars" },
                new[] { "Sam Riley", "7", "MID", "Neutral", "Gold", "Alex Riley", "0400 000 111", "Alex Riley 0400 000 111", "", "0", "0", "0", "0", "0" },
                new[] { "Mia Chen", "10", "FWD", "Female", "Emerald", "Pat Chen", "0400 000 222", "Pat Chen 0400 000 222", "Asthma inhaler in bag", "0", "0", "0", "0", "0" }
            }),
            ("Events", new List<string[]>
            {
                new[] { "Type", "Title", "Date", "Time", "Location", "Opponent", "TeamScore", "OpponentScore", "Latitude", "Longitude" },
                new[] { "Game", "Round 1 vs Rovers", "2026-05-02", "09:30", "Central Park Oval", "Rovers", "", "", "", "" },
                new[] { "Training", "Thursday Training", "2026-04-30", "17:30", "Central Park Oval", "", "", "", "", "" }
            }),
            ("Grounds", new List<string[]>
            {
                new[] { "Name", "Address", "Latitude", "Longitude" },
                new[] { "Central Park Oval", "100 Park Rd", "-35.2809", "149.1300" }
            }),
            ("Duties", new List<string[]>
            {
                new[] { "EventTitle", "Role", "AssignedTo", "Notes" },
                new[] { "Round 1 vs Rovers", "Oranges / Half-Time Snacks", "Riley Family", "Cut into quarters" },
                new[] { "Round 1 vs Rovers", "Bibs / Jersey Wash", "Chen Family", "" }
            })
        };

        if (File.Exists(outPath)) File.Delete(outPath);

        using var zip = ZipFile.Open(outPath, ZipArchiveMode.Create);

        var ctSb = new StringBuilder();
        ctSb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        ctSb.Append("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">");
        ctSb.Append("<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>");
        ctSb.Append("<Default Extension=\"xml\" ContentType=\"application/xml\"/>");
        ctSb.Append("<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>");
        ctSb.Append("<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>");
        for (int i = 0; i < sheets.Count; i++)
            ctSb.Append($"<Override PartName=\"/xl/worksheets/sheet{i + 1}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>");
        ctSb.Append("</Types>");
        WriteZipEntry(zip, "[Content_Types].xml", ctSb.ToString());

        WriteZipEntry(zip, "_rels/.rels",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/>" +
            "</Relationships>");

        var wbSb = new StringBuilder();
        wbSb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        wbSb.Append("<workbook xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets>");

        var relsSb = new StringBuilder();
        relsSb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
        relsSb.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");

        for (int i = 0; i < sheets.Count; i++)
        {
            wbSb.Append($"<sheet name=\"{EscapeXml(sheets[i].Name)}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>");
            relsSb.Append($"<Relationship Id=\"rId{i + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{i + 1}.xml\"/>");
        }
        wbSb.Append("</sheets></workbook>");
        relsSb.Append($"<Relationship Id=\"rId{sheets.Count + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>");
        relsSb.Append("</Relationships>");

        WriteZipEntry(zip, "xl/workbook.xml", wbSb.ToString());
        WriteZipEntry(zip, "xl/_rels/workbook.xml.rels", relsSb.ToString());

        WriteZipEntry(zip, "xl/styles.xml",
            "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>" +
            "<styleSheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\">" +
            "<fonts count=\"2\">" +
            "<font><sz val=\"11\"/><name val=\"Calibri\"/></font>" +
            "<font><b/><sz val=\"11\"/><color rgb=\"FFFFFFFF\"/><name val=\"Calibri\"/></font>" +
            "</fonts>" +
            "<fills count=\"3\">" +
            "<fill><patternFill patternType=\"none\"/></fill>" +
            "<fill><patternFill patternType=\"gray125\"/></fill>" +
            "<fill><patternFill patternType=\"solid\"><fgColor rgb=\"FF0F172A\"/><bgColor indexed=\"64\"/></patternFill></fill>" +
            "</fills>" +
            "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
            "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>" +
            "<cellXfs count=\"2\">" +
            "<xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\" xfId=\"0\"/>" +
            "<xf numFmtId=\"0\" fontId=\"1\" fillId=\"2\" borderId=\"0\" xfId=\"0\" applyFont=\"1\" applyFill=\"1\"/>" +
            "</cellXfs>" +
            "</styleSheet>");

        for (int s = 0; s < sheets.Count; s++)
        {
            var rows = sheets[s].Rows;
            var wsSb = new StringBuilder();
            wsSb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            wsSb.Append("<worksheet xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"><sheetData>");
            for (int r = 0; r < rows.Count; r++)
            {
                wsSb.Append($"<row r=\"{r + 1}\">");
                var row = rows[r];
                for (int c = 0; c < row.Length; c++)
                {
                    var cellRef = $"{ColIndexToLetters(c)}{r + 1}";
                    var val = row[c] ?? "";
                    var styleAttr = r == 0 ? " s=\"1\"" : "";
                    wsSb.Append($"<c r=\"{cellRef}\" t=\"inlineStr\"{styleAttr}><is><t>{EscapeXml(val)}</t></is></c>");
                }
                wsSb.Append("</row>");
            }
            wsSb.Append("</sheetData></worksheet>");
            WriteZipEntry(zip, $"xl/worksheets/sheet{s + 1}.xml", wsSb.ToString());
        }

        return outPath;
    }

    private static void WriteZipEntry(ZipArchive zip, string entryName, string content)
    {
        var entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string EscapeXml(string s) =>
        s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

    private static string ColIndexToLetters(int index)
    {
        var sb = new StringBuilder();
        int n = index;
        while (n >= 0)
        {
            sb.Insert(0, (char)('A' + (n % 26)));
            n = (n / 26) - 1;
        }
        return sb.ToString();
    }

    private static int LettersToColIndex(string cellRef)
    {
        int col = 0;
        foreach (char ch in cellRef)
        {
            if (char.IsLetter(ch))
                col = col * 26 + (char.ToUpperInvariant(ch) - 'A' + 1);
            else
                break;
        }
        return Math.Max(0, col - 1);
    }

    public static async Task<ImportPreviewData> ParseImportFileAsync(Stream stream, string fileName, int seasonId)
    {
        var preview = new ImportPreviewData { SourceFileName = fileName };
        var ext = Path.GetExtension(fileName).ToLowerInvariant();

        if (ext == ".xlsx")
        {
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            ms.Position = 0;
            ParseXlsx(ms, seasonId, preview);
        }
        else
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var text = await reader.ReadToEndAsync();
            var rows = ParseCsv(text);
            if (rows.Count > 1)
            {
                var headers = rows[0].Select(h => h.Trim().ToLowerInvariant()).ToList();
                if (headers.Contains("eventtitle") && headers.Contains("role"))
                    ParseDutiesTable(rows, preview);
                else if (headers.Contains("type") && headers.Contains("date") && headers.Contains("title"))
                    ParseEventsTable(rows, seasonId, preview);
                else if (headers.Contains("latitude") && headers.Contains("longitude") && headers.Contains("name") && !headers.Contains("jerseynumber"))
                    ParseGroundsTable(rows, preview);
                else
                    ParsePlayersTable(rows, seasonId, preview);
            }
        }

        return preview;
    }

    private static void ParseXlsx(MemoryStream ms, int seasonId, ImportPreviewData preview)
    {
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read, leaveOpen: true);

        var sharedStrings = new List<string>();
        var ssEntry = zip.GetEntry("xl/sharedStrings.xml");
        if (ssEntry != null)
        {
            using var s = ssEntry.Open();
            var doc = XDocument.Load(s);
            XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            foreach (var si in doc.Descendants(ns + "si"))
            {
                sharedStrings.Add(string.Concat(si.Descendants(ns + "t").Select(t => t.Value)));
            }
        }

        var wbEntry = zip.GetEntry("xl/workbook.xml");
        var relsEntry = zip.GetEntry("xl/_rels/workbook.xml.rels");
        if (wbEntry == null || relsEntry == null)
        {
            preview.Warnings.Add("Invalid .xlsx file structure.");
            return;
        }

        var relMap = new Dictionary<string, string>();
        using (var rs = relsEntry.Open())
        {
            var rdoc = XDocument.Load(rs);
            foreach (var rel in rdoc.Descendants().Where(e => e.Name.LocalName == "Relationship"))
            {
                var id = rel.Attribute("Id")?.Value;
                var target = rel.Attribute("Target")?.Value;
                if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(target))
                    relMap[id] = target.TrimStart('/');
            }
        }

        using var wbs = wbEntry.Open();
        var wbDoc = XDocument.Load(wbs);
        XNamespace mainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
        XNamespace rNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

        foreach (var sh in wbDoc.Descendants(mainNs + "sheet"))
        {
            var sheetName = sh.Attribute("name")?.Value ?? "";
            var rid = sh.Attribute(rNs + "id")?.Value ?? "";
            if (!relMap.TryGetValue(rid, out var target)) continue;
            var fullTarget = target.StartsWith("xl/", StringComparison.OrdinalIgnoreCase) ? target : "xl/" + target;
            var wsEntry = zip.GetEntry(fullTarget);
            if (wsEntry == null) continue;

            var rows = ReadWorksheetRows(wsEntry, sharedStrings);
            if (rows.Count <= 1) continue;

            var lower = sheetName.Trim().ToLowerInvariant();
            var headers = rows[0].Select(h => h.Trim().ToLowerInvariant()).ToList();

            if (lower.Contains("player") || lower.Contains("roster") || headers.Contains("jerseynumber") || headers.Contains("firstname"))
                ParsePlayersTable(rows, seasonId, preview);
            else if (lower.Contains("event") || lower.Contains("game") || lower.Contains("schedule") || (headers.Contains("title") && headers.Contains("date")))
                ParseEventsTable(rows, seasonId, preview);
            else if (lower.Contains("ground") || lower.Contains("venue") || (headers.Contains("latitude") && headers.Contains("longitude")))
                ParseGroundsTable(rows, preview);
            else if (lower.Contains("dut") || headers.Contains("role"))
                ParseDutiesTable(rows, preview);
        }
    }

    private static List<List<string>> ReadWorksheetRows(ZipArchiveEntry entry, List<string> sharedStrings)
    {
        var result = new List<List<string>>();
        using var s = entry.Open();
        var doc = XDocument.Load(s);
        XNamespace ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

        foreach (var rowEl in doc.Descendants(ns + "row"))
        {
            var row = new List<string>();
            int colCursor = 0;
            foreach (var cEl in rowEl.Elements(ns + "c"))
            {
                var rAttr = cEl.Attribute("r")?.Value;
                int targetCol = !string.IsNullOrEmpty(rAttr) ? LettersToColIndex(rAttr) : colCursor;
                while (row.Count < targetCol) row.Add("");

                var type = cEl.Attribute("t")?.Value ?? "";
                string val = "";
                if (type == "s")
                {
                    var idxStr = cEl.Element(ns + "v")?.Value;
                    if (int.TryParse(idxStr, out int idx) && idx >= 0 && idx < sharedStrings.Count)
                        val = sharedStrings[idx];
                }
                else if (type == "inlineStr")
                {
                    val = string.Concat(cEl.Descendants(ns + "t").Select(t => t.Value));
                }
                else
                {
                    val = cEl.Element(ns + "v")?.Value ?? "";
                }

                row.Add(val.Trim());
                colCursor = row.Count;
            }
            if (row.Any(cell => !string.IsNullOrWhiteSpace(cell)))
                result.Add(row);
        }
        return result;
    }

    private static List<List<string>> ParseCsv(string content)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < content.Length; i++)
        {
            char ch = content[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < content.Length && content[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else inQuotes = false;
                }
                else field.Append(ch);
            }
            else
            {
                if (ch == '"') inQuotes = true;
                else if (ch == ',')
                {
                    row.Add(field.ToString().Trim());
                    field.Clear();
                }
                else if (ch == '\r' || ch == '\n')
                {
                    if (ch == '\r' && i + 1 < content.Length && content[i + 1] == '\n') i++;
                    row.Add(field.ToString().Trim());
                    field.Clear();
                    if (row.Any(x => !string.IsNullOrWhiteSpace(x)))
                        rows.Add(row);
                    row = new List<string>();
                }
                else field.Append(ch);
            }
        }

        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString().Trim());
            if (row.Any(x => !string.IsNullOrWhiteSpace(x)))
                rows.Add(row);
        }

        return rows;
    }

    private static Dictionary<string, int> HeaderIndex(List<string> headerRow)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < headerRow.Count; i++)
        {
            var key = headerRow[i].Trim().Replace(" ", "").Replace("_", "").ToLowerInvariant();
            if (!string.IsNullOrEmpty(key) && !map.ContainsKey(key))
                map[key] = i;
        }
        return map;
    }

    private static string GetCol(List<string> row, Dictionary<string, int> map, params string[] names)
    {
        foreach (var n in names)
        {
            if (map.TryGetValue(n.ToLowerInvariant(), out int idx) && idx < row.Count)
                return row[idx].Trim();
        }
        return "";
    }

    private static int GetInt(List<string> row, Dictionary<string, int> map, params string[] names)
    {
        var s = GetCol(row, map, names);
        return int.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out int v) ? Math.Max(0, v) : 0;
    }

    private static int? GetNullableInt(List<string> row, Dictionary<string, int> map, params string[] names)
    {
        var s = GetCol(row, map, names);
        return int.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out int v) ? v : null;
    }

    private static double? GetNullableDouble(List<string> row, Dictionary<string, int> map, params string[] names)
    {
        var s = GetCol(row, map, names);
        return double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : null;
    }

    private static string NormalizeExcelDate(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return DateTime.Today.ToString("yyyy-MM-dd");
        if (double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out double serial) && serial > 20000 && serial < 90000)
        {
            try { return DateTime.FromOADate(serial).ToString("yyyy-MM-dd"); } catch { }
        }
        if (DateTime.TryParse(raw, out var dt)) return dt.ToString("yyyy-MM-dd");
        return raw;
    }

    private static void ParsePlayersTable(List<List<string>> rows, int seasonId, ImportPreviewData preview)
    {
        var map = HeaderIndex(rows[0]);
        for (int i = 1; i < rows.Count; i++)
        {
            var r = rows[i];
            var firstName = GetCol(r, map, "firstname");
            var lastName = GetCol(r, map, "lastname");
            if (string.IsNullOrWhiteSpace(firstName))
            {
                var full = GetCol(r, map, "name", "player", "playername", "fullname");
                if (string.IsNullOrWhiteSpace(full)) continue;
                var parts = full.Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                firstName = parts[0];
                lastName = parts.Length > 1 ? parts[1] : "";
            }

            var sil = GetCol(r, map, "silhouettetype", "silhouette");
            if (sil != "Male" && sil != "Female" && sil != "Neutral") sil = "Neutral";

            var theme = GetCol(r, map, "cardtheme", "theme");
            if (theme != "Gold" && theme != "Emerald" && theme != "Royal" && theme != "Silver") theme = "Gold";

            preview.Players.Add(new Player
            {
                SeasonId = seasonId,
                FirstName = firstName,
                LastName = string.IsNullOrWhiteSpace(lastName) ? null : lastName,
                JerseyNumber = GetCol(r, map, "jerseynumber", "jersey", "number"),
                Position = GetCol(r, map, "position", "pos"),
                SilhouetteType = sil,
                CardTheme = theme,
                ParentName = GetCol(r, map, "parentname", "parent"),
                ParentEmail = GetCol(r, map, "parentemail", "email"),
                ParentPhone = GetCol(r, map, "parentphone", "phone"),
                EmergencyContact = GetCol(r, map, "emergencycontact", "emergency", "ice"),
                MedicalNotes = GetCol(r, map, "medicalnotes", "medical"),
                GamesPlayed = GetInt(r, map, "gamesplayed", "games", "gms"),
                Goals = GetInt(r, map, "goals", "gls"),
                Assists = GetInt(r, map, "assists", "ast"),
                Tackles = GetInt(r, map, "tackles", "tck"),
                MvpStars = GetInt(r, map, "mvpstars", "mvp", "stars")
            });
        }
    }

    private static void ParseEventsTable(List<List<string>> rows, int seasonId, ImportPreviewData preview)
    {
        var map = HeaderIndex(rows[0]);
        for (int i = 1; i < rows.Count; i++)
        {
            var r = rows[i];
            var title = GetCol(r, map, "title", "event", "eventtitle");
            if (string.IsNullOrWhiteSpace(title)) continue;
            var type = GetCol(r, map, "type");
            if (!type.Equals("Training", StringComparison.OrdinalIgnoreCase)) type = "Game";
            else type = "Training";

            preview.Events.Add(new GameEvent
            {
                SeasonId = seasonId,
                Type = type,
                Title = title,
                Date = NormalizeExcelDate(GetCol(r, map, "date")),
                Time = GetCol(r, map, "time"),
                Location = GetCol(r, map, "location", "ground", "venue"),
                Opponent = GetCol(r, map, "opponent", "vs"),
                OurScore = GetNullableInt(r, map, "teamscore", "ourscore", "us"),
                TheirScore = GetNullableInt(r, map, "opponentscore", "theirscore", "them"),
                Latitude = GetNullableDouble(r, map, "latitude", "lat"),
                Longitude = GetNullableDouble(r, map, "longitude", "lon", "lng")
            });
        }
    }

    private static void ParseGroundsTable(List<List<string>> rows, ImportPreviewData preview)
    {
        var map = HeaderIndex(rows[0]);
        for (int i = 1; i < rows.Count; i++)
        {
            var r = rows[i];
            var name = GetCol(r, map, "name", "ground", "location");
            var lat = GetNullableDouble(r, map, "latitude", "lat");
            var lon = GetNullableDouble(r, map, "longitude", "lon", "lng");
            if (string.IsNullOrWhiteSpace(name) || !lat.HasValue || !lon.HasValue) continue;

            preview.Grounds.Add(new Ground
            {
                Name = name,
                Address = GetCol(r, map, "address"),
                Latitude = lat.Value,
                Longitude = lon.Value
            });
        }
    }

    private static void ParseDutiesTable(List<List<string>> rows, ImportPreviewData preview)
    {
        var map = HeaderIndex(rows[0]);
        for (int i = 1; i < rows.Count; i++)
        {
            var r = rows[i];
            var evTitle = GetCol(r, map, "eventtitle", "event", "title");
            var role = GetCol(r, map, "role", "duty");
            if (string.IsNullOrWhiteSpace(evTitle) || string.IsNullOrWhiteSpace(role)) continue;

            preview.Duties.Add((evTitle, new EventDuty
            {
                Role = role,
                AssignedTo = GetCol(r, map, "assignedto", "parent", "assigned"),
                Notes = GetCol(r, map, "notes", "note")
            }));
        }
    }

    public static (int AddedPlayers, int UpdatedPlayers, int AddedEvents, int AddedGrounds, int AddedDuties) CommitImport(
        DatabaseService db, int seasonId, ImportPreviewData data, bool updateExistingPlayers)
    {
        int addedPlayers = 0, updatedPlayers = 0, addedEvents = 0, addedGrounds = 0, addedDuties = 0;

        var existingPlayers = db.GetPlayers(seasonId);
        foreach (var p in data.Players)
        {
            p.SeasonId = seasonId;
            var match = existingPlayers.FirstOrDefault(ep =>
                string.Equals(ep.FullName, p.FullName, StringComparison.OrdinalIgnoreCase));
            if (match != null)
            {
                if (updateExistingPlayers)
                {
                    p.Id = match.Id;
                    if (string.IsNullOrWhiteSpace(p.PhotoPath)) p.PhotoPath = match.PhotoPath;
                    db.SavePlayer(p);
                    updatedPlayers++;
                }
            }
            else
            {
                db.SavePlayer(p);
                existingPlayers.Add(p);
                addedPlayers++;
            }
        }

        var existingEvents = db.GetEvents(seasonId);
        foreach (var ev in data.Events)
        {
            ev.SeasonId = seasonId;
            var match = existingEvents.FirstOrDefault(ee =>
                string.Equals(ee.Title, ev.Title, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(ee.Date, ev.Date, StringComparison.OrdinalIgnoreCase));
            if (match == null)
            {
                ev.Id = db.SaveEvent(ev);
                existingEvents.Add(ev);
                addedEvents++;
            }
        }

        var existingGrounds = db.GetGrounds();
        foreach (var g in data.Grounds)
        {
            var match = existingGrounds.FirstOrDefault(eg =>
                string.Equals(eg.Name, g.Name, StringComparison.OrdinalIgnoreCase));
            if (match == null)
            {
                db.SaveGround(g);
                existingGrounds.Add(g);
                addedGrounds++;
            }
        }

        var allEvents = db.GetEvents(seasonId);
        foreach (var (evTitle, duty) in data.Duties)
        {
            var ev = allEvents.FirstOrDefault(e =>
                string.Equals(e.Title, evTitle, StringComparison.OrdinalIgnoreCase));
            if (ev != null)
            {
                duty.EventId = ev.Id;
                db.SaveEventDuty(duty);
                addedDuties++;
            }
        }

        return (addedPlayers, updatedPlayers, addedEvents, addedGrounds, addedDuties);
    }
}
