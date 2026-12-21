using SportsAssist.Data;
using SportsAssist.Models;
using SportsAssist.Services;

using SportsAssist.Helpers;

namespace SportsAssist.Pages;

public partial class RosterPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly int _seasonId;
    private readonly string _seasonName;

    public RosterPage(DatabaseService db, int seasonId, string seasonName)
    {
        InitializeComponent();
        _db = db;
        _seasonId = seasonId;
        _seasonName = seasonName;
        Title = $"Roster — {seasonName}";
        LoadPlayers();
    }

    private void LoadPlayers()
    {
        PlayersList.ItemsSource = _db.GetPlayers(_seasonId);
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadPlayers();
    }

    private async void OnAddPlayerClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(new PlayerEditPage(_db, new Player { SeasonId = _seasonId }));

    private async void OnEditClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.BindingContext is Player p)
            await Navigation.PushAsync(new PlayerEditPage(_db, p));
    }

    private async void OnQuickStatClicked(object sender, EventArgs e)
    {
        if (sender is not Button btn || btn.BindingContext is not Player p) return;

        var action = await DisplayActionSheet(
            $"Add Stat for {p.FullName}",
            "Close", null,
            "+1 Goal",
            "+1 Assist",
            "+1 Tackle / Effort",
            "+1 Game Played",
            "+1 ★ MVP Star");

        var col = action switch
        {
            "+1 Goal" => "Goals",
            "+1 Assist" => "Assists",
            "+1 Tackle / Effort" => "Tackles",
            "+1 Game Played" => "GamesPlayed",
            "+1 ★ MVP Star" => "MvpStars",
            _ => null
        };

        if (col != null)
        {
            _db.IncrementPlayerStat(p.Id, col, 1);
            LoadPlayers();
        }
    }

    private async void OnDeleteClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.BindingContext is Player p)
        {
            if (await DisplayAlert("Delete Player", $"Remove {p.FullName} from this season?", "Delete", "Cancel"))
            {
                _db.DeletePlayer(p.Id);
                LoadPlayers();
            }
        }
    }

    private async void OnExportCardsPdfClicked(object sender, EventArgs e)
    {
        try
        {
            var players = _db.GetPlayers(_seasonId);
            if (players.Count == 0)
            {
                bool addNow = await AppDialogs.InfoWithActionAsync(this, "No Players Yet", "Add at least one player before exporting Player Cards.", "Add Player →");
                if (addNow) await Navigation.PushAsync(new PlayerEditPage(_db, new Player { SeasonId = _seasonId }));
                return;
            }
            var artifact = ExportRenderer.RenderRosterCardsPdf(_seasonName, players);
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
            var csv = _db.ExportRosterCsv(_seasonId);
            var fileName = $"Roster_{DatabaseService.SanitizeFileName(_seasonName, "Season")}.csv";
            var artifact = ExportRenderer.CreateTextArtifact($"Roster CSV — {_seasonName}", "CSV", fileName, csv);
            await Navigation.PushAsync(new ExportPreviewPage(artifact));
        }
        catch (Exception ex)
        {
            await AppDialogs.InfoAsync(this, "Export Error", ex.Message);
        }
    }

    private async void OnImportClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(new ImportExportPage(_db, _seasonId, _seasonName));

    private async void OnLeaderboardClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(new LeaderboardPage(_db, _seasonId, _seasonName));
}
