using SportsAssist.Data;
using SportsAssist.Models;

namespace SportsAssist.Pages;

public partial class HomePage : ContentPage
{
    private readonly DatabaseService _db;

    public HomePage(DatabaseService db)
    {
        InitializeComponent();
        _db = db;
        LoadStatus();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadStatus();
    }

    private void LoadStatus()
    {
        var seasons = _db.GetSeasons();
        StatusLabel.Text = seasons.Count == 0
            ? "Create a season to get started."
            : $"{seasons.Count} season(s). Latest: {seasons.First().Name}";
    }

    private async Task<Season?> PickSeasonAsync(string title, List<Season> seasons)
    {
        var labelMap = new Dictionary<string, Season>(seasons.Count);
        foreach (var s in seasons)
        {
            var baseLabel = $"{s.Name} ({s.SportName})";
            var label = baseLabel;
            if (labelMap.ContainsKey(label))
            {
                label = $"{baseLabel} [{s.Year}]";
            }
            if (labelMap.ContainsKey(label))
            {
                label = $"{baseLabel} #{s.Id}";
            }
            labelMap[label] = s;
        }

        var choice = await DisplayActionSheet(title, "Cancel", null, labelMap.Keys.ToArray());
        if (string.IsNullOrEmpty(choice) || choice == "Cancel") return null;
        return labelMap.TryGetValue(choice, out var selected) ? selected : null;
    }

    private async void OnSeasonsClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(new SeasonsPage(_db));

    private async void OnRosterClicked(object sender, EventArgs e)
    {
        var seasons = _db.GetSeasons();
        if (seasons.Count == 0) { await DisplayAlert("No Seasons", "Create a season first.", "OK"); return; }
        var selected = await PickSeasonAsync("Select Season", seasons);
        if (selected == null) return;
        await Navigation.PushAsync(new RosterPage(_db, selected.Id, selected.Name));
    }

    private async void OnEventsClicked(object sender, EventArgs e)
    {
        var seasons = _db.GetSeasons();
        if (seasons.Count == 0) { await DisplayAlert("No Seasons", "Create a season first.", "OK"); return; }
        var selected = await PickSeasonAsync("Select Season", seasons);
        if (selected == null) return;
        await Navigation.PushAsync(new EventsPage(_db, selected.Id, selected.Name));
    }

    private async void OnSummaryClicked(object sender, EventArgs e)
    {
        var seasons = _db.GetSeasons();
        if (seasons.Count == 0) { await DisplayAlert("No Seasons", "Create a season first.", "OK"); return; }
        var selected = await PickSeasonAsync("Select Season", seasons);
        if (selected == null) return;
        await Navigation.PushAsync(new SeasonSummaryPage(_db, selected.Id, selected.Name));
    }

    private async void OnCopyRosterClicked(object sender, EventArgs e)
    {
        var seasons = _db.GetSeasons();
        if (seasons.Count < 2)
        {
            await DisplayAlert("Need Two Seasons", "Create another season first, then copy the roster.", "OK");
            return;
        }

        var from = await PickSeasonAsync("Copy FROM season", seasons);
        if (from == null) return;
        var to = await PickSeasonAsync("Copy TO season", seasons);
        if (to == null || to.Id == from.Id) return;

        bool confirm = await DisplayAlert(
            "Copy Roster",
            $"Copy all players from '{from.Name} ({from.SportName})' to '{to.Name} ({to.SportName})'?",
            "Yes",
            "No");
        if (confirm)
        {
            _db.CopyRosterToSeason(from.Id, to.Id);
            await DisplayAlert("Done", "Roster copied.", "OK");
        }
    }
}
