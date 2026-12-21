using SportsAssist.Data;
using SportsAssist.Helpers;
using SportsAssist.Models;
using SportsAssist.Services;

namespace SportsAssist.Pages;

public partial class PlayerEditPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly Player _player;
    private readonly int _seasonId;
    private readonly string _sportName;
    private int _games, _goals, _assists, _tackles, _mvp;

    public PlayerEditPage(DatabaseService db, Player player)
    {
        InitializeComponent();
        _db = db;
        _player = player;
        _seasonId = player.SeasonId;
        _sportName = _db.GetSeasonById(player.SeasonId)?.SportName ?? "";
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
        LoadPlayingTimeAndAccolades();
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
            await AppDialogs.InfoAsync(this, "Photo Error", ex.Message);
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
            await AppDialogs.InfoAsync(this, "Required", "First name is required.");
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

    private void LoadPlayingTimeAndAccolades()
    {
        if (_player.Id <= 0)
        {
            PlayingTimeTotalsLabel.Text = "Save this player card first to track playing time and accolades.";
            PlayingTimePositionsLabel.Text = "Tip: Enter their name and tap Save, or tap + Add to save & record an accolade.";
            AccoladesContainer.Children.Clear();
            return;
        }

        var stints = _db.GetPlayerStintSummaries(_seasonId, 0);
        if (stints.TryGetValue(_player.Id, out var sum))
        {
            PlayingTimeTotalsLabel.Text = $"Field: {sum.FieldMinutesDisplay}  •  Bench: {sum.BenchMinutesDisplay}";
            PlayingTimePositionsLabel.Text = $"Positions: {sum.PositionBreakdownText}";
        }
        else
        {
            PlayingTimeTotalsLabel.Text = "Field: 0m  •  Bench: 0m";
            PlayingTimePositionsLabel.Text = "Positions: Start the Match-Day timer with players on the field to track automatically.";
        }

        var accolades = _db.GetPlayerAccolades(_seasonId, _player.Id);
        AccoladesContainer.Children.Clear();
        AccoladesHintLabel.IsVisible = accolades.Count == 0;

        foreach (var acc in accolades)
        {
            var card = new Border
            {
                BackgroundColor = Color.FromArgb("#0B1120"),
                Stroke = Color.FromArgb("#475569"),
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
                Padding = new Thickness(10, 8)
            };
            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                ColumnSpacing = 8
            };
            var textStack = new VerticalStackLayout { Spacing = 2, VerticalOptions = LayoutOptions.Center };
            textStack.Children.Add(new Label
            {
                Text = $"🏅 {acc.Category}",
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#F59E0B")
            });
            textStack.Children.Add(new Label
            {
                Text = acc.DisplaySubtitle,
                FontSize = 11,
                TextColor = Color.FromArgb("#CBD5E1")
            });
            grid.Add(textStack, 0, 0);

            var delBtn = new Button
            {
                Text = "✕",
                BackgroundColor = Color.FromArgb("#1E293B"),
                TextColor = Color.FromArgb("#F87171"),
                BorderColor = Color.FromArgb("#475569"),
                BorderWidth = 1,
                WidthRequest = 34,
                HeightRequest = 34,
                Padding = 0,
                FontSize = 12
            };
            var accId = acc.Id;
            delBtn.Clicked += async (_, _) =>
            {
                if (await DisplayAlert("Remove Accolade", $"Remove '{acc.Category}'?", "Remove", "Cancel"))
                {
                    _db.DeletePlayerAccolade(accId);
                    LoadPlayingTimeAndAccolades();
                }
            };
            grid.Add(delBtn, 1, 0);

            card.Content = grid;
            AccoladesContainer.Children.Add(card);
        }
    }

    private async void OnAddAccoladeClicked(object sender, EventArgs e)
    {
        if (_player.Id <= 0)
        {
            if (string.IsNullOrWhiteSpace(FirstNameEntry.Text))
            {
                await AppDialogs.InfoAsync(this, "Player Name Required", "Enter the player's first name first before adding an accolade.");
                return;
            }
            // Auto-save new player so we have an Id
            _player.FirstName = FirstNameEntry.Text.Trim();
            _player.LastName = LastNameEntry.Text?.Trim();
            _db.SavePlayer(_player);
            var saved = _db.GetPlayers(_seasonId).OrderByDescending(p => p.Id).FirstOrDefault(p => p.FirstName == _player.FirstName);
            if (saved != null) _player.Id = saved.Id;
        }

        var presets = SportProfile.GetAccoladePresets(_sportName).ToList();
        presets.Add("Custom Accolade...");

        var chosen = await DisplayActionSheet($"Add Accolade ({(string.IsNullOrWhiteSpace(_sportName) ? "Sport" : _sportName)})", "Close", null, presets.ToArray());
        if (string.IsNullOrEmpty(chosen) || chosen == "Close") return;

        string category = chosen;
        if (chosen == "Custom Accolade...")
        {
            var custom = await DisplayPromptAsync("Custom Accolade", "Accolade title (e.g. Best Sport, Longest Goal):");
            if (string.IsNullOrWhiteSpace(custom)) return;
            category = custom.Trim();
        }

        var note = await DisplayPromptAsync(category, "Optional short note (e.g. 'Screamer mark in Q3 vs Tigers!' or leave blank):", "Save", "Skip");

        _db.AddPlayerAccolade(new PlayerAccolade
        {
            SeasonId = _seasonId,
            EventId = 0,
            PlayerId = _player.Id,
            Category = category,
            Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
            RecordedDate = DateTime.Today.ToString("yyyy-MM-dd")
        });

        LoadPlayingTimeAndAccolades();
    }
}
