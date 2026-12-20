using SportsAssist.Data;
using SportsAssist.Models;

namespace SportsAssist.Pages;

public partial class PlayerEditPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly Player _player;

    public PlayerEditPage(DatabaseService db, Player player)
    {
        InitializeComponent();
        _db = db;
        _player = player;
        Title = player.Id == 0 ? "Add Player" : "Edit Player";
        LoadPlayer();
    }

    private void LoadPlayer()
    {
        FirstNameEntry.Text = _player.FirstName;
        LastNameEntry.Text = _player.LastName;
        JerseyEntry.Text = _player.JerseyNumber;
        PositionEntry.Text = _player.Position;
        DobEntry.Text = _player.DateOfBirth;
        ParentNameEntry.Text = _player.ParentName;
        ParentEmailEntry.Text = _player.ParentEmail;
        ParentPhoneEntry.Text = _player.ParentPhone;
        MedicalEditor.Text = _player.MedicalNotes;
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(FirstNameEntry.Text))
        {
            await DisplayAlert("Required", "First name is required.", "OK");
            return;
        }

        _player.FirstName = FirstNameEntry.Text.Trim();
        _player.LastName = LastNameEntry.Text?.Trim();
        _player.JerseyNumber = JerseyEntry.Text?.Trim();
        _player.Position = PositionEntry.Text?.Trim();
        _player.DateOfBirth = DobEntry.Text?.Trim();
        _player.ParentName = ParentNameEntry.Text?.Trim();
        _player.ParentEmail = ParentEmailEntry.Text?.Trim();
        _player.ParentPhone = ParentPhoneEntry.Text?.Trim();
        _player.MedicalNotes = MedicalEditor.Text?.Trim();

        _db.SavePlayer(_player);
        await DisplayAlert("Saved", "Player saved successfully.", "OK");
        await Navigation.PopAsync();
    }
}
