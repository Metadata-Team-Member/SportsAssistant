using SportsAssist.Data;
using SportsAssist.Models;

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
        Title = $"Events - {seasonName}";
        LoadEvents();
    }

    private void LoadEvents() => EventsList.ItemsSource = _db.GetEvents(_seasonId);

    private async void OnAddEventClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new EventEditPage(_db, new GameEvent { SeasonId = _seasonId }));
    }

    private async void OnEditInvoked(object sender, EventArgs e)
    {
        if (sender is SwipeItem item && item.BindingContext is GameEvent ev)
            await Navigation.PushAsync(new EventEditPage(_db, ev));
    }

    private async void OnAttendanceInvoked(object sender, EventArgs e)
    {
        if (sender is SwipeItem item && item.BindingContext is GameEvent ev)
            await Navigation.PushAsync(new AttendancePage(_db, ev));
    }

    private async void OnDeleteInvoked(object sender, EventArgs e)
    {
        if (sender is SwipeItem item && item.BindingContext is GameEvent ev)
        {
            if (await DisplayAlert("Delete", $"Delete {ev.Title}?", "Yes", "No"))
            {
                _db.DeleteEvent(ev.Id);
                LoadEvents();
            }
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadEvents();
    }
}
