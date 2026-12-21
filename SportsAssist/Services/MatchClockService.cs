using SportsAssist.Controls;
using SportsAssist.Data;
using SportsAssist.Models;

namespace SportsAssist.Services;

public class MatchClockService
{
    public static MatchClockService? Instance { get; private set; }

    private readonly DatabaseService _db;
    private readonly object _lock = new();

    private const string PrefEventId = "clock_event_id";
    private const string PrefSeasonId = "clock_season_id";
    private const string PrefSeasonName = "clock_season_name";
    private const string PrefSportName = "clock_sport_name";
    private const string PrefEventTitle = "clock_event_title";
    private const string PrefQuarter = "clock_quarter";
    private const string PrefLengthSec = "clock_length_sec";
    private const string PrefPausedRem = "clock_paused_rem";
    private const string PrefStartedUtc = "clock_started_utc";
    private const string PrefRunning = "clock_running";

    public int EventId { get; private set; }
    public int SeasonId { get; private set; }
    public string SeasonName { get; private set; } = string.Empty;
    public string SportName { get; private set; } = string.Empty;
    public string EventTitle { get; private set; } = string.Empty;
    public int Quarter { get; private set; } = 1;
    public int QuarterLengthSeconds { get; private set; } = 15 * 60;
    public int PausedRemainingSeconds { get; private set; } = 15 * 60;
    public DateTimeOffset? StartedUtc { get; private set; }
    public bool IsRunning { get; private set; }

    // Active stint tracking (PlayerId -> (ZoneLabel, IsBench))
    private Dictionary<int, (string ZoneLabel, bool IsBench)> _activeAssignments = new();
    private DateTimeOffset? _lastStintFlushUtc;

    public bool IsActive => EventId > 0;

    public MatchClockService(DatabaseService db)
    {
        _db = db;
        Instance = this;
        RestoreFromPreferences();
    }

    public int RemainingSeconds
    {
        get
        {
            lock (_lock)
            {
                if (!IsRunning || !StartedUtc.HasValue)
                    return Math.Max(0, PausedRemainingSeconds);

                var elapsed = (int)Math.Floor((DateTimeOffset.UtcNow - StartedUtc.Value).TotalSeconds);
                return Math.Max(0, PausedRemainingSeconds - Math.Max(0, elapsed));
            }
        }
    }

    public string FormattedRemaining
    {
        get
        {
            var rem = RemainingSeconds;
            var ts = TimeSpan.FromSeconds(rem);
            return $"{(int)ts.TotalMinutes:00}:{ts.Seconds:00}";
        }
    }

    public string BannerText
    {
        get
        {
            if (!IsActive) return string.Empty;
            var status = IsRunning && RemainingSeconds > 0 ? "▶ LIVE" : (RemainingSeconds == 0 ? "⏹ END" : "⏸ PAUSED");
            return $"{status}  Q{Quarter}  {FormattedRemaining}  •  {EventTitle} — Tap to return";
        }
    }

    public void AttachMatch(GameEvent ev, string seasonName, string sportName)
    {
        lock (_lock)
        {
            if (EventId == ev.Id && SeasonId == ev.SeasonId)
            {
                EventTitle = ev.Title;
                SeasonName = seasonName;
                SportName = sportName;
                EnsureAssignmentsLoadedLocked();
                SaveToPreferencesLocked();
                return;
            }

            FlushElapsedStintsLocked();
            EventId = ev.Id;
            SeasonId = ev.SeasonId;
            SeasonName = seasonName;
            SportName = sportName;
            EventTitle = ev.Title;
            Quarter = 1;
            PausedRemainingSeconds = QuarterLengthSeconds;
            StartedUtc = null;
            IsRunning = false;
            _lastStintFlushUtc = null;
            _activeAssignments.Clear();
            EnsureAssignmentsLoadedLocked();
            SaveToPreferencesLocked();
        }
    }

    public void Start()
    {
        lock (_lock)
        {
            if (!IsActive) return;
            if (IsRunning)
            {
                CheckAutoExpireLocked();
                return;
            }
            if (PausedRemainingSeconds <= 0)
                PausedRemainingSeconds = QuarterLengthSeconds;

            EnsureAssignmentsLoadedLocked();
            var now = DateTimeOffset.UtcNow;
            StartedUtc = now;
            _lastStintFlushUtc = now;
            IsRunning = true;
            SaveToPreferencesLocked();
        }
    }

    public void Pause()
    {
        lock (_lock)
        {
            if (!IsRunning) return;
            FlushElapsedStintsLocked();
            PausedRemainingSeconds = ComputeRemainingLocked(DateTimeOffset.UtcNow);
            StartedUtc = null;
            _lastStintFlushUtc = null;
            IsRunning = false;
            SaveToPreferencesLocked();
        }
    }

