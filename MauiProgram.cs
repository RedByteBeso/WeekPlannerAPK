using Plugin.LocalNotification;
namespace WeekPlanner;
public static class MauiProgram
{
    public static MauiApp CreateMauiApp() =>
        MauiApp.CreateBuilder().UseMauiApp<App>().UseLocalNotification().Build();
}
