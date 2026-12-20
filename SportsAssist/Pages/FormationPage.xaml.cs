using SportsAssist.Controls;
using SportsAssist.Data;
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

    private List<Player> _allPlayers = new();
    private List<FormationTemplate> _templates = new();
    private FormationTemplate? _activeTemplate;
    private Dictionary<int, int> _quartersMap = new();
    private Dictionary<int, string> _rsvpMap = new();
    private int _selectedQuarter = 1;
    private bool _suppressTemplateSelection;

    // Default smart spawn spots on the oval
    private static readonly (double X, double Y)[] DefaultSpots =
    {
        (0.50, 0.22), (0.30, 0.28), (0.70, 0.28),
        (0.24, 0.48), (0.50, 0.48), (0.76, 0.48),
        (0.30, 0.68), (0.70, 0.68), (0.50, 0.78),
        (0.50, 0.36), (0.36, 0.58), (0.64, 0.58)
    };

    public FormationPage(DatabaseService db, int seasonId, string seasonName, int eventId = 0)
    {
        InitializeComponent();
        _db = db;
        _seasonId = seasonId;
        _seasonName = seasonName;
        _eventId = eventId;
        Title = $"Oval — {seasonName}";
        OvalCanvas.Drawable = _drawable;

        LoadData();
    }

    private void LoadData()
    {
        _allPlayers = _db.GetPlayers(_seasonId);
        _quartersMap = _db.GetQuartersPlayedMap(_seasonId, _eventId);
        _rsvpMap = _eventId > 0 ? _db.GetRsvpMapForEvent(_eventId) : new Dictionary<int, string>();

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
            LoadSlotsForTemplate(_activeTemplate.Id);
        }
        else
        {
            _activeTemplate = null;
            _drawable.Slots.Clear();
            // Auto-place first few players so the oval looks immediately alive if squad exists
            for (int i = 0; i < Math.Min(_allPlayers.Count, 7); i++)
            {
                var spot = DefaultSpots[i % DefaultSpots.Length];
                _drawable.Slots.Add(new OvalSlotView
                {
                    Player = _allPlayers[i],
                    NormX = spot.X,
                    NormY = spot.Y,
                    QuartersPlayed = _allPlayers[i].QuartersPlayed
                });
            }
        }
        _suppressTemplateSelection = false;

        UpdateQuarterButtons();
        RefreshBenchTray();
        OvalCanvas.Invalidate();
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
                _drawable.Slots.Add(new OvalSlotView
                {
                    Player = player,
                    NormX = s.NormX,
                    NormY = s.NormY,
                    QuartersPlayed = player.QuartersPlayed
                });
            }
        }
    }

    private void RefreshBenchTray()
    {
        BenchTray.Children.Clear();
        var onFieldIds = _drawable.Slots.Select(s => s.Player.Id).ToHashSet();
        var benchPlayers = _allPlayers.Where(p => !onFieldIds.Contains(p.Id))
            .OrderBy(p => p.QuartersPlayed)
            .ThenByDescending(p => p.RsvpStatus == "In")
            .ThenBy(p => p.FirstName)
            .ToList();

        BenchHeaderLabel.Text = $"BENCH ({benchPlayers.Count}) • ON OVAL ({_drawable.Slots.Count}) — Tap bench player to add";

        if (benchPlayers.Count == 0)
        {
            BenchTray.Children.Add(new Label
            {
                Text = _allPlayers.Count == 0 ? "Add players in Team Roster first." : "All players are on the oval!",
                FontSize = 12,
                TextColor = Color.FromArgb("#94A3B8"),
                Padding = new Thickness(4, 8)
            });
            return;
        }

        int minQuarters = _allPlayers.Count > 0 ? _allPlayers.Min(p => p.QuartersPlayed) : 0;
        bool anyQuartersLogged = _allPlayers.Any(p => p.QuartersPlayed > 0);

        foreach (var p in benchPlayers)
        {
            bool dueOn = anyQuartersLogged && p.QuartersPlayed == minQuarters;
            var badge = dueOn ? "DUE ON" : (p.RsvpStatus == "In" ? "IN" : "");
            var chipText = $"{p.ShortOvalName} ({p.QuartersPlayed}Q)" + (string.IsNullOrEmpty(badge) ? "" : $" • {badge}");

            var btn = new Button
            {
                Text = chipText,
                FontSize = 12,
                HeightRequest = 38,
                Padding = new Thickness(12, 0),
                CornerRadius = 18,
                BackgroundColor = dueOn ? Color.FromArgb("#F59E0B") : Color.FromArgb("#263347"),
                TextColor = dueOn ? Color.FromArgb("#0F172A") : Color.FromArgb("#F8FAFC"),
                BorderColor = dueOn ? Color.FromArgb("#F59E0B") : Color.FromArgb("#475569"),
                BorderWidth = 1
            };
            var captured = p;
            btn.Clicked += (_, _) => PlacePlayerOnOval(captured);
            BenchTray.Children.Add(btn);
        }
    }

    private void PlacePlayerOnOval(Player p)
    {
        if (_drawable.Slots.Any(s => s.Player.Id == p.Id)) return;
        var spot = DefaultSpots[_drawable.Slots.Count % DefaultSpots.Length];
        // Slight offset if spot is occupied
        double x = spot.X;
        double y = spot.Y;
        if (_drawable.Slots.Any(s => Math.Abs(s.NormX - x) < 0.06 && Math.Abs(s.NormY - y) < 0.06))
        {
            x = Math.Clamp(x + 0.08, 0.12, 0.88);
            y = Math.Clamp(y + 0.06, 0.12, 0.88);
        }

        _drawable.Slots.Add(new OvalSlotView
        {
            Player = p,
            NormX = x,
            NormY = y,
            QuartersPlayed = p.QuartersPlayed
        });
        RefreshBenchTray();
        OvalCanvas.Invalidate();
    }

    // --- 60fps Canvas Drag & Drop ---
    private void OnOvalStartInteraction(object sender, TouchEventArgs e)
    {
        if (e.Touches.Length == 0) return;
        var pt = e.Touches[0];
        var hit = _drawable.HitTest(pt, (float)OvalCanvas.Width, (float)OvalCanvas.Height);
        if (hit != null)
        {
            _drawable.DraggingPlayerId = hit.Player.Id;
            _drawable.SelectedPlayerId = hit.Player.Id;
            SelectedPlayerLabel.Text = $"{hit.Player.FullName} ({hit.QuartersPlayed}Q played)";
            SelectedBar.IsVisible = true;
            OvalCanvas.Invalidate();
        }
        else
        {
            _drawable.DraggingPlayerId = null;
            _drawable.SelectedPlayerId = null;
            SelectedBar.IsVisible = false;
            OvalCanvas.Invalidate();
        }
    }

    private void OnOvalDragInteraction(object sender, TouchEventArgs e)
    {
        if (_drawable.DraggingPlayerId == null || e.Touches.Length == 0) return;
        if (OvalCanvas.Width <= 10 || OvalCanvas.Height <= 10) return;

        var slot = _drawable.Slots.FirstOrDefault(s => s.Player.Id == _drawable.DraggingPlayerId);
        if (slot == null) return;

        var pt = e.Touches[0];
        slot.NormX = Math.Clamp(pt.X / OvalCanvas.Width, 0.07, 0.93);
        slot.NormY = Math.Clamp(pt.Y / OvalCanvas.Height, 0.07, 0.93);
        OvalCanvas.Invalidate();
    }

    private void OnOvalEndInteraction(object sender, TouchEventArgs e)
    {
        _drawable.DraggingPlayerId = null;
        OvalCanvas.Invalidate();
    }

    private void OnSendSelectedToBenchClicked(object sender, EventArgs e)
    {
        if (_drawable.SelectedPlayerId == null) return;
        _drawable.Slots.RemoveAll(s => s.Player.Id == _drawable.SelectedPlayerId);
        _drawable.SelectedPlayerId = null;
        SelectedBar.IsVisible = false;
        RefreshBenchTray();
        OvalCanvas.Invalidate();
    }

    private void OnDeselectClicked(object sender, EventArgs e)
    {
        _drawable.SelectedPlayerId = null;
        SelectedBar.IsVisible = false;
        OvalCanvas.Invalidate();
    }

    // --- Quarter & Fair Game-Time ---
    private void UpdateQuarterButtons()
    {
        var btns = new[] { (1, Q1Btn), (2, Q2Btn), (3, Q3Btn), (4, Q4Btn) };
        foreach (var (q, b) in btns)
        {
            bool active = q == _selectedQuarter;
            b.BackgroundColor = active ? Color.FromArgb("#F59E0B") : Color.FromArgb("#263347");
            b.TextColor = active ? Color.FromArgb("#0F172A") : Color.FromArgb("#F8FAFC");
        }
        LogQuarterBtn.Text = $"✓ Log Q{_selectedQuarter} Played";
    }

    private void OnQuarterSelected(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string s && int.TryParse(s, out int q))
        {
            _selectedQuarter = q;
            UpdateQuarterButtons();
        }
    }

    private async void OnLogQuarterClicked(object sender, EventArgs e)
    {
        if (_drawable.Slots.Count == 0)
        {
            await DisplayAlert("Empty Oval", "Place players on the oval first.", "OK");
            return;
        }

        var ids = _drawable.Slots.Select(s => s.Player.Id).ToList();
        _db.LogQuarterPlayed(_seasonId, _eventId, _selectedQuarter, ids);
        _quartersMap = _db.GetQuartersPlayedMap(_seasonId, _eventId);

        foreach (var p in _allPlayers)
            p.QuartersPlayed = _quartersMap.TryGetValue(p.Id, out var q) ? q : 0;
        foreach (var slot in _drawable.Slots)
            slot.QuartersPlayed = slot.Player.QuartersPlayed;

        RefreshBenchTray();
        OvalCanvas.Invalidate();
        await DisplayAlert("Quarter Logged", $"Logged Q{_selectedQuarter} for {ids.Count} on-field player(s). Bench players with the fewest quarters are now highlighted 'DUE ON'.", "OK");
    }

    private async void OnResetRotationsClicked(object sender, EventArgs e)
    {
        if (await DisplayAlert("Reset Game-Time", "Reset logged quarters played back to 0Q?", "Reset", "Cancel"))
        {
            _db.ResetGameRotations(_seasonId, _eventId);
            foreach (var p in _allPlayers) p.QuartersPlayed = 0;
            foreach (var s in _drawable.Slots) s.QuartersPlayed = 0;
            RefreshBenchTray();
            OvalCanvas.Invalidate();
        }
    }

    // --- Templates ---
    private void OnTemplateSelected(object sender, EventArgs e)
    {
        if (_suppressTemplateSelection) return;
        int idx = TemplatePicker.SelectedIndex;
        if (idx >= 0 && idx < _templates.Count)
        {
            _activeTemplate = _templates[idx];
            LoadSlotsForTemplate(_activeTemplate.Id);
            _drawable.SelectedPlayerId = null;
            SelectedBar.IsVisible = false;
            RefreshBenchTray();
            OvalCanvas.Invalidate();
        }
    }

    private async void OnSaveTemplateClicked(object sender, EventArgs e)
    {
        string name;
        if (_activeTemplate != null)
        {
            var choice = await DisplayActionSheet($"Save Template", "Cancel", null,
                $"Update '{_activeTemplate.Name}'", "Save as New Template");
            if (string.IsNullOrEmpty(choice) || choice == "Cancel") return;
            if (choice.StartsWith("Update"))
            {
                SaveCurrentSlots(_activeTemplate);
                await DisplayAlert("Saved", $"Updated '{_activeTemplate.Name}'.", "OK");
                return;
            }
        }

        name = await DisplayPromptAsync("New Formation Template", "Template name (e.g. Starting Lineup, Attacking, Wet Weather):") ?? "";
        if (string.IsNullOrWhiteSpace(name)) return;

        var tmpl = new FormationTemplate { SeasonId = _seasonId, Name = name.Trim() };
        SaveCurrentSlots(tmpl);
        ReloadTemplatePicker(tmpl.Id);
        await DisplayAlert("Saved", $"Saved template '{tmpl.Name}'.", "OK");
    }

    private void SaveCurrentSlots(FormationTemplate tmpl)
    {
        var slots = _drawable.Slots.Select(s => new FormationSlot
        {
            PlayerId = s.Player.Id,
            NormX = s.NormX,
            NormY = s.NormY
        }).ToList();
        tmpl.Id = _db.SaveFormationTemplate(tmpl, slots);
        _activeTemplate = tmpl;
    }

    private void ReloadTemplatePicker(int selectId)
    {
        _templates = _db.GetFormationTemplates(_seasonId);
        _suppressTemplateSelection = true;
        TemplatePicker.ItemsSource = _templates.Select(t => t.Name).ToList();
        var idx = _templates.FindIndex(t => t.Id == selectId);
        if (idx >= 0)
        {
            TemplatePicker.SelectedIndex = idx;
            _activeTemplate = _templates[idx];
        }
        _suppressTemplateSelection = false;
    }

    private async void OnMoreTemplateActionsClicked(object sender, EventArgs e)
    {
        var choice = await DisplayActionSheet("Formation Options", "Cancel", null,
            "Clear All Players from Oval",
            "Delete Current Template");
        if (choice == "Clear All Players from Oval")
        {
            _drawable.Slots.Clear();
            _drawable.SelectedPlayerId = null;
            SelectedBar.IsVisible = false;
            RefreshBenchTray();
            OvalCanvas.Invalidate();
        }
        else if (choice == "Delete Current Template" && _activeTemplate != null)
        {
            if (await DisplayAlert("Delete Template", $"Delete '{_activeTemplate.Name}'?", "Delete", "Cancel"))
            {
                _db.DeleteFormationTemplate(_activeTemplate.Id);
                _activeTemplate = null;
                LoadData();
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
            var tmplName = _activeTemplate?.Name ?? "Starting Formation";

            var artifact = ExportRenderer.RenderFormationPng(_seasonName, tmplName, onField, bench);
            await Navigation.PushAsync(new ExportPreviewPage(artifact));
        }
        catch (Exception ex)
        {
            await DisplayAlert("Export Error", ex.Message, "OK");
        }
    }
}
