using SportsAssist.Data;
using SportsAssist.Models;

using SportsAssist.Helpers;

namespace SportsAssist.Pages;

public partial class SeasonsPage : ContentPage
{
    private readonly DatabaseService _db;

    public SeasonsPage(DatabaseService db)
    {
        InitializeComponent();
        _db = db;
        LoadSeasons();
    }

    private void LoadSeasons()
    {
        SeasonsList.ItemsSource = _db.GetSeasons();
    }

    private async void OnAddSportClicked(object sender, EventArgs e)
    {
        var name = await DisplayPromptAsync("New Sport", "Sport name (e.g. Soccer, Netball):");
        if (!string.IsNullOrWhiteSpace(name))
        {
            _db.AddSport(name);
            await AppDialogs.InfoAsync(this, "Added", $"{name} added.");
        }
    }

    private async void OnAddSeasonClicked(object sender, EventArgs e)
    {
        var sports = _db.GetSports();
        if (sports.Count == 0)
        {
            await AppDialogs.InfoAsync(this, "No Sports", "Add a sport first.");
            return;
        }

        var sportNames = sports.Select(s => s.Name).ToArray();
        var chosen = await DisplayActionSheet("Select Sport", "Close", null, sportNames);
        if (chosen == "Close" || chosen == null) return;

        var sport = sports.First(s => s.Name == chosen);
        var seasonName = await DisplayPromptAsync("Season Name", "e.g. 2026 Winter U10:");
        if (string.IsNullOrWhiteSpace(seasonName)) return;

        var yearStr = await DisplayPromptAsync("Year", "Year:", initialValue: DateTime.Now.Year.ToString());
        int.TryParse(yearStr, out int year);

        _db.AddSeason(new Season
        {
            SportId = sport.Id,
            Name = seasonName,
            Year = year == 0 ? DateTime.Now.Year : year
        });

        LoadSeasons();
        await AppDialogs.InfoAsync(this, "Success", "Season created.");
    }
}
