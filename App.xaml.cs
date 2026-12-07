namespace WeekPlanner;
public partial class App : Application
{
    public App() { InitializeComponent(); UserAppTheme = AppTheme.Dark; }
    protected override Window CreateWindow(IActivationState state) =>
        new Window(new NavigationPage(new MainPage()) { BarBackgroundColor = T.Bg, BarTextColor = Colors.White });
}
