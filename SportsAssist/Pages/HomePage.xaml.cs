using SportsAssist.Data;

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

    private void LoadStatus()
    {
        var seasons = _db.GetSeasons();
        StatusLabel.Text = seasons.Count == 0
            ? "Create a season to get started."
            : $"{seasons.Count} season(s). Latest: {seasons.First().Name}";
    }

    private async void OnSeasonsClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(new SeasonsPage(_db));

    private async void OnRosterClicked(object sender, EventArgs e)
    {
        var seasons = _db.GetSeasons();
        if (seasons.Count == 0) { await DisplayAlert("No Seasons", "Create a season first.", "OK"); return; }
        var options = seasons.Select(s => $"{s.Name} ({s.SportName})").ToArray();
        var choice = await DisplayActionSheet("Select Season", "Cancel", null, options);
        if (choice == "Cancel" || choice == null) return;
        var selected = seasons.First(s => choice.StartsWith(s.Name));
        await Navigation.PushAsync(new RosterPage(_db, selected.Id, selected.Name));
    }

    private async void OnEventsClicked(object sender, EventArgs e)
    {
        var seasons = _db.GetSeasons();
        if (seasons.Count == 0) { await DisplayAlert("No Seasons", "Create a season first.", "OK"); return; }
        var options = seasons.Select(s => $"{s.Name} ({s.SportName})").ToArray();
        var choice = await DisplayActionSheet("Select Season", "Cancel", null, options);
        if (choice == "Cancel" || choice == null) return;
        var selected = seasons.First(s => choice.StartsWith(s.Name));
        await Navigation.PushAsync(new EventsPage(_db, selected.Id, selected.Name));
    }

    private async void OnSummaryClicked(object sender, EventArgs e)
    {
        var seasons = _db.GetSeasons();
        if (seasons.Count == 0) { await DisplayAlert("No Seasons", "Create a season first.", "OK"); return; }
        var options = seasons.Select(s => $"{s.Name} ({s.SportName})").ToArray();
        var choice = await DisplayActionSheet("Select Season", "Cancel", null, options);
        if (choice == "Cancel" || choice == null) return;
        var selected = seasons.First(s => choice.StartsWith(s.Name));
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

        var options = seasons.Select(s => s.Name).ToArray();
        var fromName = await DisplayActionSheet("Copy FROM season", "Cancel", null, options);
        if (fromName == "Cancel" || fromName == null) return;
        var toName = await DisplayActionSheet("Copy TO season", "Cancel", null, options);
        if (toName == "Cancel" || toName == null || toName == fromName) return;

        var from = seasons.First(s => s.Name == fromName);
        var to = seasons.First(s => s.Name == toName);

        bool confirm = await DisplayAlert("Copy Roster", $"Copy all players from '{from.Name}' to '{to.Name}'?", "Yes", "No");
        if (confirm)
        {
            _db.CopyRosterToSeason(from.Id, to.Id);
            await DisplayAlert("Done", "Roster copied.", "OK");
        }
    }
}
