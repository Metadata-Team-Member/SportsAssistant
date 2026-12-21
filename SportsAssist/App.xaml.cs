using SportsAssist.Data;
using SportsAssist.Pages;
using SportsAssist.Services;

namespace SportsAssist;

public partial class App : Application
{
    public App(DatabaseService db, MatchClockService clock)
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Dark;
        MainPage = new NavigationPage(new HomePage(db, clock))
        {
            BarBackgroundColor = Color.FromArgb("#0B1120"),
            BarTextColor = Color.FromArgb("#F8FAFC")
        };
    }
}
