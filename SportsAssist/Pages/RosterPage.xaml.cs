using SportsAssist.Data;
using SportsAssist.Models;

namespace SportsAssist.Pages;

public partial class RosterPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly int _seasonId;
    private readonly string _seasonName;

    public RosterPage(DatabaseService db, int seasonId, string seasonName)
    {
        InitializeComponent();
        _db = db;
        _seasonId = seasonId;
        _seasonName = seasonName;
        Title = $"Roster - {seasonName}";
        LoadPlayers();
    }

    private void LoadPlayers()
    {
        PlayersList.ItemsSource = _db.GetPlayers(_seasonId);
    }

    private async void OnAddPlayerClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new PlayerEditPage(_db, new Player { SeasonId = _seasonId }));
    }

    private async void OnEditInvoked(object sender, EventArgs e)
    {
        if (sender is SwipeItem item && item.BindingContext is Player player)
        {
            await Navigation.PushAsync(new PlayerEditPage(_db, player));
        }
    }

    private async void OnDeleteInvoked(object sender, EventArgs e)
    {
        if (sender is SwipeItem item && item.BindingContext is Player player)
        {
            bool confirm = await DisplayAlert("Delete", $"Remove {player.FullName}?", "Yes", "No");
            if (confirm)
            {
                _db.DeletePlayer(player.Id);
                LoadPlayers();
            }
        }
    }

    private async void OnExportClicked(object sender, EventArgs e)
    {
        try
        {
            var csv = _db.ExportRosterCsv(_seasonId);
            var fileName = $"Roster_{DatabaseService.SanitizeFileName(_seasonName, "Season")}.csv";
            var path = Path.Combine(FileSystem.CacheDirectory, fileName);
            await File.WriteAllTextAsync(path, csv);

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Share Roster",
                File = new ShareFile(path)
            });
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", "Could not export: " + ex.Message, "OK");
        }
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        LoadPlayers();
    }
}
