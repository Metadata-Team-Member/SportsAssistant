using SportsAssist.Data;
using SportsAssist.Models;
using SportsAssist.Services;

using SportsAssist.Helpers;

namespace SportsAssist.Pages;

public partial class DutiesPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly GameEvent _event;
    private readonly List<(EventDuty Duty, Entry AssignedEntry, Entry NotesEntry)> _rows = new();

    public DutiesPage(DatabaseService db, GameEvent ev)
    {
        InitializeComponent();
        _db = db;
        _event = ev;
        EventHeaderLabel.Text = $"{ev.Title} ({ev.DateTimeDisplay})";
        _db.EnsureDefaultDuties(ev.Id);
        LoadDuties();
    }

    private void LoadDuties()
    {
        DutiesContainer.Children.Clear();
        _rows.Clear();
        var duties = _db.GetEventDuties(_event.Id);

        foreach (var d in duties)
        {
            var assignedEntry = new Entry
            {
                Text = d.AssignedTo,
                Placeholder = "Parent / Family name",
                TextColor = Color.FromArgb("#F8FAFC"),
                PlaceholderColor = Color.FromArgb("#94A3B8")
            };
            var notesEntry = new Entry
            {
                Text = d.Notes,
                Placeholder = "Optional note (e.g. cut into quarters)",
                TextColor = Color.FromArgb("#CBD5E1"),
                PlaceholderColor = Color.FromArgb("#64748B"),
                FontSize = 13
            };

            _rows.Add((d, assignedEntry, notesEntry));

            var delBtn = new Button
            {
                Text = "✕",
                WidthRequest = 34,
                HeightRequest = 32,
                Padding = 0,
                FontSize = 12,
                BackgroundColor = Color.FromArgb("#F87171"),
                TextColor = Color.FromArgb("#0F172A"),
                CornerRadius = 8
            };
            var capturedId = d.Id;
            delBtn.Clicked += async (_, _) =>
            {
                if (await DisplayAlert("Remove Duty", $"Remove '{d.Role}'?", "Remove", "Cancel"))
                {
                    _db.DeleteEventDuty(capturedId);
                    LoadDuties();
                }
            };

            var hdr = new Grid { ColumnDefinitions = new ColumnDefinitionCollection { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            hdr.Add(new Label { Text = $"🍊 {d.Role}", FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#F59E0B"), VerticalOptions = LayoutOptions.Center }, 0, 0);
            hdr.Add(delBtn, 1, 0);

            var stack = new VerticalStackLayout { Spacing = 6 };
            stack.Children.Add(hdr);
            stack.Children.Add(new Border
            {
                BackgroundColor = Color.FromArgb("#0B1120"),
                Stroke = Color.FromArgb("#334155"),
                StrokeThickness = 1,
                Padding = new Thickness(10, 2),
                Content = assignedEntry
            });
            stack.Children.Add(new Border
            {
                BackgroundColor = Color.FromArgb("#0B1120"),
                Stroke = Color.FromArgb("#334155"),
                StrokeThickness = 1,
                Padding = new Thickness(10, 2),
                Content = notesEntry
            });

            DutiesContainer.Children.Add(new Border
            {
                BackgroundColor = Color.FromArgb("#1E293B"),
                Stroke = Color.FromArgb("#334155"),
                StrokeThickness = 1,
                Padding = 12,
                Content = stack
            });
        }
    }

    private void SaveAllInternal()
    {
        foreach (var (duty, assigned, notes) in _rows)
        {
            duty.AssignedTo = assigned.Text?.Trim();
            duty.Notes = notes.Text?.Trim();
            _db.SaveEventDuty(duty);
        }
    }

    private async void OnSaveAllClicked(object sender, EventArgs e)
    {
        SaveAllInternal();
        await AppDialogs.InfoAsync(this, "Saved", "Parent duty roster saved.");
    }

    private async void OnAddDutyClicked(object sender, EventArgs e)
    {
        SaveAllInternal();
        var role = await DisplayPromptAsync("Add Parent Duty", "Duty role (e.g. Timekeeper, Water Bottles, Ground Setup):");
        if (string.IsNullOrWhiteSpace(role)) return;
        _db.SaveEventDuty(new EventDuty { EventId = _event.Id, Role = role.Trim() });
        LoadDuties();
    }

    private async void OnShareReminderClicked(object sender, EventArgs e)
    {
        SaveAllInternal();
        var duties = _db.GetEventDuties(_event.Id);
        var text = ExportRenderer.BuildDutyReminderText(_event, duties);
        var fileName = $"ParentDuties_{DatabaseService.SanitizeFileName(_event.Title)}.txt";
        var artifact = ExportRenderer.CreateTextArtifact($"Parent Duties — {_event.Title}", "REMINDER", fileName, text);
        await Navigation.PushAsync(new ExportPreviewPage(artifact));
    }
}
