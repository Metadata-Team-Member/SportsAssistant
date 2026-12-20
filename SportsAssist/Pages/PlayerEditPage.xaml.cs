using SportsAssist.Data;
using SportsAssist.Models;

namespace SportsAssist.Pages;

public partial class PlayerEditPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly Player _player;
    private int _games, _goals, _assists, _tackles, _mvp;

    public PlayerEditPage(DatabaseService db, Player player)
    {
        InitializeComponent();
        _db = db;
        _player = player;
        Title = player.Id == 0 ? "New Player Card" : $"Edit — {player.FullName}";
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

        SilhouettePicker.SelectedItem = string.IsNullOrWhiteSpace(_player.SilhouetteType) ? "Neutral" : _player.SilhouetteType;
        ThemePicker.SelectedItem = string.IsNullOrWhiteSpace(_player.CardTheme) ? "Gold" : _player.CardTheme;

        _games = _player.GamesPlayed;
        _goals = _player.Goals;
        _assists = _player.Assists;
        _tackles = _player.Tackles;
        _mvp = _player.MvpStars;
        RefreshStatLabels();
        RefreshPortraitPreview();
    }

    private void RefreshStatLabels()
    {
        GamesValLabel.Text = _games.ToString();
        GoalsValLabel.Text = _goals.ToString();
        AssistsValLabel.Text = _assists.ToString();
        TacklesValLabel.Text = _tackles.ToString();
        MvpValLabel.Text = _mvp.ToString();
    }

    private void RefreshPortraitPreview()
    {
        _player.SilhouetteType = SilhouettePicker.SelectedItem?.ToString() ?? "Neutral";
        PortraitPreview.Source = _player.PortraitImageSource;
    }

    private void OnAppearanceChanged(object sender, EventArgs e) => RefreshPortraitPreview();

    private void OnStatStepClicked(object sender, EventArgs e)
    {
        if (sender is not Button btn || btn.CommandParameter is not string param) return;
        var parts = param.Split(':');
        if (parts.Length != 2 || !int.TryParse(parts[1], out int delta)) return;

        switch (parts[0])
        {
            case "Games": _games = Math.Max(0, _games + delta); break;
            case "Goals": _goals = Math.Max(0, _goals + delta); break;
            case "Assists": _assists = Math.Max(0, _assists + delta); break;
            case "Tackles": _tackles = Math.Max(0, _tackles + delta); break;
            case "Mvp": _mvp = Math.Max(0, _mvp + delta); break;
        }
        RefreshStatLabels();
    }

    private async void OnUploadPhotoClicked(object sender, EventArgs e)
    {
        try
        {
            var photo = await MediaPicker.Default.PickPhotoAsync(new MediaPickerOptions
            {
                Title = "Select Player Photo"
            });
            if (photo == null) return;

            var photosDir = Path.Combine(FileSystem.AppDataDirectory, "photos");
            Directory.CreateDirectory(photosDir);
            var ext = Path.GetExtension(photo.FileName);
            if (string.IsNullOrWhiteSpace(ext)) ext = ".jpg";
            var destPath = Path.Combine(photosDir, $"player_{Guid.NewGuid():N}{ext}");

            await using var src = await photo.OpenReadAsync();
            await using var dst = File.Create(destPath);
            await src.CopyToAsync(dst);

            _player.PhotoPath = destPath;
            RefreshPortraitPreview();
        }
        catch (Exception ex)
        {
            await DisplayAlert("Photo Error", ex.Message, "OK");
        }
    }

    private void OnRemovePhotoClicked(object sender, EventArgs e)
    {
        _player.PhotoPath = null;
        RefreshPortraitPreview();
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
        _player.SilhouetteType = SilhouettePicker.SelectedItem?.ToString() ?? "Neutral";
        _player.CardTheme = ThemePicker.SelectedItem?.ToString() ?? "Gold";
        _player.GamesPlayed = _games;
        _player.Goals = _goals;
        _player.Assists = _assists;
        _player.Tackles = _tackles;
        _player.MvpStars = _mvp;

        _db.SavePlayer(_player);
        await Navigation.PopAsync();
    }
}
