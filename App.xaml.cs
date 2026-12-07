namespace WeekPlanner;
public partial class App : Application
{
    public App() { InitializeComponent(); }
    protected override Window CreateWindow(IActivationState state) => new Window(new NavigationPage(new MainPage()));
}
