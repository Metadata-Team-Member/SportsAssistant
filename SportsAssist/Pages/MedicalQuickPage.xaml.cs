using SportsAssist.Data;
using SportsAssist.Models;
using System.Text.RegularExpressions;

using SportsAssist.Helpers;

namespace SportsAssist.Pages;

public partial class MedicalQuickPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly int _seasonId;
    private bool _medicalOnly = true;

    public MedicalQuickPage(DatabaseService db, int seasonId, string seasonName)
    {
        InitializeComponent();
        _db = db;
        _seasonId = seasonId;
        Title = $"Medical / ICE — {seasonName}";
        RefreshList();
    }

    private void RefreshList()
    {
        MedicalOnlyBtn.BackgroundColor = _medicalOnly ? Color.FromArgb("#F87171") : Color.FromArgb("#263347");
        MedicalOnlyBtn.TextColor = _medicalOnly ? Color.FromArgb("#0F172A") : Color.FromArgb("#F8FAFC");
        AllPlayersBtn.BackgroundColor = !_medicalOnly ? Color.FromArgb("#38BDF8") : Color.FromArgb("#263347");
        AllPlayersBtn.TextColor = !_medicalOnly ? Color.FromArgb("#0F172A") : Color.FromArgb("#F8FAFC");

        var players = _db.GetPlayers(_seasonId);
        MedicalList.ItemsSource = _medicalOnly
            ? players.Where(p => p.HasMedicalNotes).ToList()
            : players;
    }

    private void OnFilterMedicalClicked(object sender, EventArgs e)
    {
        _medicalOnly = true;
        RefreshList();
    }

    private void OnFilterAllClicked(object sender, EventArgs e)
    {
        _medicalOnly = false;
        RefreshList();
    }

    private async void OnCallEmergencyClicked(object sender, EventArgs e)
    {
        if (sender is Button b && b.BindingContext is Player p)
            await TryDialAsync(p.EmergencyContact ?? p.ParentPhone, "Emergency Contact");
    }

    private async void OnCallParentClicked(object sender, EventArgs e)
    {
        if (sender is Button b && b.BindingContext is Player p)
            await TryDialAsync(p.ParentPhone ?? p.EmergencyContact, "Parent Phone");
    }

    private async Task TryDialAsync(string? raw, string label)
    {
        var digits = ExtractPhoneNumber(raw);
        if (string.IsNullOrWhiteSpace(digits))
        {
            await AppDialogs.InfoAsync(this, "No Phone Number", $"No phone number is saved for {label}. Edit the player card to add one.");
            return;
        }

        try
        {
            if (PhoneDialer.Default.IsSupported)
                PhoneDialer.Default.Open(digits);
            else
                await AppDialogs.InfoAsync(this, "Phone Number", $"{label}: {digits}");
        }
        catch (Exception ex)
        {
            await AppDialogs.InfoAsync(this, "Dial Error", ex.Message);
        }
    }

    private static string ExtractPhoneNumber(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return "";
        var match = Regex.Match(input, @"+?[0-9][0-9s-()]{5,}");
        return match.Success ? Regex.Replace(match.Value, @"[s-()]", "") : "";
    }
}
