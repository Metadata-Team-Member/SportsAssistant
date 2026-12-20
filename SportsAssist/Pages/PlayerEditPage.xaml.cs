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
        EmergencyEntry.Text = _player.EmergencyContact;
        MedicalEditor.Text = _player.MedicalNotes;
        UniformEditor.Text = _player.UniformNotes;
        GoalsEntry.Text = _player.Goals.ToString();
        AssistsEntry.Text = _player.Assists.ToString();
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
        _player.EmergencyContact = EmergencyEntry.Text?.Trim();
        _player.MedicalNotes = MedicalEditor.Text?.Trim();
        _player.UniformNotes = UniformEditor.Text?.Trim();
        _player.Goals = int.TryParse(GoalsEntry.Text, out int g) ? g : 0;
        _player.Assists = int.TryParse(AssistsEntry.Text, out int a) ? a : 0;

        _db.SavePlayer(_player);
        await DisplayAlert("Saved", "Player saved.", "OK");
        await Navigation.PopAsync();
    }
}
