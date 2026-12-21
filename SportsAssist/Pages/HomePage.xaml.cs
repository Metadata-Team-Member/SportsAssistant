using SportsAssist.Data;
using SportsAssist.Helpers;
using SportsAssist.Models;
using SportsAssist.Services;

namespace SportsAssist.Pages;

public partial class HomePage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly MatchClockService _clock;
    private readonly IDispatcherTimer _uiTimer;
    private Season? _activeSeason;

    public HomePage(DatabaseService db, MatchClockService clock)
    {
        InitializeComponent();
        _db = db;
        _clock = clock;

        _uiTimer = Dispatcher.CreateTimer();
        _uiTimer.Interval = TimeSpan.FromSeconds(1);
        _uiTimer.Tick += (_, _) =>
        {
            _clock.TickHousekeeping();
            RefreshLiveBanner();
        };

        LoadStatus();
        RefreshLiveBanner();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadStatus();
        RefreshLiveBanner();
        _uiTimer.Start();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _uiTimer.Stop();
    }

    private void RefreshLiveBanner()
    {
        if (_clock.IsActive)
        {
            LiveTimerBanner.IsVisible = true;
            LiveTimerLabel.Text = _clock.BannerText;
            var accent = _clock.IsRunning && _clock.RemainingSeconds > 0
                ? Color.FromArgb("#10B981")
                : Color.FromArgb("#F59E0B");
            LiveTimerBanner.Stroke = accent;
            LiveTimerLabel.TextColor = accent;
        }
        else
        {
            LiveTimerBanner.IsVisible = false;
        }
    }

    private async void OnLiveTimerBannerTapped(object? sender, TappedEventArgs e)
    {
        if (!_clock.IsActive) return;
        var ev = _db.GetEventById(_clock.EventId);
        if (ev == null) return;
        await Navigation.PushAsync(new MatchDayPage(_db, ev, _clock.SeasonName));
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

        var choice = await DisplayActionSheet(title, "Close", null, labelMap.Keys.ToArray());
        if (string.IsNullOrEmpty(choice) || choice == "Close") return null;
        return labelMap.TryGetValue(choice, out var selected) ? selected : null;
    }

    private async Task<Season?> EnsureActiveSeasonAsync()
    {
        if (_activeSeason != null) return _activeSeason;
        var seasons = _db.GetSeasons();
        if (seasons.Count == 0)
        {
            bool go = await AppDialogs.InfoWithActionAsync(
                this,
                "No Seasons Yet",
                "Create a season first under Seasons & Sports.",
                actionText: "Go to Seasons →");
            if (go) await Navigation.PushAsync(new SeasonsPage(_db));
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
        int activeEvId = (_clock.IsActive && _clock.SeasonId == s.Id) ? _clock.EventId : 0;
        int activeQ = (_clock.IsActive && _clock.SeasonId == s.Id) ? _clock.Quarter : 1;
        await Navigation.PushAsync(new FormationPage(_db, s.Id, s.Name, activeEvId, activeQ));
    }

    private async void OnCoachViewClicked(object sender, EventArgs e)
    {
        var s = await EnsureActiveSeasonAsync();
        if (s == null) return;
        int activeEvId = (_clock.IsActive && _clock.SeasonId == s.Id) ? _clock.EventId : 0;
        await Navigation.PushAsync(new CoachViewPage(_db, s.Id, s.Name, activeEvId));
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
            bool create = await AppDialogs.InfoWithActionAsync(
                this,
                "No Games Yet",
                "You haven't added a game for this season yet. Tap OK to close, or start a Quick Match-Day game now.",
                actionText: "Quick Game →");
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
        var choice = await DisplayActionSheet("Select Game for Match-Day", "Close", null, map.Keys.ToArray());
        if (!string.IsNullOrEmpty(choice) && choice != "Close" && map.TryGetValue(choice, out var chosen))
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
            bool go = await AppDialogs.InfoWithActionAsync(
                this,
                "No Events Yet",
                "Create a Game or Training event first so you can assign parent duties.",
                actionText: "Go to Events →");
            if (go) await Navigation.PushAsync(new EventsPage(_db, s.Id, s.Name));
            return;
        }
        var map = new Dictionary<string, GameEvent>();
        foreach (var ev in events.Take(12))
        {
            var lbl = $"{ev.Date} — {ev.Title}";
            if (map.ContainsKey(lbl)) lbl += $" (#{ev.Id})";
            map[lbl] = ev;
        }
        var choice = await DisplayActionSheet("Select Event for Parent Duties", "Close", null, map.Keys.ToArray());
        if (!string.IsNullOrEmpty(choice) && choice != "Close" && map.TryGetValue(choice, out var chosen))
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
            bool go = await AppDialogs.InfoWithActionAsync(
                this,
                "Need 2 Seasons",
                "Create a new season first, then copy your roster into it.",
                actionText: "Go to Seasons →");
            if (go) await Navigation.PushAsync(new SeasonsPage(_db));
            return;
        }

        var fromSeason = await PickSeasonAsync("Copy FROM Season", seasons);
        if (fromSeason == null) return;

        var remaining = seasons.Where(s => s.Id != fromSeason.Id).ToList();
        var toSeason = await PickSeasonAsync("Copy TO Season", remaining);
        if (toSeason == null) return;

        _db.CopyRoster(fromSeason.Id, toSeason.Id);
        LoadStatus();
        await AppDialogs.InfoAsync(this, "Done", $"Roster copied from {fromSeason.Name} to {toSeason.Name}!");
    }
}
