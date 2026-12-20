using SportsAssist.Data;
using SportsAssist.Pages;

namespace SportsAssist;

public partial class App : Application
{
    public App(DatabaseService db)
    {
        InitializeComponent();
        UserAppTheme = AppTheme.Dark;
        MainPage = new NavigationPage(new HomePage(db))
        {
            BarBackgroundColor = Color.FromArgb("#0B1120"),
            BarTextColor = Color.FromArgb("#F8FAFC")
        };
    }
}
