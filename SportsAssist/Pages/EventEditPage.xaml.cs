using SportsAssist.Data;
using SportsAssist.Models;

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
        TypePicker.SelectedItem = _event.Type;
        TitleEntry.Text = _event.Title;
        DateEntry.Text = _event.Date;
        TimeEntry.Text = _event.Time;
        LocationEntry.Text = _event.Location;
        OpponentEntry.Text = _event.Opponent;
        OurScoreEntry.Text = _event.OurScore?.ToString();
        TheirScoreEntry.Text = _event.TheirScore?.ToString();
        NotesEditor.Text = _event.Notes;
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(TitleEntry.Text) || string.IsNullOrWhiteSpace(DateEntry.Text))
        {
            await DisplayAlert("Required", "Title and Date are required.", "OK");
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
        await DisplayAlert("Saved", "Event saved.", "OK");
        await Navigation.PopAsync();
    }
}
