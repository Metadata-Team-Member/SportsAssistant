using SportsAssist.Data;
using SportsAssist.Models;
using System.Globalization;
using System.Text.Json;

using SportsAssist.Helpers;

namespace SportsAssist.Pages;

public partial class MapPickerPage : ContentPage
{
    private readonly DatabaseService _db;
    private double? _selectedLat;
    private double? _selectedLon;
    private string? _selectedAddress;
    private static readonly HttpClient _http = CreateHttpClient();

    public event EventHandler<Ground>? GroundSelected;

    public MapPickerPage(DatabaseService db, string? initialName, double? lat, double? lon)
    {
        InitializeComponent();
        _db = db;
        _selectedLat = lat;
        _selectedLon = lon;
        GroundNameEntry.Text = initialName;
        UpdateCoordsLabel();
        _ = LoadMapHtmlAsync();
    }

    private static HttpClient CreateHttpClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd("SportsAssist/1.1.0 (Android)");
        return c;
    }

    private void UpdateCoordsLabel()
    {
        CoordsLabel.Text = _selectedLat.HasValue && _selectedLon.HasValue
            ? $"{_selectedLat.Value:0.0000}, {_selectedLon.Value:0.0000}"
            : "Tap map to pin";
    }

    private async Task LoadMapHtmlAsync()
    {
        try
        {
            string leafletCss = "";
            string leafletJs = "";
            using (var s = await FileSystem.OpenAppPackageFileAsync("leaflet.css"))
            using (var r = new StreamReader(s)) leafletCss = await r.ReadToEndAsync();
            using (var s = await FileSystem.OpenAppPackageFileAsync("leaflet.js"))
            using (var r = new StreamReader(s)) leafletJs = await r.ReadToEndAsync();

            double initLat = _selectedLat ?? -25.2744;
            double initLon = _selectedLon ?? 133.7751;
            int initZoom = _selectedLat.HasValue ? 15 : 4;
            string hasPin = _selectedLat.HasValue ? "true" : "false";

            var html = $@"<!DOCTYPE html>
<html>
<head>
<meta charset='utf-8'/>
<meta name='viewport' content='width=device-width, initial-scale=1.0, maximum-scale=1.0, user-scalable=no'/>
<style>
{leafletCss}
html, body, #map {{ height: 100%; width: 100%; margin: 0; padding: 0; background: #0f172a; }}
.pin-dot {{ width: 18px; height: 18px; border-radius: 50%; background: #10b981; border: 3px solid #f8fafc; box-shadow: 0 2px 8px rgba(0,0,0,0.6); }}
</style>
</head>
<body>
<div id='map'></div>
<script>
{leafletJs}
var map = L.map('map').setView([{initLat.ToString(CultureInfo.InvariantCulture)}, {initLon.ToString(CultureInfo.InvariantCulture)}], {initZoom});
L.tileLayer('https://tile.openstreetmap.org/{{z}}/{{x}}/{{y}}.png', {{
    maxZoom: 19,
    attribution: '&copy; OpenStreetMap contributors'
}}).addTo(map);

var pinIcon = L.divIcon({{ className: 'pin-dot', iconSize: [18, 18], iconAnchor: [9, 9] }});
var marker = null;

function setPin(lat, lon, panZoom) {{
    if (marker) {{ marker.setLatLng([lat, lon]); }}
    else {{ marker = L.marker([lat, lon], {{ icon: pinIcon }}).addTo(map); }}
    if (panZoom) {{ map.setView([lat, lon], Math.max(map.getZoom(), 15)); }}
}}

if ({hasPin}) {{
    setPin({initLat.ToString(CultureInfo.InvariantCulture)}, {initLon.ToString(CultureInfo.InvariantCulture)}, false);
}}

map.on('click', function(e) {{
    var lat = e.latlng.lat.toFixed(6);
    var lon = e.latlng.lng.toFixed(6);
    setPin(lat, lon, false);
    window.location.href = 'sa://pick?lat=' + lat + '&lon=' + lon;
}});
</script>
</body>
</html>";

            MapWebView.Source = new HtmlWebViewSource
            {
                Html = html,
                BaseUrl = "https://sportsassist.app/"
            };
        }
        catch (Exception ex)
        {
            await AppDialogs.InfoAsync(this, "Map Error", ex.Message);
        }
    }

    private void OnMapNavigating(object sender, WebNavigatingEventArgs e)
    {
        if (e.Url.StartsWith("sa://pick", StringComparison.OrdinalIgnoreCase))
        {
            e.Cancel = true;
            try
            {
                var uri = new Uri(e.Url);
                var query = uri.Query.TrimStart('?').Split('&');
                foreach (var kv in query)
                {
                    var parts = kv.Split('=');
                    if (parts.Length == 2 && double.TryParse(parts[1], NumberStyles.Any, CultureInfo.InvariantCulture, out double val))
                    {
                        if (parts[0] == "lat") _selectedLat = val;
                        if (parts[0] == "lon") _selectedLon = val;
                    }
                }
                UpdateCoordsLabel();
            }
            catch { }
        }
    }

    private async void OnSearchClicked(object sender, EventArgs e)
    {
        var q = SearchEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(q)) return;

        try
        {
            ResultsList.Children.Clear();
            ResultsCard.IsVisible = true;
            ResultsList.Children.Add(new Label { Text = "Searching OpenStreetMap…", FontSize = 12, TextColor = Color.FromArgb("#94A3B8") });

            var url = $"https://nominatim.openstreetmap.org/search?format=json&limit=5&q={Uri.EscapeDataString(q)}";
            var json = await _http.GetStringAsync(url);
            using var doc = JsonDocument.Parse(json);

            ResultsList.Children.Clear();
            var arr = doc.RootElement;
            if (arr.GetArrayLength() == 0)
            {
                ResultsList.Children.Add(new Label { Text = "No places found. Try a suburb or park name.", FontSize = 12, TextColor = Color.FromArgb("#F87171") });
                return;
            }

            foreach (var item in arr.EnumerateArray())
            {
                var display = item.GetProperty("display_name").GetString() ?? "";
                var latStr = item.GetProperty("lat").GetString() ?? "0";
                var lonStr = item.GetProperty("lon").GetString() ?? "0";
                if (!double.TryParse(latStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double lat)) continue;
                if (!double.TryParse(lonStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double lon)) continue;

                var shortTitle = display.Split(',')[0].Trim();
                var btn = new Button
                {
                    Text = $"📍 {display}",
                    FontSize = 12,
                    BackgroundColor = Color.FromArgb("#263347"),
                    TextColor = Color.FromArgb("#F8FAFC"),
                    LineBreakMode = LineBreakMode.TailTruncation,
                    HorizontalOptions = LayoutOptions.Fill,
                    HeightRequest = 38,
                    Padding = new Thickness(10, 0)
                };
                btn.Clicked += async (_, _) =>
                {
                    _selectedLat = lat;
                    _selectedLon = lon;
                    _selectedAddress = display;
                    if (string.IsNullOrWhiteSpace(GroundNameEntry.Text))
                        GroundNameEntry.Text = shortTitle;
                    UpdateCoordsLabel();
                    ResultsCard.IsVisible = false;
                    await MapWebView.EvaluateJavaScriptAsync($"setPin({lat.ToString(CultureInfo.InvariantCulture)}, {lon.ToString(CultureInfo.InvariantCulture)}, true);");
                };
                ResultsList.Children.Add(btn);
            }
        }
        catch (Exception ex)
        {
            ResultsList.Children.Clear();
            ResultsList.Children.Add(new Label { Text = $"Search unavailable: {ex.Message}", FontSize = 12, TextColor = Color.FromArgb("#F87171") });
        }
    }

    private async void OnConfirmClicked(object sender, EventArgs e)
    {
        if (!_selectedLat.HasValue || !_selectedLon.HasValue)
        {
            await AppDialogs.InfoAsync(this, "Pin Required", "Search for a ground or tap anywhere on the map to drop a pin.");
            return;
        }

        var name = string.IsNullOrWhiteSpace(GroundNameEntry.Text) ? "Pinned Ground" : GroundNameEntry.Text.Trim();
        var ground = new Ground
        {
            Name = name,
            Address = _selectedAddress,
            Latitude = _selectedLat.Value,
            Longitude = _selectedLon.Value
        };

        if (SaveFavSwitch.IsToggled)
        {
            var existing = _db.GetGrounds().FirstOrDefault(g => string.Equals(g.Name, ground.Name, StringComparison.OrdinalIgnoreCase));
            if (existing != null) ground.Id = existing.Id;
            _db.SaveGround(ground);
        }

        GroundSelected?.Invoke(this, ground);
        await Navigation.PopAsync();
    }
}
