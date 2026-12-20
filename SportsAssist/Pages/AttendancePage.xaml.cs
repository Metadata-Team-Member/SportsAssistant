using SportsAssist.Data;
using SportsAssist.Models;

namespace SportsAssist.Pages;

public partial class AttendancePage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly GameEvent _event;
    private List<Attendance> _items = new();

    public AttendancePage(DatabaseService db, GameEvent ev)
    {
        InitializeComponent();
        _db = db;
        _event = ev;
        Title = $"Attendance - {ev.Title}";
        Load();
    }

    private void Load()
    {
        _db.EnsureAttendanceRows(_event.Id, _event.SeasonId);
        _items = _db.GetAttendance(_event.Id);
        AttendanceList.ItemsSource = _items;
    }

    private void OnToggled(object sender, ToggledEventArgs e)
    {
        if (sender is Switch sw && sw.BindingContext is Attendance att)
        {
            _db.SetAttendance(_event.Id, att.PlayerId, e.Value);
        }
    }

    private async void OnExportClicked(object sender, EventArgs e)
    {
        try
        {
            var csv = _db.ExportAttendanceCsv(_event.Id);
            var fileName = $"Attendance_{DatabaseService.SanitizeFileName(_event.Title, "Event")}.csv";
            var path = Path.Combine(FileSystem.CacheDirectory, fileName);
            await File.WriteAllTextAsync(path, csv);

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Share Attendance",
                File = new ShareFile(path)
            });
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }
}
