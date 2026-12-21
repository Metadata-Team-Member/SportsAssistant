using SportsAssist.Data;
using SportsAssist.Helpers;
using SportsAssist.Models;
using SportsAssist.Services;

namespace SportsAssist.Pages;

public partial class MatchDayPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly MatchClockService _clock;
    private readonly GameEvent _event;
    private readonly string _seasonName;
    private readonly string _sportName;
    private readonly IDispatcherTimer _uiTimer;

    private static readonly int[] QuarterLengths = { 10, 12, 15, 20 };
    private int _ourScore;
    private int _theirScore;
    private bool _switchPromptChecked;

    public MatchDayPage(DatabaseService db, GameEvent ev, string seasonName)
    {
        InitializeComponent();
        _db = db;
        _clock = MatchClockService.Instance ?? new MatchClockService(db);
        _event = ev;
        _seasonName = seasonName;
        _sportName = _db.GetSeasonById(ev.SeasonId)?.SportName ?? "";
        Title = $"Match-Day — {ev.Title}";

        _ourScore = ev.OurScore ?? 0;
        _theirScore = ev.TheirScore ?? 0;
        OppNameLabel.Text = string.IsNullOrWhiteSpace(ev.Opponent) ? "OPPONENT" : ev.Opponent.ToUpperInvariant();
        OurScoreLabel.Text = _ourScore.ToString();
        TheirScoreLabel.Text = _theirScore.ToString();

        _uiTimer = Dispatcher.CreateTimer();
        _uiTimer.Interval = TimeSpan.FromSeconds(1);
        _uiTimer.Tick += (_, _) =>
        {
            _clock.TickHousekeeping();
            UpdateTimerUI();
        };

        // Attach immediately if no other match is running
        if (!_clock.IsActive || _clock.EventId == _event.Id)
        {
            _clock.AttachMatch(_event, _seasonName, _sportName);
            _switchPromptChecked = true;
        }

        UpdateTimerUI();
        LoadPlayers();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!_switchPromptChecked && _clock.IsActive && _clock.EventId != _event.Id)
        {
            _switchPromptChecked = true;
            if (_clock.IsRunning)
            {
                bool switchMatch = await AppDialogs.InfoWithActionAsync(
                    this,
                    "Match Timer Already Running",
                    $"A live timer is currently running for '{_clock.EventTitle}' (Q{_clock.Quarter} {_clock.FormattedRemaining}). Tap OK to return to that match, or Switch to start a fresh clock for '{_event.Title}'.",
                    actionText: "Switch & Reset →",
                    okText: "Keep Running");

                if (!switchMatch)
                {
                    var runningEv = _db.GetEventById(_clock.EventId);
                    await Navigation.PopAsync();
                    if (runningEv != null)
                        await Navigation.PushAsync(new MatchDayPage(_db, runningEv, _clock.SeasonName));
                    return;
                }
            }
            _clock.AttachMatch(_event, _seasonName, _sportName);
        }

        UpdateTimerUI();
        LoadPlayers();
        _uiTimer.Start();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        // Only stop the local UI refresh ticker — NEVER stop MatchClockService!
        _uiTimer.Stop();
    }

    private void LoadPlayers()
    {
        var players = _db.GetPlayers(_event.SeasonId);
        var matchStints = _db.GetPlayerStintSummaries(_event.SeasonId, _event.Id);
        foreach (var p in players)
        {
            matchStints.TryGetValue(p.Id, out var sum);
            int fSec = sum?.FieldSeconds ?? 0;
            int bSec = sum?.BenchSeconds ?? 0;
            if (_clock.IsActive && _clock.EventId == _event.Id)
            {
                var (lf, lb) = _clock.GetUnflushedLiveSeconds(p.Id);
                fSec += lf;
                bSec += lb;
            }
            p.FieldSeconds = fSec;
            p.BenchSeconds = bSec;
        }
        PlayersList.ItemsSource = players;
    }

    private void UpdateTimerUI()
    {
        int rem = _clock.RemainingSeconds;
        TimerLabel.Text = _clock.FormattedRemaining;
        TimerLabel.TextColor = rem == 0
            ? Color.FromArgb("#F59E0B")
            : (rem <= 60 ? Color.FromArgb("#F87171") : Color.FromArgb("#F8FAFC"));

        QuarterLabel.Text = $"Q{_clock.Quarter}";
        LengthBtn.Text = $"{_clock.QuarterLengthSeconds / 60}m";
        StartPauseBtn.Text = _clock.IsRunning && rem > 0 ? "⏸ Pause" : "▶ Start";
        StartPauseBtn.BackgroundColor = _clock.IsRunning && rem > 0
            ? Color.FromArgb("#F59E0B")
            : Color.FromArgb("#10B981");
    }

    private void OnStartPauseClicked(object sender, EventArgs e)
    {
        if (_clock.IsRunning && _clock.RemainingSeconds > 0)
            _clock.Pause();
        else
            _clock.Start();

        UpdateTimerUI();
        LoadPlayers();
    }

    private void OnResetTimerClicked(object sender, EventArgs e)
    {
        _clock.ResetQuarter();
        UpdateTimerUI();
    }

    private void OnNextQuarterClicked(object sender, EventArgs e)
    {
        _clock.NextQuarter();
        UpdateTimerUI();
        LoadPlayers();
    }

    private void OnCycleLengthClicked(object sender, EventArgs e)
    {
        int curMins = _clock.QuarterLengthSeconds / 60;
        int idx = Array.IndexOf(QuarterLengths, curMins);
        int nextMins = QuarterLengths[(idx + 1) % QuarterLengths.Length];
        _clock.SetQuarterLengthMinutes(nextMins);
        UpdateTimerUI();
    }

    private void OnScoreClicked(object sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not string param) return;
        var parts = param.Split(':');
        if (parts.Length != 2 || !int.TryParse(parts[1], out int delta)) return;

        if (parts[0] == "Us") _ourScore = Math.Max(0, _ourScore + delta);
        else _theirScore = Math.Max(0, _theirScore + delta);

        OurScoreLabel.Text = _ourScore.ToString();
        TheirScoreLabel.Text = _theirScore.ToString();

        _event.OurScore = _ourScore;
        _event.TheirScore = _theirScore;
        _db.UpdateEventScore(_event.Id, _ourScore, _theirScore);
    }

    private void OnTapStatClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.BindingContext is Player p && btn.CommandParameter is string col)
        {
            _db.IncrementPlayerStat(p.Id, col, 1);
            LoadPlayers();
        }
    }

    private async void OnMedicalClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(new MedicalQuickPage(_db, _event.SeasonId, _seasonName));

    private async void OnOpenFormationsClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(new FormationPage(_db, _event.SeasonId, _seasonName, _event.Id, _clock.Quarter));

    private async void OnOpenCoachViewClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(new CoachViewPage(_db, _event.SeasonId, _seasonName, _event.Id));

    private async void OnShareUpdateClicked(object sender, EventArgs e)
    {
        _clock.FlushStintsNow();
        var allEvents = _db.GetEvents(_event.SeasonId).OrderBy(x => x.Date).ThenBy(x => x.Time).ToList();
        var nextEv = allEvents.FirstOrDefault(x => x.Id != _event.Id && string.Compare(x.Date, _event.Date, StringComparison.Ordinal) >= 0);
        var nextDuties = nextEv != null ? _db.GetEventDuties(nextEv.Id) : new List<EventDuty>();
        var text = ExportRenderer.BuildParentUpdateText(_event, nextEv, nextDuties);
        var fileName = $"ParentUpdate_{DatabaseService.SanitizeFileName(_event.Title)}.txt";
        var artifact = ExportRenderer.CreateTextArtifact($"Parent Update — {_event.Title}", "CHAT UPDATE", fileName, text);
        await Navigation.PushAsync(new ExportPreviewPage(artifact));
    }
}
