using SportsAssist.Data;
using SportsAssist.Pages;

namespace SportsAssist;

public partial class App : Application
{
    public App(DatabaseService db)
    {
        InitializeComponent();
        MainPage = new NavigationPage(new HomePage(db));
    }
}
