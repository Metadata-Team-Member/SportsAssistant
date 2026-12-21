using SportsAssist.Data;
using SportsAssist.Models;
using SportsAssist.Services;

using SportsAssist.Helpers;

namespace SportsAssist.Pages;

public partial class AttendancePage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly GameEvent _event;
    private List<Attendance> _items = new();
    private bool _isLoading;

    public AttendancePage(DatabaseService db, GameEvent ev)
    {
        InitializeComponent();
        _db = db;
        _event = ev;
        Title = $"RSVP & Attendance";
        EventTitleLabel.Text = $"{ev.Title} ({ev.DateTimeDisplay})";
        Load();
    }

    private void Load()
    {
        _isLoading = true;
        _db.EnsureAttendanceRows(_event.Id, _event.SeasonId);
        _items = _db.GetAttendance(_event.Id);
        AttendanceList.ItemsSource = _items;
        UpdateCounts();
        _isLoading = false;
    }

    private void UpdateCounts()
    {
        int rsvpIn = _items.Count(i => i.RsvpStatus == "In");
        int rsvpMaybe = _items.Count(i => i.RsvpStatus == "Maybe");
        int rsvpOut = _items.Count(i => i.RsvpStatus == "Out");
        int present = _items.Count(i => i.Present);
        CountsLabel.Text = $"RSVP: {rsvpIn} In · {rsvpMaybe} Maybe · {rsvpOut} Out   |   Present: {present}/{_items.Count}";
    }

    private void OnToggled(object sender, ToggledEventArgs e)
    {
        if (_isLoading) return;
        if (sender is Switch sw && sw.BindingContext is Attendance att)
        {
            att.Present = e.Value;
            _db.SetAttendance(_event.Id, att.PlayerId, e.Value);
            UpdateCounts();
        }
    }

    private void OnRsvpClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.BindingContext is Attendance att && btn.CommandParameter is string status)
        {
            _db.SetRsvpStatus(_event.Id, att.PlayerId, status);
            Load();
        }
    }

    private async void OnExportClicked(object sender, EventArgs e)
    {
        try
        {
            var csv = _db.ExportAttendanceCsv(_event.Id);
            var fileName = $"Attendance_{DatabaseService.SanitizeFileName(_event.Title, "Event")}.csv";
            var artifact = ExportRenderer.CreateTextArtifact($"Attendance — {_event.Title}", "CSV", fileName, csv);
            await Navigation.PushAsync(new ExportPreviewPage(artifact));
        }
        catch (Exception ex)
        {
            await AppDialogs.InfoAsync(this, "Error", ex.Message);
        }
    }
}
