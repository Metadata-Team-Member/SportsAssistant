using SportsAssist.Data;
using SportsAssist.Models;

namespace SportsAssist.Pages;

public partial class LeaderboardPage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly int _seasonId;
    private string _category = "Overall";
    private static readonly string[] Categories = { "Overall", "Goals", "Assists", "Tackles", "MVP Stars", "Attendance %" };

    public LeaderboardPage(DatabaseService db, int seasonId, string seasonName)
    {
        InitializeComponent();
        _db = db;
        _seasonId = seasonId;
        Title = $"Leaderboard — {seasonName}";
        BuildCategoryBar();
        LoadRankings();
    }

    private void BuildCategoryBar()
    {
        CategoryBar.Children.Clear();
        foreach (var cat in Categories)
        {
            bool active = cat == _category;
            var btn = new Button
            {
                Text = cat,
                FontSize = 12,
                HeightRequest = 36,
                Padding = new Thickness(14, 0),
                CornerRadius = 18,
                BackgroundColor = active ? Color.FromArgb("#F59E0B") : Color.FromArgb("#1E293B"),
                TextColor = active ? Color.FromArgb("#0F172A") : Color.FromArgb("#F8FAFC"),
                BorderColor = active ? Color.FromArgb("#F59E0B") : Color.FromArgb("#475569"),
                BorderWidth = 1
            };
            var captured = cat;
            btn.Clicked += (_, _) =>
            {
                _category = captured;
                BuildCategoryBar();
                LoadRankings();
            };
            CategoryBar.Children.Add(btn);
        }
    }

    private void LoadRankings()
    {
        var players = _db.GetPlayers(_seasonId);
        IEnumerable<Player> ordered = _category switch
        {
            "Goals" => players.OrderByDescending(p => p.Goals).ThenByDescending(p => p.Assists),
            "Assists" => players.OrderByDescending(p => p.Assists).ThenByDescending(p => p.Goals),
            "Tackles" => players.OrderByDescending(p => p.Tackles).ThenByDescending(p => p.MvpStars),
            "MVP Stars" => players.OrderByDescending(p => p.MvpStars).ThenByDescending(p => p.OverallRating),
            "Attendance %" => players.OrderByDescending(p => p.AttendancePercent).ThenByDescending(p => p.AttendedSessions),
            _ => players.OrderByDescending(p => p.OverallRating).ThenByDescending(p => p.Goals)
        };

        var entries = ordered.Select((p, idx) => new LeaderboardEntry
        {
            Rank = idx + 1,
            Player = p,
            MetricLabel = _category.ToUpperInvariant(),
            MetricValue = _category switch
            {
                "Goals" => p.Goals.ToString(),
                "Assists" => p.Assists.ToString(),
                "Tackles" => p.Tackles.ToString(),
                "MVP Stars" => $"★{p.MvpStars}",
                "Attendance %" => p.AttendanceText,
                _ => p.OverallRating.ToString()
            }
        }).ToList();

        RankList.ItemsSource = entries;
    }
}
