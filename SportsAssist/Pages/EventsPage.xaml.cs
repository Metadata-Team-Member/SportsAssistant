using SportsAssist.Data;
using SportsAssist.Models;
using SportsAssist.Services;
using System.Globalization;

using SportsAssist.Helpers;

namespace SportsAssist.Pages;

public partial class EventsPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly int _seasonId;
    private readonly string _seasonName;

    public EventsPage(DatabaseService db, int seasonId, string seasonName)
    {
        InitializeComponent();
        _db = db;
        _seasonId = seasonId;
        _seasonName = seasonName;
        Title = $"Events — {seasonName}";
        LoadEvents();
    }

    private void LoadEvents() => EventsList.ItemsSource = _db.GetEvents(_seasonId);

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadEvents();
    }

    private async void OnAddEventClicked(object sender, EventArgs e)
        => await Navigation.PushAsync(new EventEditPage(_db, new GameEvent { SeasonId = _seasonId, Date = DateTime.Today.ToString("yyyy-MM-dd") }));

    private async void OnEditClicked(object sender, EventArgs e)
    {
        if (sender is Button b && b.BindingContext is GameEvent ev)
            await Navigation.PushAsync(new EventEditPage(_db, ev));
    }

    private async void OnAttendanceClicked(object sender, EventArgs e)
    {
        if (sender is Button b && b.BindingContext is GameEvent ev)
            await Navigation.PushAsync(new AttendancePage(_db, ev));
    }

    private async void OnDutiesClicked(object sender, EventArgs e)
    {
        if (sender is Button b && b.BindingContext is GameEvent ev)
            await Navigation.PushAsync(new DutiesPage(_db, ev));
    }

    private async void OnMatchDayClicked(object sender, EventArgs e)
    {
        if (sender is Button b && b.BindingContext is GameEvent ev)
            await Navigation.PushAsync(new MatchDayPage(_db, ev, _seasonName));
    }

    private async void OnDirectionsClicked(object sender, EventArgs e)
    {
        if (sender is not Button b || b.BindingContext is not GameEvent ev || !ev.HasCoordinates) return;
        try
        {
            var lat = ev.Latitude!.Value.ToString("0.000000", CultureInfo.InvariantCulture);
            var lon = ev.Longitude!.Value.ToString("0.000000", CultureInfo.InvariantCulture);
            var label = Uri.EscapeDataString(string.IsNullOrWhiteSpace(ev.Location) ? ev.Title : ev.Location);
            var geoUri = $"geo:{lat},{lon}?q={lat},{lon}({label})";
            if (!await Launcher.Default.TryOpenAsync(new Uri(geoUri)))
            {
                var osmUrl = $"https://www.openstreetmap.org/?mlat={lat}&mlon={lon}#map=16/{lat}/{lon}";
                await Launcher.Default.OpenAsync(new Uri(osmUrl));
            }
        }
        catch (Exception ex)
        {
            await AppDialogs.InfoAsync(this, "Map Error", ex.Message);
        }
    }

    private async void OnShareMapClicked(object sender, EventArgs e)
    {
        if (sender is not Button b || b.BindingContext is not GameEvent ev || !ev.HasCoordinates) return;
        var lat = ev.Latitude!.Value.ToString("0.000000", CultureInfo.InvariantCulture);
        var lon = ev.Longitude!.Value.ToString("0.000000", CultureInfo.InvariantCulture);
        var url = $"https://www.openstreetmap.org/?mlat={lat}&mlon={lon}#map=16/{lat}/{lon}";
        var locName = string.IsNullOrWhiteSpace(ev.Location) ? ev.Title : ev.Location;
        var text = $"{ev.Title} ({ev.DateTimeDisplay})\nGround: {locName}\nMap: {url}";
        var artifact = ExportRenderer.CreateTextArtifact($"Ground Pin — {locName}", "MAP LINK", $"Ground_{DatabaseService.SanitizeFileName(locName)}.txt", text);
        await Navigation.PushAsync(new ExportPreviewPage(artifact));
    }

    private async void OnParentUpdateClicked(object sender, EventArgs e)
    {
        if (sender is not Button b || b.BindingContext is not GameEvent ev) return;
        var allEvents = _db.GetEvents(_seasonId).OrderBy(x => x.Date).ThenBy(x => x.Time).ToList();
        var nextEv = allEvents.FirstOrDefault(x => x.Id != ev.Id && string.Compare(x.Date, ev.Date, StringComparison.Ordinal) >= 0);
        var nextDuties = nextEv != null ? _db.GetEventDuties(nextEv.Id) : new List<EventDuty>();
        var text = ExportRenderer.BuildParentUpdateText(ev, nextEv, nextDuties);
        var fileName = $"ParentUpdate_{DatabaseService.SanitizeFileName(ev.Title)}.txt";
        var artifact = ExportRenderer.CreateTextArtifact($"Parent Update — {ev.Title}", "CHAT UPDATE", fileName, text);
        await Navigation.PushAsync(new ExportPreviewPage(artifact));
    }

    private async void OnDeleteClicked(object sender, EventArgs e)
    {
        if (sender is Button b && b.BindingContext is GameEvent ev)
        {
            if (await DisplayAlert("Delete Event", $"Delete '{ev.Title}'?", "Delete", "Cancel"))
            {
                _db.DeleteEvent(ev.Id);
                LoadEvents();
            }
        }
    }
}
