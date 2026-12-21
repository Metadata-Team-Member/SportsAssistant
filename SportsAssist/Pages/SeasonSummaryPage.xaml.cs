using SportsAssist.Data;
using SportsAssist.Helpers;
using SportsAssist.Models;
using SportsAssist.Services;

namespace SportsAssist.Pages;

public partial class SeasonSummaryPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly int _seasonId;
    private readonly string _seasonName;
    private SeasonSummaryReport _report = new();

    public SeasonSummaryPage(DatabaseService db, int seasonId, string seasonName)
    {
        InitializeComponent();
        _db = db;
        _seasonId = seasonId;
        _seasonName = seasonName;
        LoadSummary();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadSummary();
    }

    private void LoadSummary()
    {
        _report = _db.BuildSeasonSummary(_seasonId, _seasonName);
        SeasonTitle.Text = string.IsNullOrWhiteSpace(_report.SportName)
            ? _report.SeasonName
            : $"{_report.SeasonName} • {_report.SportName}";

        RecordLabel.Text = $"{_report.GamesCount} Games  •  {_report.Wins}W – {_report.Losses}L – {_report.Draws}D";
        var diffSign = _report.ScoreDiff >= 0 ? "+" : "";
        ScoringLabel.Text = $"Score For: {_report.ScoreFor}  •  Against: {_report.ScoreAgainst}  •  Diff: {diffSign}{_report.ScoreDiff}  •  Best Win: {_report.BestWinText}";
        AttendanceLabel.Text = $"Avg Attendance: {_report.AvgAttendancePercent}% ({_report.TotalPresent}/{_report.TotalPossible} sessions)";

        TopScorerLabel.Text = $"⚽ Top Scorer: {_report.TopScorerText}";
        BestAttLabel.Text = $"✅ Best Attendance: {_report.BestAttendanceText}";
        MvpLeaderLabel.Text = $"★ Effort / MVP: {_report.MvpLeaderText}";

        BindableLayout.SetItemsSource(StatsContainer, _report.PlayerStats);

        FairnessSummaryLabel.Text = _report.FairnessSummaryText;
        MostFieldLabel.Text = $"▲ Most Field Time: {_report.MostFieldTimeText}";
        LeastFieldLabel.Text = $"▼ Least Field Time: {_report.LeastFieldTimeText}";
        MostBenchLabel.Text = $"🪑 Most Bench Time: {_report.MostBenchTimeText}";
        BindableLayout.SetItemsSource(FairnessPlayersContainer, _report.PlayerStats.OrderBy(s => s.FieldSeconds).ThenBy(s => s.FullName).ToList());

        NoAccoladesLabel.IsVisible = _report.Accolades.Count == 0;
        BindableLayout.SetItemsSource(SeasonAccoladesContainer, _report.Accolades);
    }

    private async void OnCoachViewClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(new CoachViewPage(_db, _seasonId, _seasonName));

    private async void OnLeaderboardClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(new LeaderboardPage(_db, _seasonId, _seasonName));

    private async void OnImportExportClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(new ImportExportPage(_db, _seasonId, _seasonName));

    private async void OnExportPdfClicked(object sender, EventArgs e)
    {
        try
        {
            var artifact = ExportRenderer.RenderSeasonSummaryPdf(_report);
            await Navigation.PushAsync(new ExportPreviewPage(artifact));
        }
        catch (Exception ex)
        {
            await AppDialogs.InfoAsync(this, "Export Error", ex.Message);
        }
    }

    private async void OnExportCsvClicked(object sender, EventArgs e)
    {
        try
        {
            var csv = _db.ExportSeasonStatsCsv(_seasonId, _seasonName);
            var fileName = $"SeasonStats_{DatabaseService.SanitizeFileName(_seasonName, "Season")}.csv";
            var artifact = ExportRenderer.CreateTextArtifact($"Season Stats — {_seasonName}", "CSV", fileName, csv);
            await Navigation.PushAsync(new ExportPreviewPage(artifact));
        }
        catch (Exception ex)
        {
            await AppDialogs.InfoAsync(this, "Export Error", ex.Message);
        }
    }

    private async void OnBackupClicked(object sender, EventArgs e)
    {
        try
        {
            _db.FlushConnections();
            var dbPath = _db.GetDatabasePath();
            if (!File.Exists(dbPath))
            {
                await AppDialogs.InfoAsync(this, "No Data", "No database to backup yet.");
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
            await AppDialogs.InfoAsync(this, "Error", ex.Message);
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
                await AppDialogs.InfoAsync(this, "Invalid Backup", error ?? "The selected file is not a valid SQLite database backup.");
                return;
            }

            LoadSummary();
            await AppDialogs.InfoAsync(this, "Restored", "Database restored successfully.");
        }
        catch (Exception ex)
        {
            await AppDialogs.InfoAsync(this, "Error", ex.Message);
        }
    }

    private async void OnRecurringClicked(object sender, EventArgs e)
    {
        var title = await DisplayPromptAsync("Recurring Training", "Title (e.g. Tuesday Training):");
        if (string.IsNullOrWhiteSpace(title)) return;

        var startDateStr = await DisplayPromptAsync("Start Date", "First date (YYYY-MM-DD):", initialValue: DateTime.Today.ToString("yyyy-MM-dd"));
        if (!DateTime.TryParse(startDateStr, out var start)) return;

        var timeStr = await DisplayPromptAsync("Time", "Training time (e.g. 17:30):", initialValue: "17:30");
        var locationStr = await DisplayPromptAsync("Ground / Location", "Ground name:", initialValue: "Training Ground");

        var countStr = await DisplayPromptAsync("How many", "Number of weekly sessions:", initialValue: "8");
        if (!int.TryParse(countStr, out int count) || count < 1) return;

        for (int i = 0; i < count; i++)
        {
            var date = start.AddDays(7 * i);
            _db.SaveEvent(new GameEvent
            {
                SeasonId = _seasonId,
                Type = "Training",
                Title = title.Trim(),
                Date = date.ToString("yyyy-MM-dd"),
                Time = string.IsNullOrWhiteSpace(timeStr) ? "17:30" : timeStr.Trim(),
                Location = string.IsNullOrWhiteSpace(locationStr) ? "Training Ground" : locationStr.Trim()
            });
        }

        await AppDialogs.InfoAsync(this, "Done", $"Added {count} weekly training sessions.");
    }
}
