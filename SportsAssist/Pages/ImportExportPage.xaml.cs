using SportsAssist.Data;
using SportsAssist.Services;

using SportsAssist.Helpers;

namespace SportsAssist.Pages;

public partial class ImportExportPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly int _seasonId;
    private readonly string _seasonName;
    private ImportPreviewData? _pendingImport;

    public ImportExportPage(DatabaseService db, int seasonId, string seasonName)
    {
        InitializeComponent();
        _db = db;
        _seasonId = seasonId;
        _seasonName = seasonName;
        SeasonNameLabel.Text = seasonName;
    }

    private async void OnExportXlsxTemplateClicked(object sender, EventArgs e)
    {
        try
        {
            var path = SpreadsheetService.GenerateStarterXlsxTemplate();
            var previewText =
                "WORKBOOK SHEETS INCLUDED:\n\n" +
                "1. Players:\n   Name, JerseyNumber, Position, SilhouetteType, CardTheme, ParentName, ParentPhone, EmergencyContact, MedicalNotes, GamesPlayed, Goals, Assists, Tackles, MvpStars\n\n" +
                "2. Events:\n   Type, Title, Date, Time, Location, Opponent, TeamScore, OpponentScore, Latitude, Longitude\n\n" +
                "3. Grounds:\n   Name, Address, Latitude, Longitude\n\n" +
                "4. Duties:\n   EventTitle, Role, AssignedTo, Notes\n\n" +
                "Tip: Replace the fictional example rows with your team details, save as .xlsx, and import back into SportsAssist.";

            var artifact = new ExportArtifact
            {
                Title = "Excel Starter Template (.xlsx)",
                FormatBadge = "XLSX",
                FilePath = path,
                TextPreview = previewText,
                CanCopyText = false
            };
            await Navigation.PushAsync(new ExportPreviewPage(artifact));
        }
        catch (Exception ex)
        {
            await AppDialogs.InfoAsync(this, "Error", ex.Message);
        }
    }

    private async void OnExportPlayersCsvTemplateClicked(object sender, EventArgs e)
    {
        var csv = SpreadsheetService.BuildPlayersCsvTemplate();
        var artifact = ExportRenderer.CreateTextArtifact("Players CSV Starter Template", "CSV", "SportsAssist_Players_Template.csv", csv);
        await Navigation.PushAsync(new ExportPreviewPage(artifact));
    }

    private async void OnExportEventsCsvTemplateClicked(object sender, EventArgs e)
    {
        var csv = SpreadsheetService.BuildEventsCsvTemplate();
        var artifact = ExportRenderer.CreateTextArtifact("Events CSV Starter Template", "CSV", "SportsAssist_Events_Template.csv", csv);
        await Navigation.PushAsync(new ExportPreviewPage(artifact));
    }

    private async void OnPickImportFileClicked(object sender, EventArgs e)
    {
        try
        {
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Select .xlsx or .csv file",
                FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                {
                    { DevicePlatform.Android, new[] { "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "text/csv", "text/comma-separated-values", "*/*" } },
                    { DevicePlatform.iOS, new[] { "org.openxmlformats.spreadsheetml.sheet", "public.comma-separated-values-text", "public.data" } },
                    { DevicePlatform.WinUI, new[] { ".xlsx", ".csv" } },
                    { DevicePlatform.macOS, new[] { "xlsx", "csv" } }
                })
            });

            if (result == null) return;

            await using var stream = await result.OpenReadAsync();
            var parsed = await SpreadsheetService.ParseImportFileAsync(stream, result.FileName, _seasonId);

            if (parsed.TotalItems == 0)
            {
                await AppDialogs.InfoAsync(this, "Nothing Found", "No valid Players, Events, Grounds, or Duties rows were detected in that file.");
                return;
            }

            _pendingImport = parsed;
            PreviewFileLabel.Text = $"File: {parsed.SourceFileName}";
            PreviewSummaryLabel.Text =
                $"Ready to import into {_seasonName}:\n" +
                $"• {parsed.Players.Count} Player(s)\n" +
                $"• {parsed.Events.Count} Event(s)\n" +
                $"• {parsed.Grounds.Count} Ground(s)\n" +
                $"• {parsed.Duties.Count} Parent Duty row(s)";

            var sampleLines = new List<string>();
            if (parsed.Players.Count > 0)
                sampleLines.Add("Players: " + string.Join(", ", parsed.Players.Take(6).Select(p => p.FullName)) + (parsed.Players.Count > 6 ? "…" : ""));
            if (parsed.Events.Count > 0)
                sampleLines.Add("Events: " + string.Join(", ", parsed.Events.Take(4).Select(ev => $"{ev.Title} ({ev.Date})")) + (parsed.Events.Count > 4 ? "…" : ""));
            if (parsed.Grounds.Count > 0)
                sampleLines.Add("Grounds: " + string.Join(", ", parsed.Grounds.Take(4).Select(g => g.Name)));

            PreviewDetailsLabel.Text = string.Join("\n", sampleLines);
            PreviewCard.IsVisible = true;
        }
        catch (Exception ex)
        {
            await AppDialogs.InfoAsync(this, "Import Error", ex.Message);
        }
    }

    private void OnCancelImportClicked(object sender, EventArgs e)
    {
        _pendingImport = null;
        PreviewCard.IsVisible = false;
    }

    private async void OnConfirmImportClicked(object sender, EventArgs e)
    {
        if (_pendingImport == null) return;
        try
        {
            var res = SpreadsheetService.CommitImport(_db, _seasonId, _pendingImport, UpdateDuplicatesSwitch.IsToggled);
            _pendingImport = null;
            PreviewCard.IsVisible = false;

            await AppDialogs.InfoAsync(this, "Import Complete",
                $"Imported into {_seasonName}:\n" +
                $"• Added {res.AddedPlayers} player(s)" + (res.UpdatedPlayers > 0 ? $" (updated {res.UpdatedPlayers})" : "") + "\n" +
                $"• Added {res.AddedEvents} event(s)\n" +
                $"• Added {res.AddedGrounds} ground(s)\n" +
                $"• Added {res.AddedDuties} duty item(s)");
        }
        catch (Exception ex)
        {
            await AppDialogs.InfoAsync(this, "Import Error", ex.Message);
        }
    }
}