    public void ResetQuarter()
    {
        lock (_lock)
        {
            FlushElapsedStintsLocked();
            IsRunning = false;
            StartedUtc = null;
            _lastStintFlushUtc = null;
            PausedRemainingSeconds = QuarterLengthSeconds;
            SaveToPreferencesLocked();
        }
    }

    public void SetQuarter(int quarter)
    {
        lock (_lock)
        {
            FlushElapsedStintsLocked();
            IsRunning = false;
            StartedUtc = null;
            _lastStintFlushUtc = null;
            Quarter = Math.Clamp(quarter, 1, 4);
            PausedRemainingSeconds = QuarterLengthSeconds;
            _activeAssignments.Clear();
            EnsureAssignmentsLoadedLocked();
            SaveToPreferencesLocked();
        }
    }

    public void NextQuarter()
    {
        int next = Quarter >= 4 ? 1 : Quarter + 1;
        SetQuarter(next);
    }

    public void SetQuarterLengthMinutes(int minutes)
    {
        lock (_lock)
        {
            QuarterLengthSeconds = Math.Clamp(minutes, 1, 60) * 60;
            if (!IsRunning)
            {
                PausedRemainingSeconds = QuarterLengthSeconds;
            }
            SaveToPreferencesLocked();
        }
    }

    public void SyncFormationState(int seasonId, int eventId, int quarter, FieldSurface surface,
        IEnumerable<OvalSlotView> onFieldSlots, IEnumerable<Player> allPlayers)
    {
        lock (_lock)
        {
            // Only track stints if this matches the active clock's season/match (or generic season formation when active)
            if (IsActive && SeasonId == seasonId && (eventId == 0 || eventId == EventId))
            {
                FlushElapsedStintsLocked();
            }

            if (!IsActive || SeasonId != seasonId || (eventId != 0 && eventId != EventId) || quarter != Quarter)
                return;

            var nextMap = new Dictionary<int, (string ZoneLabel, bool IsBench)>();
            var onFieldIds = new HashSet<int>();
            foreach (var slot in onFieldSlots)
            {
                onFieldIds.Add(slot.Player.Id);
                var zone = !string.IsNullOrWhiteSpace(slot.CustomPosition)
                    ? slot.CustomPosition!
                    : SportProfile.GetZoneLabel(surface, slot.NormX, slot.NormY);
                nextMap[slot.Player.Id] = (zone, false);
            }
            foreach (var p in allPlayers)
            {
                if (!onFieldIds.Contains(p.Id))
                    nextMap[p.Id] = ("Bench", true);
            }
            _activeAssignments = nextMap;
            if (IsRunning && !_lastStintFlushUtc.HasValue)
                _lastStintFlushUtc = DateTimeOffset.UtcNow;
        }
    }

    public void TickHousekeeping()
    {
        lock (_lock)
        {
            CheckAutoExpireLocked();
            // Flush every 15 seconds while running so data is safely persisted even if app is killed
            if (IsRunning && _lastStintFlushUtc.HasValue && (DateTimeOffset.UtcNow - _lastStintFlushUtc.Value).TotalSeconds >= 15)
            {
                FlushElapsedStintsLocked();
            }
        }
    }

    public void FlushStintsNow()
    {
        lock (_lock)
        {
            FlushElapsedStintsLocked();
        }
    }

    public (int LiveFieldSecs, int LiveBenchSecs) GetUnflushedLiveSeconds(int playerId)
    {
        lock (_lock)
        {
            if (!IsRunning || !_lastStintFlushUtc.HasValue || !_activeAssignments.TryGetValue(playerId, out var state))
                return (0, 0);

            int pending = ComputeFlushableElapsedLocked(DateTimeOffset.UtcNow);
            if (pending <= 0) return (0, 0);
            return state.IsBench ? (0, pending) : (pending, 0);
        }
    }

    private void CheckAutoExpireLocked()
    {
        if (!IsRunning || !StartedUtc.HasValue) return;
        if (ComputeRemainingLocked(DateTimeOffset.UtcNow) <= 0)
        {
            FlushElapsedStintsLocked();
            PausedRemainingSeconds = 0;
            StartedUtc = null;
            _lastStintFlushUtc = null;
            IsRunning = false;
            SaveToPreferencesLocked();
        }
    }

    private int ComputeRemainingLocked(DateTimeOffset now)
    {
        if (!IsRunning || !StartedUtc.HasValue) return Math.Max(0, PausedRemainingSeconds);
        int elapsed = (int)Math.Floor((now - StartedUtc.Value).TotalSeconds);
        return Math.Max(0, PausedRemainingSeconds - Math.Max(0, elapsed));
    }

    private int ComputeFlushableElapsedLocked(DateTimeOffset now)
    {
        if (!IsRunning || !_lastStintFlushUtc.HasValue || !StartedUtc.HasValue) return 0;
        var quarterEndUtc = StartedUtc.Value.AddSeconds(PausedRemainingSeconds);
        var effectiveNow = now > quarterEndUtc ? quarterEndUtc : now;
        if (effectiveNow <= _lastStintFlushUtc.Value) return 0;
        return (int)Math.Floor((effectiveNow - _lastStintFlushUtc.Value).TotalSeconds);
    }

