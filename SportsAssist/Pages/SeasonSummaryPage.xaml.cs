using SportsAssist.Data;
using SportsAssist.Models;

namespace SportsAssist.Pages;

public partial class SeasonSummaryPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly int _seasonId;

    public SeasonSummaryPage(DatabaseService db, int seasonId, string seasonName)
    {
        InitializeComponent();
        _db = db;
        _seasonId = seasonId;
        SeasonTitle.Text = seasonName;
        LoadSummary();
    }

    private void LoadSummary()
    {
        var events = _db.GetEvents(_seasonId);
        int wins = 0, losses = 0, draws = 0;
        foreach (var e in events.Where(x => x.Type == "Game" && x.OurScore.HasValue && x.TheirScore.HasValue))
        {
            if (e.OurScore > e.TheirScore) wins++;
            else if (e.OurScore < e.TheirScore) losses++;
            else draws++;
        }
        RecordLabel.Text = $"Games: {wins}W - {losses}L - {draws}D";

        // Attendance %
        int totalPossible = 0, totalPresent = 0;
        foreach (var e in events)
        {
            var att = _db.GetAttendance(e.Id);
            totalPossible += att.Count;
            totalPresent += att.Count(a => a.Present);
        }
        double pct = totalPossible == 0 ? 0 : (double)totalPresent / totalPossible * 100;
        AttendanceLabel.Text = $"Attendance: {pct:0}% ({totalPresent}/{totalPossible})";

        var players = _db.GetPlayers(_seasonId);
        PlayerCountLabel.Text = $"{players.Count} players";

        StatsList.ItemsSource = players.OrderByDescending(p => p.Goals + p.Assists)
            .Select(p => new { p.FullName, p.Goals, p.Assists }).ToList();
    }

    private async void OnBackupClicked(object sender, EventArgs e)
    {
        try
        {
            _db.FlushConnections();
            var dbPath = _db.GetDatabasePath();
            if (!File.Exists(dbPath))
            {
                await DisplayAlert("No Data", "No database to backup yet.", "OK");
                return;
            }
            var backupName = $"SportsAssist_Backup_{DateTime.Now:yyyyMMdd}.db";
            var tempPath = Path.Combine(FileSystem.CacheDirectory, backupName);
            File.Copy(dbPath, tempPath, true);

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Backup SportsAssist Database",
                File = new ShareFile(tempPath)
            });
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnRestoreClicked(object sender, EventArgs e)
    {
        try
        {
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Select backup .db file",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.Android, new[] { "application/octet-stream", "*/*" } },
                    { DevicePlatform.iOS, new[] { "public.database", "public.data" } },
                    { DevicePlatform.WinUI, new[] { ".db" } },
                    { DevicePlatform.macOS, new[] { "db" } }
                })
            });

            if (result == null) return;

            bool confirm = await DisplayAlert("Restore", "This will replace all current data. Continue?", "Yes", "No");
            if (!confirm) return;

            await using var stream = await result.OpenReadAsync();
            var (success, error) = await _db.RestoreDatabaseAsync(stream);
            if (!success)
            {
                await DisplayAlert("Invalid Backup", error ?? "The selected file is not a valid SQLite database backup.", "OK");
                return;
            }

            await DisplayAlert("Restored", "Database restored. Restart the app to see changes.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnRecurringClicked(object sender, EventArgs e)
    {
        var title = await DisplayPromptAsync("Recurring Training", "Title (e.g. Tuesday Training):");
        if (string.IsNullOrWhiteSpace(title)) return;

        var startDateStr = await DisplayPromptAsync("Start Date", "First date (YYYY-MM-DD):", initialValue: DateTime.Today.ToString("yyyy-MM-dd"));
        if (!DateTime.TryParse(startDateStr, out var start)) return;

        var countStr = await DisplayPromptAsync("How many", "Number of sessions:", initialValue: "8");
        if (!int.TryParse(countStr, out int count) || count < 1) return;

        var dayOfWeek = start.DayOfWeek;
        for (int i = 0; i < count; i++)
        {
            var date = start.AddDays(7 * i);
            _db.SaveEvent(new GameEvent
            {
                SeasonId = _seasonId,
                Type = "Training",
                Title = title,
                Date = date.ToString("yyyy-MM-dd"),
                Time = "18:00",
                Location = "Training Ground"
            });
        }

        await DisplayAlert("Done", $"Added {count} weekly training sessions.", "OK");
    }
}
