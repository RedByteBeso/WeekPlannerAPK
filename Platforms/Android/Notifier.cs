using Android.App;
using Android.Content;
using Android.OS;
using AndroidX.Core.App;
using AG = Android.Graphics;
namespace WeekPlanner;

[BroadcastReceiver(Enabled = true, Exported = false)]
public class ReminderReceiver : BroadcastReceiver
{
    public override void OnReceive(Context context, Intent intent)
    {
        Notifier.Show(context, intent.GetIntExtra("id", 0), intent.GetStringExtra("title"), intent.GetStringExtra("text"),
            intent.GetStringExtra("sub"), intent.GetStringExtra("big"), intent.GetStringExtra("hex"), intent.GetStringExtra("letter"));
    }
}

[BroadcastReceiver(Enabled = true, Exported = true)]
[IntentFilter(new[] { Intent.ActionBootCompleted })]
public class BootReceiver : BroadcastReceiver
{
    public override void OnReceive(Context context, Intent intent) { try { Store.RescheduleAll(); } catch { } }
}

public static class Notifier
{
    const string Ch = "planner_reminders";
    public static void EnsureChannel(Context c)
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.O) return;
        var nm = (NotificationManager)c.GetSystemService(Context.NotificationService);
        if (nm.GetNotificationChannel(Ch) != null) return;
        var ch = new NotificationChannel(Ch, "Task reminders", NotificationImportance.High) { Description = "Reminders for your tasks" };
        ch.EnableVibration(true);
        nm.CreateNotificationChannel(ch);
    }
    public static bool Enabled(Context c) => ((NotificationManager)c.GetSystemService(Context.NotificationService)).AreNotificationsEnabled();

    static PendingIntent Alarm(Context c, int id, Intent i) => PendingIntent.GetBroadcast(c, id, i, PendingIntentFlags.UpdateCurrent | PendingIntentFlags.Immutable);

    public static void Set(Context c, long whenMs, int id, string title, string text, string sub, string big, string hex, string letter)
    {
        var i = new Intent(c, typeof(ReminderReceiver));
        i.PutExtra("id", id); i.PutExtra("title", title); i.PutExtra("text", text); i.PutExtra("sub", sub);
        i.PutExtra("big", big); i.PutExtra("hex", hex); i.PutExtra("letter", letter);
        var am = (AlarmManager)c.GetSystemService(Context.AlarmService);
        var pi = Alarm(c, id, i);
        if (Build.VERSION.SdkInt >= BuildVersionCodes.S && !am.CanScheduleExactAlarms()) am.SetAndAllowWhileIdle(AlarmType.RtcWakeup, whenMs, pi);
        else am.SetExactAndAllowWhileIdle(AlarmType.RtcWakeup, whenMs, pi);
    }
    public static void Cancel(Context c, int id)
    {
        var am = (AlarmManager)c.GetSystemService(Context.AlarmService);
        var pi = Alarm(c, id, new Intent(c, typeof(ReminderReceiver)));
        am.Cancel(pi); pi.Cancel();
    }
    public static void OpenSettings(Context c)
    {
        var i = new Intent("android.settings.APP_NOTIFICATION_SETTINGS");
        i.PutExtra("android.provider.extra.APP_PACKAGE", c.PackageName); i.AddFlags(ActivityFlags.NewTask); c.StartActivity(i);
    }

    public static void Show(Context c, int id, string title, string text, string sub, string big, string hex, string letter)
    {
        EnsureChannel(c);
        int col; try { col = AG.Color.ParseColor(hex).ToArgb(); } catch { col = AG.Color.ParseColor("#8B7CF6").ToArgb(); }
        var bmp = AG.Bitmap.CreateBitmap(96, 96, AG.Bitmap.Config.Argb8888);
        var cv = new AG.Canvas(bmp);
        var p = new AG.Paint { AntiAlias = true };
        p.Color = new AG.Color(col); cv.DrawCircle(48, 48, 48, p);
        p.Color = AG.Color.White; p.TextSize = 50; p.TextAlign = AG.Paint.Align.Center; p.FakeBoldText = true;
        cv.DrawText(letter ?? "•", 48, 66, p);
        var open = c.PackageManager.GetLaunchIntentForPackage(c.PackageName);
        var tap = PendingIntent.GetActivity(c, id, open, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
        var icon = c.Resources.GetIdentifier("ic_notify", "drawable", c.PackageName);
        var b = new NotificationCompat.Builder(c, Ch);
        b.SetSmallIcon(icon); b.SetColor(col); b.SetLargeIcon(bmp);
        b.SetContentTitle(title); b.SetContentText(text); b.SetSubText(sub);
        b.SetStyle(new NotificationCompat.BigTextStyle().BigText(big));
        b.SetCategory(NotificationCompat.CategoryReminder); b.SetPriority(NotificationCompat.PriorityHigh);
        b.SetDefaults(NotificationCompat.DefaultAll); b.SetAutoCancel(true); b.SetContentIntent(tap);
        ((NotificationManager)c.GetSystemService(Context.NotificationService)).Notify(id, b.Build());
    }
}