    private void FlushElapsedStintsLocked()
    {
        if (!IsActive || !IsRunning || !_lastStintFlushUtc.HasValue || _activeAssignments.Count == 0)
            return;

        var now = DateTimeOffset.UtcNow;
        int secs = ComputeFlushableElapsedLocked(now);
        if (secs <= 0) return;

        var batch = _activeAssignments.Select(kv => (kv.Key, kv.Value.ZoneLabel, kv.Value.IsBench, secs)).ToList();
        _db.RecordPlayerStintsBatch(SeasonId, EventId, Quarter, batch);
        _lastStintFlushUtc = _lastStintFlushUtc.Value.AddSeconds(secs);
    }

    private void EnsureAssignmentsLoadedLocked()
    {
        if (_activeAssignments.Count > 0 || SeasonId <= 0) return;

        var players = _db.GetPlayers(SeasonId);
        if (players.Count == 0) return;

        var surface = SportProfile.DetectSurface(SportName);
        var plan = _db.GetQuarterPlan(SeasonId, EventId, Quarter);
        if (plan.Count == 0 && EventId > 0)
            plan = _db.GetQuarterPlan(SeasonId, 0, Quarter);

        var onField = new Dictionary<int, string>();
        if (plan.Count > 0)
        {
            foreach (var s in plan)
            {
                var zone = !string.IsNullOrWhiteSpace(s.PositionLabel)
                    ? s.PositionLabel!
                    : SportProfile.GetZoneLabel(surface, s.NormX, s.NormY);
                onField[s.PlayerId] = zone;
            }
        }
        else
        {
            var templates = _db.GetFormationTemplates(SeasonId);
            if (templates.Count > 0)
            {
                var slots = _db.GetFormationSlots(templates[0].Id);
                foreach (var s in slots)
                {
                    onField[s.PlayerId] = SportProfile.GetZoneLabel(surface, s.NormX, s.NormY);
                }
            }
        }

        // Only populate assignments if at least 1 player is placed on field (so we don't mark everyone Bench when coach hasn't set formations yet)
        if (onField.Count == 0) return;

        foreach (var p in players)
        {
            if (onField.TryGetValue(p.Id, out var zone))
                _activeAssignments[p.Id] = (zone, false);
            else
                _activeAssignments[p.Id] = ("Bench", true);
        }
    }

    private void SaveToPreferencesLocked()
    {
        try
        {
            Preferences.Default.Set(PrefEventId, EventId);
            Preferences.Default.Set(PrefSeasonId, SeasonId);
            Preferences.Default.Set(PrefSeasonName, SeasonName);
            Preferences.Default.Set(PrefSportName, SportName);
            Preferences.Default.Set(PrefEventTitle, EventTitle);
            Preferences.Default.Set(PrefQuarter, Quarter);
            Preferences.Default.Set(PrefLengthSec, QuarterLengthSeconds);
            Preferences.Default.Set(PrefPausedRem, PausedRemainingSeconds);
            Preferences.Default.Set(PrefStartedUtc, StartedUtc?.ToString("O") ?? "");
            Preferences.Default.Set(PrefRunning, IsRunning);
        }
        catch
        {
            // Ignore preferences errors
        }
    }

    private void RestoreFromPreferences()
    {
        try
        {
            EventId = Preferences.Default.Get(PrefEventId, 0);
            SeasonId = Preferences.Default.Get(PrefSeasonId, 0);
            SeasonName = Preferences.Default.Get(PrefSeasonName, "");
            SportName = Preferences.Default.Get(PrefSportName, "");
            EventTitle = Preferences.Default.Get(PrefEventTitle, "");
            Quarter = Math.Clamp(Preferences.Default.Get(PrefQuarter, 1), 1, 4);
            QuarterLengthSeconds = Math.Clamp(Preferences.Default.Get(PrefLengthSec, 15 * 60), 60, 3600);
            PausedRemainingSeconds = Math.Clamp(Preferences.Default.Get(PrefPausedRem, QuarterLengthSeconds), 0, 3600);
            var startStr = Preferences.Default.Get(PrefStartedUtc, "");
            StartedUtc = DateTimeOffset.TryParse(startStr, out var parsed) ? parsed : null;
            IsRunning = Preferences.Default.Get(PrefRunning, false) && StartedUtc.HasValue && EventId > 0;
            if (IsRunning)
            {
                EnsureAssignmentsLoadedLocked();
                _lastStintFlushUtc = StartedUtc;
                CheckAutoExpireLocked();
            }
        }
        catch
        {
            EventId = 0;
            IsRunning = false;
        }
    }
}
