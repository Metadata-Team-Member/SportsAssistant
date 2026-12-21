using SportsAssist.Data;
using SportsAssist.Models;

using SportsAssist.Helpers;

namespace SportsAssist.Pages;

public partial class EventEditPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly GameEvent _event;

    public EventEditPage(DatabaseService db, GameEvent ev)
    {
        InitializeComponent();
        _db = db;
        _event = ev;
        Title = ev.Id == 0 ? "Add Event" : "Edit Event";
        Load();
    }

    private void Load()
    {
        TypePicker.SelectedItem = string.IsNullOrWhiteSpace(_event.Type) ? "Game" : _event.Type;
        TitleEntry.Text = _event.Title;
        DateEntry.Text = _event.Date;
        TimeEntry.Text = _event.Time;
        LocationEntry.Text = _event.Location;
        OpponentEntry.Text = _event.Opponent;
        OurScoreEntry.Text = _event.OurScore?.ToString();
        TheirScoreEntry.Text = _event.TheirScore?.ToString();
        NotesEditor.Text = _event.Notes;

        UpdateCoordsDisplay();
        LoadSavedGrounds();
    }

    private void UpdateCoordsDisplay()
    {
        if (_event.Latitude.HasValue && _event.Longitude.HasValue)
        {
            CoordsLabel.Text = $"📍 Pinned: {_event.Latitude.Value:0.00000}, {_event.Longitude.Value:0.00000}";
            CoordsLabel.IsVisible = true;
            ClearPinBtn.IsVisible = true;
        }
        else
        {
            CoordsLabel.IsVisible = false;
            ClearPinBtn.IsVisible = false;
        }
    }

    private void LoadSavedGrounds()
    {
        SavedGroundsBar.Children.Clear();
        var grounds = _db.GetGrounds();
        SavedGroundsHeader.IsVisible = grounds.Count > 0;
        foreach (var g in grounds)
        {
            var btn = new Button
            {
                Text = $"📍 {g.Name}",
                FontSize = 12,
                HeightRequest = 34,
                Padding = new Thickness(12, 0),
                CornerRadius = 16,
                BackgroundColor = Color.FromArgb("#263347"),
                TextColor = Color.FromArgb("#F8FAFC"),
                BorderColor = Color.FromArgb("#38BDF8"),
                BorderWidth = 1
            };
            var captured = g;
            btn.Clicked += (_, _) =>
            {
                LocationEntry.Text = captured.Name;
                _event.Latitude = captured.Latitude;
                _event.Longitude = captured.Longitude;
                UpdateCoordsDisplay();
            };
            SavedGroundsBar.Children.Add(btn);
        }
    }

    private async void OnPickMapClicked(object sender, EventArgs e)
    {
        var picker = new MapPickerPage(_db, LocationEntry.Text, _event.Latitude, _event.Longitude);
        picker.GroundSelected += (_, picked) =>
        {
            LocationEntry.Text = picked.Name;
            _event.Latitude = picked.Latitude;
            _event.Longitude = picked.Longitude;
            UpdateCoordsDisplay();
            LoadSavedGrounds();
        };
        await Navigation.PushAsync(picker);
    }

    private void OnClearPinClicked(object sender, EventArgs e)
    {
        _event.Latitude = null;
        _event.Longitude = null;
        UpdateCoordsDisplay();
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleEntry.Text) || string.IsNullOrWhiteSpace(DateEntry.Text))
        {
            await AppDialogs.InfoAsync(this, "Required", "Title and Date are required.");
            return;
        }

        _event.Type = TypePicker.SelectedItem?.ToString() ?? "Game";
        _event.Title = TitleEntry.Text.Trim();
        _event.Date = DateEntry.Text.Trim();
        _event.Time = TimeEntry.Text?.Trim();
        _event.Location = LocationEntry.Text?.Trim();
        _event.Opponent = OpponentEntry.Text?.Trim();
        _event.OurScore = int.TryParse(OurScoreEntry.Text, out int os) ? os : null;
        _event.TheirScore = int.TryParse(TheirScoreEntry.Text, out int ts) ? ts : null;
        _event.Notes = NotesEditor.Text?.Trim();

        _db.SaveEvent(_event);
        await Navigation.PopAsync();
    }
}
