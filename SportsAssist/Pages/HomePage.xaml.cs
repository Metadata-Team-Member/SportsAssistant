using SportsAssist.Data;

namespace SportsAssist.Pages;

public partial class HomePage : ContentPage
{
    private readonly DatabaseService _db;

    public HomePage(DatabaseService db)
    {
        InitializeComponent();
        _db = db;
        LoadStatus();
    }

    private void LoadStatus()
    {
        var seasons = _db.GetSeasons();
        StatusLabel.Text = seasons.Count == 0 
            ? "No seasons yet. Create one to start tracking." 
            : $"{seasons.Count} season(s) available. Latest: {seasons.First().Name}";
    }

    private async void OnSeasonsClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new SeasonsPage(_db));
    }

    private async void OnRosterClicked(object sender, EventArgs e)
    {
        var seasons = _db.GetSeasons();
        if (seasons.Count == 0)
        {
            await DisplayAlert("No Seasons", "Please create a season first.", "OK");
            return;
        }
        // For now go to first season; later add picker
        await Navigation.PushAsync(new RosterPage(_db, seasons.First().Id, seasons.First().Name));
    }
}
