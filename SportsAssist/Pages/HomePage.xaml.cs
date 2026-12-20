using SportsAssist.Data;
using SportsAssist.Models;

namespace SportsAssist.Pages;

public partial class HomePage : ContentPage
{
    private readonly DatabaseService _db;
    private Season? _activeSeason;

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
        if (seasons.Count == 0)
        {
            _activeSeason = null;
            ActiveSeasonLabel.Text = "No seasons yet";
            StatusLabel.Text = "Tap Seasons & Sports to create your first season.";
            return;
        }

        if (_activeSeason == null || seasons.All(s => s.Id != _activeSeason.Id))
        {
            _activeSeason = seasons.First();
        }
        else
        {
            _activeSeason = seasons.First(s => s.Id == _activeSeason.Id);
        }

        var players = _db.GetPlayers(_activeSeason.Id);
        var events = _db.GetEvents(_activeSeason.Id);
        ActiveSeasonLabel.Text = $"{_activeSeason.Name} ({_activeSeason.SportName})";
        StatusLabel.Text = $"{players.Count} player(s)  •  {events.Count} event(s)  •  {seasons.Count} season(s)";
    }

    private async Task<Season?> PickSeasonAsync(string title, List<Season> seasons)
    {
        var labelMap = new Dictionary<string, Season>(seasons.Count);
        foreach (var s in seasons)
        {
            var baseLabel = $"{s.Name} ({s.SportName})";
            var label = baseLabel;
            if (labelMap.ContainsKey(label)) label = $"{baseLabel} [{s.Year}]";
            if (labelMap.ContainsKey(label)) label = $"{baseLabel} #{s.Id}";
            labelMap[label] = s;
        }

        var choice = await DisplayActionSheet(title, "Cancel", null, labelMap.Keys.ToArray());
        if (string.IsNullOrEmpty(choice) || choice == "Cancel") return null;
        return labelMap.TryGetValue(choice, out var selected) ? selected : null;
    }

    private async Task<Season?> EnsureActiveSeasonAsync()
    {
        if (_activeSeason != null) return _activeSeason;
        var seasons = _db.GetSeasons();
        if (seasons.Count == 0)
        {
            await DisplayAlert("No Seasons", "Create a season first under Seasons & Sports.", "OK");
            return null;
        }
        _activeSeason = seasons.First();
        return _activeSeason;
    }

    private async void OnSwitchSeasonClicked(object sender, EventArgs e)
    {
        var seasons = _db.GetSeasons();
        if (seasons.Count == 0) { await Navigation.PushAsync(new SeasonsPage(_db)); return; }
        var picked = await PickSeasonAsync("Select Active Season", seasons);
        if (picked != null)
        {
            _activeSeason = picked;
            LoadStatus();
        }
    }

    private async void OnSeasonsClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(new SeasonsPage(_db));

    private async void OnRosterClicked(object sender, EventArgs e)
    {
        var s = await EnsureActiveSeasonAsync();
        if (s == null) return;
        await Navigation.PushAsync(new RosterPage(_db, s.Id, s.Name));
    }

    private async void OnFormationsClicked(object sender, EventArgs e)
    {
        var s = await EnsureActiveSeasonAsync();
        if (s == null) return;
        await Navigation.PushAsync(new FormationPage(_db, s.Id, s.Name));
    }

    private async void OnEventsClicked(object sender, EventArgs e)
    {
        var s = await EnsureActiveSeasonAsync();
        if (s == null) return;
        await Navigation.PushAsync(new EventsPage(_db, s.Id, s.Name));
    }

    private async void OnMatchDayClicked(object sender, EventArgs e)
    {
        var s = await EnsureActiveSeasonAsync();
        if (s == null) return;

        var games = _db.GetEvents(s.Id).Where(ev => ev.IsGame).ToList();
        if (games.Count == 0)
        {
            bool create = await DisplayAlert("No Games Yet", "Add a game first, or start a quick Match-Day session now?", "Quick Game", "Cancel");
            if (!create) return;
            var quick = new GameEvent
            {
                SeasonId = s.Id,
                Type = "Game",
                Title = $"Match {DateTime.Today:dd MMM}",
                Date = DateTime.Today.ToString("yyyy-MM-dd"),
                Time = DateTime.Now.ToString("HH:mm")
            };
            quick.Id = _db.SaveEvent(quick);
            await Navigation.PushAsync(new MatchDayPage(_db, quick, s.Name));
            return;
        }

        if (games.Count == 1)
        {
            await Navigation.PushAsync(new MatchDayPage(_db, games[0], s.Name));
            return;
        }

        var map = new Dictionary<string, GameEvent>();
        foreach (var g in games.Take(12))
        {
            var lbl = $"{g.Date} — {g.Title}";
            if (map.ContainsKey(lbl)) lbl += $" (#{g.Id})";
            map[lbl] = g;
        }
        var choice = await DisplayActionSheet("Select Game for Match-Day", "Cancel", null, map.Keys.ToArray());
        if (!string.IsNullOrEmpty(choice) && map.TryGetValue(choice, out var chosen))
        {
            await Navigation.PushAsync(new MatchDayPage(_db, chosen, s.Name));
        }
    }

    private async void OnLeaderboardClicked(object sender, EventArgs e)
    {
        var s = await EnsureActiveSeasonAsync();
        if (s == null) return;
        await Navigation.PushAsync(new LeaderboardPage(_db, s.Id, s.Name));
    }

    private async void OnSummaryClicked(object sender, EventArgs e)
    {
        var s = await EnsureActiveSeasonAsync();
        if (s == null) return;
        await Navigation.PushAsync(new SeasonSummaryPage(_db, s.Id, s.Name));
    }

    private async void OnDutiesClicked(object sender, EventArgs e)
    {
        var s = await EnsureActiveSeasonAsync();
        if (s == null) return;
        var events = _db.GetEvents(s.Id);
        if (events.Count == 0)
        {
            await DisplayAlert("No Events", "Create a Game or Training event first to assign parent duties.", "OK");
            return;
        }
        var map = new Dictionary<string, GameEvent>();
        foreach (var ev in events.Take(12))
        {
            var lbl = $"{ev.Date} — {ev.Title}";
            if (map.ContainsKey(lbl)) lbl += $" (#{ev.Id})";
            map[lbl] = ev;
        }
        var choice = await DisplayActionSheet("Select Event for Parent Duties", "Cancel", null, map.Keys.ToArray());
        if (!string.IsNullOrEmpty(choice) && map.TryGetValue(choice, out var chosen))
        {
            await Navigation.PushAsync(new DutiesPage(_db, chosen));
        }
    }

    private async void OnMedicalClicked(object sender, EventArgs e)
    {
        var s = await EnsureActiveSeasonAsync();
        if (s == null) return;
        await Navigation.PushAsync(new MedicalQuickPage(_db, s.Id, s.Name));
    }

    private async void OnImportExportClicked(object sender, EventArgs e)
    {
        var s = await EnsureActiveSeasonAsync();
        if (s == null) return;
        await Navigation.PushAsync(new ImportExportPage(_db, s.Id, s.Name));
    }

    private async void OnCopyRosterClicked(object sender, EventArgs e)
    {
        var seasons = _db.GetSeasons();
        if (seasons.Count < 2)
        {
            await DisplayAlert("Need 2 Seasons", "Create a new season first, then copy the roster into it.", "OK");
            return;
        }

        var fromSeason = await PickSeasonAsync("Copy FROM Season", seasons);
        if (fromSeason == null) return;

        var remaining = seasons.Where(s => s.Id != fromSeason.Id).ToList();
        var toSeason = await PickSeasonAsync("Copy TO Season", remaining);
        if (toSeason == null) return;

        _db.CopyRoster(fromSeason.Id, toSeason.Id);
        LoadStatus();
        await DisplayAlert("Done", $"Roster copied from {fromSeason.Name} to {toSeason.Name}!", "OK");
    }
}
