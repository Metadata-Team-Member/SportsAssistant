using SportsAssist.Data;
using SportsAssist.Models;
using SportsAssist.Services;

namespace SportsAssist.Pages;

public partial class MatchDayPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly GameEvent _event;
    private readonly string _seasonName;
    private readonly IDispatcherTimer _timer;

    private static readonly int[] QuarterLengths = { 10, 12, 15, 20 };
    private int _lengthIndex = 2; // 15m default
    private int _quarter = 1;
    private int _secondsRemaining = 15 * 60;
    private bool _running;
    private int _ourScore;
    private int _theirScore;

    public MatchDayPage(DatabaseService db, GameEvent ev, string seasonName)
    {
        InitializeComponent();
        _db = db;
        _event = ev;
        _seasonName = seasonName;
        Title = $"Match-Day — {ev.Title}";

        _ourScore = ev.OurScore ?? 0;
        _theirScore = ev.TheirScore ?? 0;
        OppNameLabel.Text = string.IsNullOrWhiteSpace(ev.Opponent) ? "OPPONENT" : ev.Opponent.ToUpperInvariant();
        OurScoreLabel.Text = _ourScore.ToString();
        TheirScoreLabel.Text = _theirScore.ToString();

        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromSeconds(1);
        _timer.Tick += OnTimerTick;

        UpdateTimerUI();
        LoadPlayers();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _timer.Stop();
        _running = false;
    }

    private void LoadPlayers()
    {
        PlayersList.ItemsSource = _db.GetPlayers(_event.SeasonId);
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        if (_secondsRemaining > 0)
        {
            _secondsRemaining--;
            UpdateTimerUI();
        }
        else
        {
            _timer.Stop();
            _running = false;
            StartPauseBtn.Text = "▶ Start";
            TimerLabel.TextColor = Color.FromArgb("#F59E0B");
        }
    }

    private void UpdateTimerUI()
    {
        var ts = TimeSpan.FromSeconds(_secondsRemaining);
        TimerLabel.Text = $"{(int)ts.TotalMinutes:00}:{ts.Seconds:00}";
        TimerLabel.TextColor = _secondsRemaining <= 60 ? Color.FromArgb("#F87171") : Color.FromArgb("#F8FAFC");
        QuarterLabel.Text = $"Q{_quarter}";
        LengthBtn.Text = $"{QuarterLengths[_lengthIndex]}m";
    }

    private void OnStartPauseClicked(object sender, EventArgs e)
    {
        if (_running)
        {
            _timer.Stop();
            _running = false;
            StartPauseBtn.Text = "▶ Start";
        }
        else
        {
            if (_secondsRemaining <= 0) _secondsRemaining = QuarterLengths[_lengthIndex] * 60;
            _timer.Start();
            _running = true;
            StartPauseBtn.Text = "⏸ Pause";
        }
    }

    private void OnResetTimerClicked(object sender, EventArgs e)
    {
        _timer.Stop();
        _running = false;
        StartPauseBtn.Text = "▶ Start";
        _secondsRemaining = QuarterLengths[_lengthIndex] * 60;
        UpdateTimerUI();
    }

    private void OnNextQuarterClicked(object sender, EventArgs e)
    {
        _timer.Stop();
        _running = false;
        StartPauseBtn.Text = "▶ Start";
        _quarter = _quarter >= 4 ? 1 : _quarter + 1;
        _secondsRemaining = QuarterLengths[_lengthIndex] * 60;
        UpdateTimerUI();
    }

    private void OnCycleLengthClicked(object sender, EventArgs e)
    {
        _lengthIndex = (_lengthIndex + 1) % QuarterLengths.Length;
        if (!_running)
        {
            _secondsRemaining = QuarterLengths[_lengthIndex] * 60;
        }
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

    private async void OnShareUpdateClicked(object sender, EventArgs e)
    {
        var allEvents = _db.GetEvents(_event.SeasonId).OrderBy(x => x.Date).ThenBy(x => x.Time).ToList();
        var nextEv = allEvents.FirstOrDefault(x => x.Id != _event.Id && string.Compare(x.Date, _event.Date, StringComparison.Ordinal) >= 0);
        var nextDuties = nextEv != null ? _db.GetEventDuties(nextEv.Id) : new List<EventDuty>();
        var text = ExportRenderer.BuildParentUpdateText(_event, nextEv, nextDuties);
        var fileName = $"ParentUpdate_{DatabaseService.SanitizeFileName(_event.Title)}.txt";
        var artifact = ExportRenderer.CreateTextArtifact($"Parent Update — {_event.Title}", "CHAT UPDATE", fileName, text);
        await Navigation.PushAsync(new ExportPreviewPage(artifact));
    }
}
