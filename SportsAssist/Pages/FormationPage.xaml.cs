using SportsAssist.Controls;
using SportsAssist.Data;
using SportsAssist.Helpers;
using SportsAssist.Models;
using SportsAssist.Services;

namespace SportsAssist.Pages;

public partial class FormationPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly int _seasonId;
    private readonly string _seasonName;
    private readonly int _eventId;
    private readonly OvalFieldDrawable _drawable = new();
    private readonly IDispatcherTimer _uiTimer;

    private string _sportName = string.Empty;
    private FieldSurface _surface = FieldSurface.Oval;
    private List<Player> _allPlayers = new();
    private List<FormationTemplate> _templates = new();
    private FormationTemplate? _activeTemplate;
    private Dictionary<int, int> _quartersMap = new();
    private Dictionary<int, string> _rsvpMap = new();
    private Dictionary<int, PlayerPlayingTimeSummary> _stintMap = new();
    private Dictionary<int, List<FormationQuarterSlot>> _quarterPlans = new()
    {
        [1] = new(), [2] = new(), [3] = new(), [4] = new()
    };

    private int _selectedQuarter = 1;
    private bool _suppressTemplateSelection;

    private static readonly (double X, double Y)[] DefaultSpots =
    {
        (0.50, 0.22), (0.30, 0.28), (0.70, 0.28),
        (0.24, 0.48), (0.50, 0.48), (0.76, 0.48),
        (0.30, 0.68), (0.70, 0.68), (0.50, 0.78),
        (0.50, 0.36), (0.36, 0.58), (0.64, 0.58)
    };

    public FormationPage(DatabaseService db, int seasonId, string seasonName, int eventId = 0, int initialQuarter = 1)
    {
        InitializeComponent();
        _db = db;
        _seasonId = seasonId;
        _seasonName = seasonName;
        _eventId = eventId;
        _selectedQuarter = Math.Clamp(initialQuarter, 1, 4);

        var season = _db.GetSeasonById(_seasonId);
        _sportName = season?.SportName ?? "";
        _surface = SportProfile.DetectSurface(_sportName);
        _drawable.Surface = _surface;
        _drawable.ActiveQuarter = _selectedQuarter;

        Title = $"Formations — {seasonName}";
        SurfaceBadgeLabel.Text = SportProfile.GetSurfaceDisplayName(_surface);
        OvalCanvas.Drawable = _drawable;

        _uiTimer = Dispatcher.CreateTimer();
        _uiTimer.Interval = TimeSpan.FromSeconds(1);
        _uiTimer.Tick += (_, _) =>
        {
            MatchClockService.Instance?.TickHousekeeping();
            RefreshLiveBanner();
            if (MatchClockService.Instance?.IsRunning ?? false)
            {
                RefreshLiveTimesOnCanvas();
            }
        };

        LoadData();
        RefreshLiveBanner();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        RefreshLiveBanner();
        RefreshLiveTimesOnCanvas();
        _uiTimer.Start();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _uiTimer.Stop();
        PersistCurrentQuarterPlan();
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

    private void LoadData()
    {
        _allPlayers = _db.GetPlayers(_seasonId);
        _quartersMap = _db.GetQuartersPlayedMap(_seasonId, _eventId);
        _rsvpMap = _eventId > 0 ? _db.GetRsvpMapForEvent(_eventId) : new Dictionary<int, string>();
        _stintMap = _db.GetPlayerStintSummaries(_seasonId, _eventId);
        _quarterPlans = _db.GetAllQuarterPlans(_seasonId, _eventId);

        foreach (var p in _allPlayers)
        {
            p.QuartersPlayed = _quartersMap.TryGetValue(p.Id, out var q) ? q : 0;
            p.RsvpStatus = _rsvpMap.TryGetValue(p.Id, out var st) ? st : "Unknown";
        }

        _templates = _db.GetFormationTemplates(_seasonId);
        _suppressTemplateSelection = true;
        TemplatePicker.ItemsSource = _templates.Select(t => t.Name).ToList();
        if (_templates.Count > 0)
        {
            _activeTemplate = _templates[0];
            TemplatePicker.SelectedIndex = 0;
        }
        else
        {
            _activeTemplate = null;
        }
        _suppressTemplateSelection = false;

        // Prefer saved quarter plan for _selectedQuarter; fallback to template or smart auto-place
        if (_quarterPlans[_selectedQuarter].Count > 0)
        {
            LoadSlotsFromQuarterPlan(_quarterPlans[_selectedQuarter]);
        }
        else if (_activeTemplate != null)
        {
            LoadSlotsForTemplate(_activeTemplate.Id);
            PersistCurrentQuarterPlan();
        }
        else
        {
            _drawable.Slots.Clear();
            for (int i = 0; i < Math.Min(_allPlayers.Count, 7); i++)
            {
                var spot = DefaultSpots[i % DefaultSpots.Length];
                _drawable.Slots.Add(BuildSlotView(_allPlayers[i], spot.X, spot.Y, null));
            }
            if (_drawable.Slots.Count > 0)
                PersistCurrentQuarterPlan();
        }

        SyncClockWithFormation();
        UpdateQuarterButtons();
        RefreshBenchTray();
        OvalCanvas.Invalidate();
    }

    private OvalSlotView BuildSlotView(Player player, double x, double y, string? customPos)
    {
        var (fSec, _) = GetPlayerMatchSeconds(player.Id);
        return new OvalSlotView
        {
            Player = player,
            NormX = x,
            NormY = y,
            QuartersPlayed = player.QuartersPlayed,
            CustomPosition = customPos,
            FieldSeconds = fSec
        };
    }

    private (int FieldSec, int BenchSec) GetPlayerMatchSeconds(int playerId)
    {
        _stintMap.TryGetValue(playerId, out var sum);
        int fSec = sum?.FieldSeconds ?? 0;
        int bSec = sum?.BenchSeconds ?? 0;
        var clock = MatchClockService.Instance;
        if (clock != null && clock.IsActive && clock.SeasonId == _seasonId && (_eventId == 0 || clock.EventId == _eventId))
        {
            var (lf, lb) = clock.GetUnflushedLiveSeconds(playerId);
            fSec += lf;
            bSec += lb;
        }
        return (fSec, bSec);
    }

    private void RefreshLiveTimesOnCanvas()
    {
        _stintMap = _db.GetPlayerStintSummaries(_seasonId, _eventId);
        foreach (var slot in _drawable.Slots)
        {
            var (fSec, _) = GetPlayerMatchSeconds(slot.Player.Id);
            slot.FieldSeconds = fSec;
        }
        if (_drawable.SelectedPlayerId.HasValue)
        {
            var sel = _drawable.Slots.FirstOrDefault(s => s.Player.Id == _drawable.SelectedPlayerId.Value);
            if (sel != null) UpdateSelectedBarLabel(sel);
        }
        OvalCanvas.Invalidate();
    }

    private void LoadSlotsFromQuarterPlan(List<FormationQuarterSlot> plan)
    {
        _drawable.Slots.Clear();
        foreach (var s in plan)
        {
            var player = _allPlayers.FirstOrDefault(p => p.Id == s.PlayerId);
            if (player != null)
            {
                _drawable.Slots.Add(BuildSlotView(player, s.NormX, s.NormY, s.PositionLabel));
            }
        }
    }

    private void LoadSlotsForTemplate(int templateId)
    {
        var slots = _db.GetFormationSlots(templateId);
        _drawable.Slots.Clear();
        foreach (var s in slots)
        {
            var player = _allPlayers.FirstOrDefault(p => p.Id == s.PlayerId);
            if (player != null)
            {
                _drawable.Slots.Add(BuildSlotView(player, s.NormX, s.NormY, null));
            }
        }
    }

    private void PersistCurrentQuarterPlan()
    {
        var plan = _drawable.Slots.Select(s => new FormationQuarterSlot
        {
            SeasonId = _seasonId,
            EventId = _eventId,
            Quarter = _selectedQuarter,
            PlayerId = s.Player.Id,
            NormX = s.NormX,
            NormY = s.NormY,
            PositionLabel = s.CustomPosition
        }).ToList();

        _quarterPlans[_selectedQuarter] = plan;
        _db.SaveQuarterPlan(_seasonId, _eventId, _selectedQuarter, plan);
    }

    private void SyncClockWithFormation()
    {
        MatchClockService.Instance?.SyncFormationState(
            _seasonId, _eventId, _selectedQuarter, _surface, _drawable.Slots, _allPlayers);
    }

    private void RefreshBenchTray()
    {
        BenchTray.Children.Clear();
        var onFieldIds = _drawable.Slots.Select(s => s.Player.Id).ToHashSet();
        var benchPlayers = _allPlayers.Where(p => !onFieldIds.Contains(p.Id))
            .OrderBy(p => GetPlayerMatchSeconds(p.Id).FieldSec)
            .ThenBy(p => p.QuartersPlayed)
            .ThenBy(p => p.FirstName)
            .ToList();

        var noun = SportProfile.GetSurfaceNoun(_surface);
        BenchHeaderLabel.Text = benchPlayers.Count == 0
            ? $"ALL PLAYERS ON {noun.ToUpperInvariant()} ({_drawable.Slots.Count})"
            : $"BENCH ({benchPlayers.Count}) — Tap to place on {noun}  •  On {noun}: {_drawable.Slots.Count}";

        int minQ = _allPlayers.Count > 0 ? _allPlayers.Min(p => p.QuartersPlayed) : 0;
        int maxQ = _allPlayers.Count > 0 ? _allPlayers.Max(p => p.QuartersPlayed) : 0;
        int maxField = _allPlayers.Count > 0 ? _allPlayers.Max(p => GetPlayerMatchSeconds(p.Id).FieldSec) : 0;

        foreach (var p in benchPlayers)
        {
            var (fSec, bSec) = GetPlayerMatchSeconds(p.Id);
            bool dueOn = (maxField - fSec >= 120) || (maxQ > minQ && p.QuartersPlayed == minQ);
            bool rsvpOut = string.Equals(p.RsvpStatus, "Out", StringComparison.OrdinalIgnoreCase);

            var border = new Border
            {
                BackgroundColor = Color.FromArgb("#0B1120"),
                Stroke = dueOn ? Color.FromArgb("#10B981") : (rsvpOut ? Color.FromArgb("#F87171") : Color.FromArgb("#475569")),
                StrokeThickness = dueOn ? 2 : 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 10 },
                Padding = new Thickness(10, 6)
            };

            var stack = new VerticalStackLayout { Spacing = 1, HorizontalOptions = LayoutOptions.Center };
            stack.Children.Add(new Label
            {
                Text = p.ShortOvalName,
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#F8FAFC"),
                HorizontalTextAlignment = TextAlignment.Center
            });

            string timePart = (fSec > 0 || bSec > 0)
                ? $"On {SportProfile.FormatMinutes(fSec)} · B {SportProfile.FormatMinutes(bSec)}"
                : $"{p.QuartersPlayed}Q";

            string sub = dueOn ? $"▲ DUE ON · {timePart}" : (rsvpOut ? "✕ OUT" : timePart);
            stack.Children.Add(new Label
            {
                Text = sub,
                FontSize = 10,
                FontAttributes = FontAttributes.Bold,
                TextColor = dueOn ? Color.FromArgb("#10B981") : (rsvpOut ? Color.FromArgb("#F87171") : Color.FromArgb("#94A3B8")),
                HorizontalTextAlignment = TextAlignment.Center
            });

            border.Content = stack;
            var captured = p;
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => PlacePlayerOnField(captured);
            border.GestureRecognizers.Add(tap);
            BenchTray.Children.Add(border);
        }
    }

    private void PlacePlayerOnField(Player player)
    {
        if (_drawable.Slots.Any(s => s.Player.Id == player.Id)) return;

        var spot = DefaultSpots[_drawable.Slots.Count % DefaultSpots.Length];
        double nx = spot.X;
        double ny = spot.Y;
        if (_drawable.Slots.Any(s => Math.Abs(s.NormX - nx) < 0.08 && Math.Abs(s.NormY - ny) < 0.08))
        {
            nx = Math.Clamp(nx + 0.07, 0.14, 0.86);
            ny = Math.Clamp(ny + 0.06, 0.12, 0.88);
        }

        var slot = BuildSlotView(player, nx, ny, null);
        _drawable.Slots.Add(slot);
        _drawable.SelectedPlayerId = player.Id;
        ShowSelectedBar(slot);
        PersistCurrentQuarterPlan();
        SyncClockWithFormation();
        RefreshBenchTray();
        OvalCanvas.Invalidate();
    }

    private void ShowSelectedBar(OvalSlotView slot)
    {
        UpdateSelectedBarLabel(slot);
        SelectedBar.IsVisible = true;
    }

    private void UpdateSelectedBarLabel(OvalSlotView slot)
    {
        var zone = !string.IsNullOrWhiteSpace(slot.CustomPosition)
            ? slot.CustomPosition!
            : SportProfile.GetZoneLabel(_surface, slot.NormX, slot.NormY);
        var (fSec, bSec) = GetPlayerMatchSeconds(slot.Player.Id);
        SelectedPlayerLabel.Text = $"{slot.Player.ShortOvalName} · {zone} (On {SportProfile.FormatMinutes(fSec)}, B {SportProfile.FormatMinutes(bSec)})";
    }

    private void OnOvalStartInteraction(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0) return;
        var pt = e.Touches[0];
        var hit = _drawable.HitTest(pt, (float)OvalCanvas.Width, (float)OvalCanvas.Height);
        if (hit != null)
        {
            _drawable.SelectedPlayerId = hit.Player.Id;
            _drawable.DraggingPlayerId = hit.Player.Id;
            ShowSelectedBar(hit);
            OvalCanvas.Invalidate();
        }
        else
        {
            _drawable.SelectedPlayerId = null;
            _drawable.DraggingPlayerId = null;
            SelectedBar.IsVisible = false;
            OvalCanvas.Invalidate();
        }
    }

    private void OnOvalDragInteraction(object? sender, TouchEventArgs e)
    {
        if (_drawable.DraggingPlayerId == null || e.Touches.Length == 0) return;
        var slot = _drawable.Slots.FirstOrDefault(s => s.Player.Id == _drawable.DraggingPlayerId);
        if (slot == null) return;

        float w = (float)OvalCanvas.Width;
        float h = (float)OvalCanvas.Height;
        if (w <= 10 || h <= 10) return;

        var pt = e.Touches[0];
        slot.NormX = Math.Clamp(pt.X / w, 0.10, 0.90);
        slot.NormY = Math.Clamp(pt.Y / h, 0.09, 0.88);
        UpdateSelectedBarLabel(slot);
        OvalCanvas.Invalidate();
    }

    private void OnOvalEndInteraction(object? sender, TouchEventArgs e)
    {
        if (_drawable.DraggingPlayerId != null)
        {
            _drawable.DraggingPlayerId = null;
            PersistCurrentQuarterPlan();
            SyncClockWithFormation();
            OvalCanvas.Invalidate();
        }
    }

    private async void OnSetPositionLabelClicked(object sender, EventArgs e)
    {
        if (_drawable.SelectedPlayerId == null) return;
        var slot = _drawable.Slots.FirstOrDefault(s => s.Player.Id == _drawable.SelectedPlayerId);
        if (slot == null) return;

        var presets = SportProfile.GetPositionPresets(_surface).ToList();
        presets.Add("Auto (by field zone)");

        var choice = await DisplayActionSheet($"Position for {slot.Player.ShortOvalName}", "Close", null, presets.ToArray());
        if (string.IsNullOrEmpty(choice) || choice == "Close") return;

        slot.CustomPosition = choice == "Auto (by field zone)" ? null : choice;
        UpdateSelectedBarLabel(slot);
        PersistCurrentQuarterPlan();
        SyncClockWithFormation();
        OvalCanvas.Invalidate();
    }

    private void OnSendSelectedToBenchClicked(object sender, EventArgs e)
    {
        if (_drawable.SelectedPlayerId == null) return;
        _drawable.Slots.RemoveAll(s => s.Player.Id == _drawable.SelectedPlayerId);
        _drawable.SelectedPlayerId = null;
        SelectedBar.IsVisible = false;
        PersistCurrentQuarterPlan();
        SyncClockWithFormation();
        RefreshBenchTray();
        OvalCanvas.Invalidate();
    }

    private void OnDeselectClicked(object sender, EventArgs e)
    {
        _drawable.SelectedPlayerId = null;
        SelectedBar.IsVisible = false;
        OvalCanvas.Invalidate();
    }

    private void OnQuarterSelected(object sender, EventArgs e)
    {
        if (sender is not Button btn || !int.TryParse(btn.CommandParameter?.ToString(), out int q)) return;
        if (q == _selectedQuarter) return;

        // 1. Auto-save current quarter before switching
        PersistCurrentQuarterPlan();

        // 2. Switch to requested quarter
        int prevQ = _selectedQuarter;
        _selectedQuarter = q;
        _drawable.ActiveQuarter = q;
        _drawable.SelectedPlayerId = null;
        SelectedBar.IsVisible = false;

        // 3. Load saved plan for Q, or pre-populate from previous quarter if Q hasn't been set yet
        if (_quarterPlans[q].Count > 0)
        {
            LoadSlotsFromQuarterPlan(_quarterPlans[q]);
        }
        else if (_quarterPlans[prevQ].Count > 0)
        {
            LoadSlotsFromQuarterPlan(_quarterPlans[prevQ]);
            PersistCurrentQuarterPlan();
        }

        SyncClockWithFormation();
        UpdateQuarterButtons();
        RefreshBenchTray();
        OvalCanvas.Invalidate();
    }

    private void UpdateQuarterButtons()
    {
        Button[] btns = { Q1Btn, Q2Btn, Q3Btn, Q4Btn };
        for (int i = 0; i < btns.Length; i++)
        {
            int q = i + 1;
            bool active = q == _selectedQuarter;
            bool hasPlan = _quarterPlans.TryGetValue(q, out var plan) && plan.Count > 0;
            btns[i].Text = active ? $"✓ Q{q}" : (hasPlan ? $"Q{q}•" : $"Q{q}");
            btns[i].BackgroundColor = active ? Color.FromArgb("#F59E0B") : Color.FromArgb("#1E293B");
            btns[i].TextColor = active ? Color.FromArgb("#0F172A") : Color.FromArgb("#F8FAFC");
            btns[i].BorderColor = active ? Color.FromArgb("#F8FAFC") : Color.FromArgb("#475569");
            btns[i].BorderWidth = active ? 2 : 1;
        }
        LogQuarterBtn.Text = $"✓ Log Q{_selectedQuarter}";
    }

    private async void OnLogQuarterClicked(object sender, EventArgs e)
    {
        var ids = _drawable.Slots.Select(s => s.Player.Id).ToList();
        if (ids.Count == 0)
        {
            await AppDialogs.InfoAsync(this, "No Players on Field", $"Tap players on the bench to place them on the {SportProfile.GetSurfaceNoun(_surface)} first.");
            return;
        }
        _db.LogQuarterPlayed(_seasonId, _eventId, _selectedQuarter, ids);
        _quartersMap = _db.GetQuartersPlayedMap(_seasonId, _eventId);
        foreach (var p in _allPlayers)
            p.QuartersPlayed = _quartersMap.TryGetValue(p.Id, out var q) ? q : 0;
        foreach (var s in _drawable.Slots)
            s.QuartersPlayed = s.Player.QuartersPlayed;

        RefreshBenchTray();
        OvalCanvas.Invalidate();
        await AppDialogs.InfoAsync(this, "Quarter Logged", $"Logged Q{_selectedQuarter} for {ids.Count} on-field player(s). Bench players with the least game time are marked '▲ DUE ON'.");
    }

    private async void OnResetRotationsClicked(object sender, EventArgs e)
    {
        if (await DisplayAlert("Reset Game-Time", "Reset logged quarters played back to 0Q?", "Reset", "Cancel"))
        {
            _db.ResetGameRotations(_seasonId, _eventId);
            _quartersMap.Clear();
            foreach (var p in _allPlayers) p.QuartersPlayed = 0;
            foreach (var s in _drawable.Slots) s.QuartersPlayed = 0;
            RefreshBenchTray();
            OvalCanvas.Invalidate();
        }
    }

    private void OnTemplateSelected(object sender, EventArgs e)
    {
        if (_suppressTemplateSelection) return;
        int idx = TemplatePicker.SelectedIndex;
        if (idx < 0 || idx >= _templates.Count) return;

        _activeTemplate = _templates[idx];
        LoadSlotsForTemplate(_activeTemplate.Id);
        _drawable.SelectedPlayerId = null;
        SelectedBar.IsVisible = false;
        PersistCurrentQuarterPlan();
        SyncClockWithFormation();
        UpdateQuarterButtons();
        RefreshBenchTray();
        OvalCanvas.Invalidate();
    }

    private async void OnSaveTemplateClicked(object sender, EventArgs e)
    {
        if (_activeTemplate != null)
        {
            var choice = await DisplayActionSheet("Save Template", "Close", null,
                $"Overwrite '{_activeTemplate.Name}'",
                "Save as New Template");
            if (string.IsNullOrEmpty(choice) || choice == "Close") return;
            if (choice.StartsWith("Overwrite"))
            {
                var slots = _drawable.Slots.Select(s => new FormationSlot { PlayerId = s.Player.Id, NormX = s.NormX, NormY = s.NormY }).ToList();
                _db.SaveFormationTemplate(_activeTemplate, slots);
                await AppDialogs.InfoAsync(this, "Saved", $"Updated template '{_activeTemplate.Name}'.");
                return;
            }
        }

        var name = await DisplayPromptAsync("Save Formation Template", "Template name (e.g. Starting Lineup, Q1 Attack):");
        if (string.IsNullOrWhiteSpace(name)) return;

        var tmpl = new FormationTemplate { SeasonId = _seasonId, Name = name.Trim() };
        var newSlots = _drawable.Slots.Select(s => new FormationSlot { PlayerId = s.Player.Id, NormX = s.NormX, NormY = s.NormY }).ToList();
        int newId = _db.SaveFormationTemplate(tmpl, newSlots);
        ReloadTemplatesPicker(selectId: newId);
        await AppDialogs.InfoAsync(this, "Saved", $"Saved template '{tmpl.Name}'.");
    }

    private void ReloadTemplatesPicker(int? selectId = null)
    {
        _templates = _db.GetFormationTemplates(_seasonId);
        _suppressTemplateSelection = true;
        TemplatePicker.ItemsSource = _templates.Select(t => t.Name).ToList();
        var idx = selectId.HasValue ? _templates.FindIndex(t => t.Id == selectId.Value) : -1;
        if (idx >= 0)
        {
            TemplatePicker.SelectedIndex = idx;
            _activeTemplate = _templates[idx];
        }
        _suppressTemplateSelection = false;
    }

    private async void OnCoachViewClicked(object sender, EventArgs e)
    {
        PersistCurrentQuarterPlan();
        await Navigation.PushAsync(new CoachViewPage(_db, _seasonId, _seasonName, _eventId));
    }

    private async void OnMoreTemplateActionsClicked(object sender, EventArgs e)
    {
        var options = new List<string>
        {
            "Apply Current Layout to All 4 Quarters",
            "Switch Field / Court Surface",
            $"Clear All Players from Q{_selectedQuarter}"
        };
        if (_activeTemplate != null)
            options.Add("Delete Current Template");

        var choice = await DisplayActionSheet("Formation Options", "Close", null, options.ToArray());
        if (string.IsNullOrEmpty(choice) || choice == "Close") return;

        if (choice == "Apply Current Layout to All 4 Quarters")
        {
            for (int q = 1; q <= 4; q++)
            {
                var copy = _drawable.Slots.Select(s => new FormationQuarterSlot
                {
                    SeasonId = _seasonId,
                    EventId = _eventId,
                    Quarter = q,
                    PlayerId = s.Player.Id,
                    NormX = s.NormX,
                    NormY = s.NormY,
                    PositionLabel = s.CustomPosition
                }).ToList();
                _quarterPlans[q] = copy;
                _db.SaveQuarterPlan(_seasonId, _eventId, q, copy);
            }
            UpdateQuarterButtons();
            await AppDialogs.InfoAsync(this, "Applied to Q1–Q4", "Copied this layout into Q1, Q2, Q3, and Q4. You can now tweak individual quarters.");
        }
        else if (choice == "Switch Field / Court Surface")
        {
            var pick = await DisplayActionSheet("Choose Field / Court Surface", "Close", null,
                "AFL / Cricket Oval",
                "Basketball Court",
                "Netball Court",
                "Rectangular Pitch (Soccer/Rugby/Hockey)",
                "Generic Field");
            if (string.IsNullOrEmpty(pick) || pick == "Close") return;
            _surface = pick switch
            {
                "AFL / Cricket Oval" => FieldSurface.Oval,
                "Basketball Court" => FieldSurface.Basketball,
                "Netball Court" => FieldSurface.Netball,
                "Rectangular Pitch (Soccer/Rugby/Hockey)" => FieldSurface.RectanglePitch,
                _ => FieldSurface.Generic
            };
            _drawable.Surface = _surface;
            SurfaceBadgeLabel.Text = SportProfile.GetSurfaceDisplayName(_surface);
            SyncClockWithFormation();
            RefreshBenchTray();
            OvalCanvas.Invalidate();
        }
        else if (choice.StartsWith("Clear All Players"))
        {
            _drawable.Slots.Clear();
            _drawable.SelectedPlayerId = null;
            SelectedBar.IsVisible = false;
            PersistCurrentQuarterPlan();
            SyncClockWithFormation();
            UpdateQuarterButtons();
            RefreshBenchTray();
            OvalCanvas.Invalidate();
        }
        else if (choice == "Delete Current Template" && _activeTemplate != null)
        {
            if (await DisplayAlert("Delete Template", $"Delete '{_activeTemplate.Name}'?", "Delete", "Cancel"))
            {
                _db.DeleteFormationTemplate(_activeTemplate.Id);
                _activeTemplate = null;
                ReloadTemplatesPicker();
            }
        }
    }

    private async void OnShareFormationClicked(object sender, EventArgs e)
    {
        try
        {
            var onField = _drawable.Slots.Select(s => (s.Player, s.NormX, s.NormY, s.QuartersPlayed)).ToList();
            var onFieldIds = onField.Select(x => x.Player.Id).ToHashSet();
            var bench = _allPlayers.Where(p => !onFieldIds.Contains(p.Id)).ToList();
            var tmplName = _activeTemplate?.Name ?? $"Q{_selectedQuarter} Lineup";

            var artifact = ExportRenderer.RenderFormationPng(_seasonName, tmplName, onField, bench, _surface, _selectedQuarter);
            await Navigation.PushAsync(new ExportPreviewPage(artifact));
        }
        catch (Exception ex)
        {
            await AppDialogs.InfoAsync(this, "Export Error", ex.Message);
        }
    }
}
