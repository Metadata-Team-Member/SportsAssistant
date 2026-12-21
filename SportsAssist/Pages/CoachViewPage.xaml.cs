using SportsAssist.Data;
using SportsAssist.Models;
using SportsAssist.Services;

namespace SportsAssist.Pages;

public class CoachViewRow
{
    public Player Player { get; set; } = new();
    public string Jersey { get; set; } = "--";
    public string PlayerName { get; set; } = string.Empty;
    public string PrimaryLine { get; set; } = string.Empty;
    public string PrimaryLineColor { get; set; } = "#F8FAFC";
    public string SecondaryLine { get; set; } = string.Empty;
    public bool HasSecondaryLine => !string.IsNullOrWhiteSpace(SecondaryLine);
    public string BadgeText { get; set; } = string.Empty;
    public bool HasBadge => !string.IsNullOrWhiteSpace(BadgeText);
    public string BadgeBgHex { get; set; } = "#10B981";
    public string CardStrokeHex { get; set; } = "#334155";
    public double CardStrokeThickness { get; set; } = 1;
}

public partial class CoachViewPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly int _seasonId;
    private readonly string _seasonName;
    private readonly int _eventId;
    private readonly IDispatcherTimer _uiTimer;

    private int _activeTab; // 0 = Time & Pos, 1 = Key Stats, 2 = Accolades
    private bool _matchScopeOnly;

    public CoachViewPage(DatabaseService db, int seasonId, string seasonName, int eventId = 0)
    {
        InitializeComponent();
        _db = db;
        _seasonId = seasonId;
        _seasonName = seasonName;
        _eventId = eventId;
        _matchScopeOnly = eventId > 0;
        Title = $"Coach View — {seasonName}";

        if (_eventId > 0)
        {
            ScopeMatchBtn.IsVisible = true;
            ScopeSeasonBtn.IsVisible = true;
        }

        _uiTimer = Dispatcher.CreateTimer();
        _uiTimer.Interval = TimeSpan.FromSeconds(1);
        _uiTimer.Tick += (_, _) =>
        {
            MatchClockService.Instance?.TickHousekeeping();
            RefreshLiveBanner();
            if (_activeTab == 0 && (MatchClockService.Instance?.IsRunning ?? false))
            {
                LoadRows();
            }
        };

        UpdateTabStyles();
        UpdateScopeStyles();
        LoadRows();
        RefreshLiveBanner();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadRows();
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
        var clock = MatchClockService.Instance;
        if (clock != null && clock.IsActive)
        {
            LiveTimerBanner.IsVisible = true;
            LiveTimerLabel.Text = clock.BannerText;
            var accent = clock.IsRunning && clock.RemainingSeconds > 0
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
        var clock = MatchClockService.Instance;
        if (clock == null || !clock.IsActive) return;
        var ev = _db.GetEventById(clock.EventId);
        if (ev == null) return;
        await Navigation.PushAsync(new MatchDayPage(_db, ev, clock.SeasonName));
    }

    private void OnScopeMatchClicked(object sender, EventArgs e)
    {
        _matchScopeOnly = true;
        UpdateScopeStyles();
        LoadRows();
    }

    private void OnScopeSeasonClicked(object sender, EventArgs e)
    {
        _matchScopeOnly = false;
        UpdateScopeStyles();
        LoadRows();
    }

    private void OnTabTimeClicked(object sender, EventArgs e) { _activeTab = 0; UpdateTabStyles(); LoadRows(); }
    private void OnTabStatsClicked(object sender, EventArgs e) { _activeTab = 1; UpdateTabStyles(); LoadRows(); }
    private void OnTabAccoladesClicked(object sender, EventArgs e) { _activeTab = 2; UpdateTabStyles(); LoadRows(); }

    private void UpdateScopeStyles()
    {
        if (_eventId <= 0) return;
        ScopeMatchBtn.Text = _matchScopeOnly ? "✓ This Match" : "This Match";
        ScopeSeasonBtn.Text = !_matchScopeOnly ? "✓ Season" : "Season";
        StyleToggle(ScopeMatchBtn, _matchScopeOnly);
        StyleToggle(ScopeSeasonBtn, !_matchScopeOnly);
    }

    private void UpdateTabStyles()
    {
        TabTimeBtn.Text = _activeTab == 0 ? "✓ Time & Pos" : "Time & Pos";
        TabStatsBtn.Text = _activeTab == 1 ? "✓ Key Stats" : "Key Stats";
        TabAccoladesBtn.Text = _activeTab == 2 ? "✓ Accolades" : "Accolades";

        StyleTab(TabTimeBtn, _activeTab == 0);
        StyleTab(TabStatsBtn, _activeTab == 1);
        StyleTab(TabAccoladesBtn, _activeTab == 2);
    }

    private static void StyleTab(Button btn, bool active)
    {
        btn.BackgroundColor = active ? Color.FromArgb("#F59E0B") : Color.FromArgb("#1E293B");
        btn.TextColor = active ? Color.FromArgb("#0F172A") : Color.FromArgb("#F8FAFC");
        btn.BorderColor = active ? Color.FromArgb("#F8FAFC") : Color.FromArgb("#475569");
        btn.BorderWidth = active ? 2 : 1;
    }

    private static void StyleToggle(Button btn, bool active)
    {
        btn.BackgroundColor = active ? Color.FromArgb("#38BDF8") : Color.FromArgb("#1E293B");
        btn.TextColor = active ? Color.FromArgb("#0F172A") : Color.FromArgb("#CBD5E1");
        btn.BorderColor = active ? Color.FromArgb("#F8FAFC") : Color.FromArgb("#475569");
        btn.BorderWidth = active ? 1.5 : 1;
    }

    private void LoadRows()
    {
        var players = _db.GetPlayers(_seasonId);
        int scopeEventId = _matchScopeOnly ? _eventId : 0;
        var stints = _db.GetPlayerStintSummaries(_seasonId, scopeEventId);
        var quarters = _db.GetQuartersPlayedMap(_seasonId, scopeEventId);
        var clock = MatchClockService.Instance;
        bool includeLive = clock != null && clock.IsActive && clock.SeasonId == _seasonId &&
                           (!_matchScopeOnly || clock.EventId == _eventId);

        var rows = new List<CoachViewRow>();

        if (_activeTab == 0)
        {
            SubtitleLabel.Text = _matchScopeOnly
                ? "This match — sorted by least field time first"
                : "Full season — sorted by least field time first";

            var enriched = players.Select(p =>
            {
                stints.TryGetValue(p.Id, out var sum);
                int fSec = sum?.FieldSeconds ?? 0;
                int bSec = sum?.BenchSeconds ?? 0;
                if (includeLive)
                {
                    var (lf, lb) = clock!.GetUnflushedLiveSeconds(p.Id);
                    fSec += lf;
                    bSec += lb;
                }
                int qPlayed = quarters.TryGetValue(p.Id, out var q) ? q : 0;
                string posText = sum != null && sum.PositionSeconds.Count > 0
                    ? sum.PositionBreakdownText
                    : (qPlayed > 0 ? $"{qPlayed}Q logged (no timer stints yet)" : "No field time recorded yet");
                return (Player: p, FieldSec: fSec, BenchSec: bSec, Quarters: qPlayed, PosText: posText);
            })
            .OrderBy(x => x.FieldSec)
            .ThenByDescending(x => x.BenchSec)
            .ThenBy(x => x.Quarters)
            .ThenBy(x => x.Player.FirstName)
            .ToList();

            int maxField = enriched.Count > 0 ? enriched.Max(x => x.FieldSec) : 0;
            int minField = enriched.Count > 0 ? enriched.Min(x => x.FieldSec) : 0;

            foreach (var item in enriched)
            {
                bool dueOn = (maxField - item.FieldSec) >= 120 || (item.BenchSec > item.FieldSec && item.BenchSec >= 60);
                rows.Add(new CoachViewRow
                {
                    Player = item.Player,
                    Jersey = item.Player.DisplayJersey,
                    PlayerName = item.Player.FullName,
                    PrimaryLine = $"Field {SportProfile.FormatMinutes(item.FieldSec)}  •  Bench {SportProfile.FormatMinutes(item.BenchSec)}" +
                                  (item.Quarters > 0 ? $"  •  {item.Quarters}Q" : ""),
                    PrimaryLineColor = dueOn ? "#10B981" : "#38BDF8",
                    SecondaryLine = $"Positions: {item.PosText}",
                    BadgeText = dueOn ? "▲ DUE ON" : (item.FieldSec == maxField && maxField > minField ? "TOP MINS" : ""),
                    BadgeBgHex = dueOn ? "#10B981" : "#F59E0B",
                    CardStrokeHex = dueOn ? "#10B981" : "#334155",
                    CardStrokeThickness = dueOn ? 1.5 : 1
                });
            }
        }
        else if (_activeTab == 1)
        {
            SubtitleLabel.Text = "Season stats — tap any player to open their card";
            foreach (var p in players.OrderByDescending(x => x.OverallRating).ThenByDescending(x => x.Goals))
            {
                rows.Add(new CoachViewRow
                {
                    Player = p,
                    Jersey = p.DisplayJersey,
                    PlayerName = p.FullName,
                    PrimaryLine = $"GLS {p.Goals}  •  AST {p.Assists}  •  TCK {p.Tackles}  •  ★ {p.MvpStars}",
                    PrimaryLineColor = "#F8FAFC",
                    SecondaryLine = $"Attendance {p.AttendanceText} ({p.AttendedSessions}/{p.TotalSessions})  •  Games {p.GamesPlayed}  •  Pos: {p.DisplayPosition}",
                    BadgeText = $"OVR {p.OverallRating}",
                    BadgeBgHex = "#F59E0B",
                    CardStrokeHex = "#334155",
                    CardStrokeThickness = 1
                });
            }
        }
        else
        {
            SubtitleLabel.Text = "End-of-year accolades & highlights — tap a player to add one";
            var allAccolades = _db.GetPlayerAccolades(_seasonId);
            var byPlayer = allAccolades.GroupBy(a => a.PlayerId).ToDictionary(g => g.Key, g => g.ToList());

            foreach (var p in players.OrderByDescending(x => byPlayer.TryGetValue(x.Id, out var l) ? l.Count : 0).ThenBy(x => x.FirstName))
            {
                byPlayer.TryGetValue(p.Id, out var list);
                int count = list?.Count ?? 0;
                string latest = count > 0
                    ? string.Join("  •  ", list!.Take(3).Select(a => string.IsNullOrWhiteSpace(a.Note) ? a.Category : $"{a.Category}: {a.Note}"))
                    : "No accolades recorded yet — tap player to add one";

                rows.Add(new CoachViewRow
                {
                    Player = p,
                    Jersey = p.DisplayJersey,
                    PlayerName = p.FullName,
                    PrimaryLine = count > 0 ? $"🏅 {count} accolade(s) recorded" : "No accolades yet",
                    PrimaryLineColor = count > 0 ? "#F59E0B" : "#94A3B8",
                    SecondaryLine = latest,
                    BadgeText = count > 0 ? $"🏅 {count}" : "",
                    BadgeBgHex = "#F59E0B",
                    CardStrokeHex = count > 0 ? "#F59E0B" : "#334155",
                    CardStrokeThickness = count > 0 ? 1.5 : 1
                });
            }
        }

        CoachList.ItemsSource = rows;
    }

    private async void OnPlayerRowTapped(object? sender, TappedEventArgs e)
    {
        if (sender is VisualElement ve && ve.BindingContext is CoachViewRow row)
        {
            await Navigation.PushAsync(new PlayerEditPage(_db, row.Player));
        }
    }
}
