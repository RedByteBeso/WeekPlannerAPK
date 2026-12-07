using System.Globalization;
using System.Text.Json;
using Microsoft.Maui.Controls.Shapes;
namespace WeekPlanner;

public class Category { public string Name { get; set; } = ""; public string Color { get; set; } = "#888888"; }
public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Notes { get; set; } = "";
    public DateTime When { get; set; } = DateTime.Today.AddHours(12);
    public string Category { get; set; } = "";
    public bool Remind { get; set; }
    public int Amount { get; set; } = 3;
    public string Unit { get; set; } = "hours";
    public bool Done { get; set; }
}
public class Data
{
    public List<Category> Categories { get; set; } = new() {
        new() { Name = "School", Color = "#8B7CF6" }, new() { Name = "Private", Color = "#22D3EE" },
        new() { Name = "Work", Color = "#FACC15" }, new() { Name = "Hobby", Color = "#34D399" } };
    public List<TaskItem> Tasks { get; set; } = new();
    public bool WeekStartSunday { get; set; }
    public bool Use24h { get; set; } = true;
    public bool DefRemind { get; set; } = true;
    public int DefAmount { get; set; } = 1;
    public string DefUnit { get; set; } = "hours";
}

public static class T
{
    public static readonly Color Bg = Color.FromArgb("#0F1226"), Card = Color.FromArgb("#1A1F3D"), Item = Color.FromArgb("#252B54"),
        Edge = Color.FromArgb("#2E3566"), Muted = Color.FromArgb("#9AA3C7"), Accent = Color.FromArgb("#8B7CF6");
    public static Label L(string t) => new() { Text = t, TextColor = Muted, FontSize = 12, Margin = new Thickness(0, 8, 0, 0) };
    public static Button Btn(string t, Action a, bool primary = false)
    {
        var b = new Button { Text = t, BackgroundColor = primary ? Accent : Item, TextColor = Colors.White, CornerRadius = 12, HeightRequest = 44, Padding = new Thickness(14, 0) };
        b.Clicked += (s, e) => a(); return b;
    }
    public static Border Box(View c, Color bg, double pad = 12, double r = 14, Color stroke = null) =>
        new() { Content = c, BackgroundColor = bg, Padding = pad, StrokeShape = new RoundRectangle { CornerRadius = r }, Stroke = stroke ?? bg, StrokeThickness = 1 };
}

public static class Store
{
    static string P => System.IO.Path.Combine(FileSystem.AppDataDirectory, "planner.json");
    public static Data D = Load();
    static Data Load() { try { return JsonSerializer.Deserialize<Data>(File.ReadAllText(P)) ?? new(); } catch { return new(); } }
    public static void Save() => File.WriteAllText(P, JsonSerializer.Serialize(D));
    public static string TimeFmt => D.Use24h ? "HH:mm" : "h:mm tt";
    public static Color ColorOf(string cat) => Color.FromArgb(D.Categories.FirstOrDefault(c => c.Name == cat)?.Color ?? "#6B7280");
    public static bool ValidHex(string h) { try { Color.FromArgb(h); return h.StartsWith("#"); } catch { return false; } }
    public static readonly Dictionary<string, string> Palette = new() {
        ["Purple"] = "#8B7CF6", ["Cyan"] = "#22D3EE", ["Yellow"] = "#FACC15", ["Green"] = "#34D399",
        ["Pink"] = "#F472B6", ["Orange"] = "#FB923C", ["Red"] = "#F87171", ["Blue"] = "#60A5FA" };
    public static readonly string[] Units = { "minutes", "hours", "days" };

    static global::Android.Content.Context Ctx => global::Android.App.Application.Context;
    public static Task<bool> EnsureNotif() => Task.FromResult(Notifier.Enabled(Ctx));
    public static void RescheduleAll() { foreach (var t in D.Tasks) ScheduleNow(t); }
    public static Task<string> Schedule(TaskItem t) => Task.FromResult(ScheduleNow(t));

    static string ScheduleNow(TaskItem t)
    {
        try
        {
            Notifier.Cancel(Ctx, t.Id);
            if (!t.Remind || t.Done) return null;
            var span = t.Unit == "days" ? TimeSpan.FromDays(t.Amount) : t.Unit == "hours" ? TimeSpan.FromHours(t.Amount) : TimeSpan.FromMinutes(t.Amount);
            var at = t.When - span;
            if (at <= DateTime.Now) return $"Saved, but the reminder time ({at:d MMM HH:mm}) is already in the past, so no notification was scheduled.";
            var hex = D.Categories.FirstOrDefault(c => c.Name == t.Category)?.Color ?? "#8B7CF6";
            var lead = $"{t.Amount} {(t.Amount == 1 ? t.Unit.TrimEnd('s') : t.Unit)} to go";
            var text = $"{t.Category}{(t.Subject != "" ? " · " + t.Subject : "")} · due {t.When.ToString("ddd d MMM " + TimeFmt)}";
            var big = text + (string.IsNullOrWhiteSpace(t.Notes) ? "" : "\n" + t.Notes);
            var letter = string.IsNullOrEmpty(t.Category) ? "•" : t.Category.Substring(0, 1).ToUpper();
            Notifier.Set(Ctx, new DateTimeOffset(at).ToUnixTimeMilliseconds(), t.Id, t.Title, text, lead, big, hex, letter);
            return Notifier.Enabled(Ctx) ? null : "Saved, but notifications are blocked. Allow them for Week Planner in Android settings.";
        }
        catch (Exception e) { return "Saved, but the reminder failed: " + e.Message; }
    }
    public static Task<string> Test()
    {
        try
        {
            Notifier.Set(Ctx, DateTimeOffset.Now.AddSeconds(10).ToUnixTimeMilliseconds(), 999999, "Week Planner test", "Notifications work!", "test", "Notifications work! This is how your reminders will look.", "#8B7CF6", "W");
            return Task.FromResult(Notifier.Enabled(Ctx) ? "Test arrives in 10 seconds. Lock your phone to test properly." : "Notifications are blocked. Tap 'Open Android notification settings' and turn them on.");
        }
        catch (Exception e) { return Task.FromResult("Failed: " + e.Message); }
    }
}

public class MainPage : ContentPage
{
    DateTime weekStart = DateTime.Today; string filter;
    readonly VerticalStackLayout days = new() { Spacing = 12, Padding = new Thickness(16, 4, 16, 100) };
    readonly HorizontalStackLayout chips = new() { Spacing = 8, Padding = new Thickness(16, 0) };
    readonly Label sub = new() { TextColor = T.Muted, FontSize = 13 };
    static DateTime WeekOf(DateTime d) { int s = Store.D.WeekStartSunday ? 0 : 1; return d.Date.AddDays(-(((int)d.DayOfWeek - s + 7) % 7)); }
    void Go(TaskItem t, DateTime? d) => Navigation.PushAsync(new TaskPage(t, d));

    public MainPage()
    {
        BackgroundColor = T.Bg; NavigationPage.SetHasNavigationBar(this, false);
        var head = new VerticalStackLayout { Padding = new Thickness(16, 28, 16, 8), Spacing = 2, Children = {
            new Label { Text = "This week", FontSize = 30, FontAttributes = FontAttributes.Bold }, sub,
            new HorizontalStackLayout { Spacing = 8, Margin = new Thickness(0, 10, 0, 0), Children = {
                T.Btn("‹", () => { weekStart = weekStart.AddDays(-7); Draw(); }), T.Btn("Today", () => { weekStart = DateTime.Today; Draw(); }),
                T.Btn("›", () => { weekStart = weekStart.AddDays(7); Draw(); }),
                T.Btn("Categories", () => Navigation.PushAsync(new CategoriesPage())), T.Btn("⚙", () => Navigation.PushAsync(new SettingsPage())) } } } };
        var fab = T.Btn("+  New task", () => Go(null, DateTime.Today), true);
        fab.CornerRadius = 28; fab.HeightRequest = 56; fab.HorizontalOptions = LayoutOptions.End; fab.VerticalOptions = LayoutOptions.End; fab.Margin = 20;
        var g = new Grid { RowDefinitions = { new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star) } };
        g.Add(head, 0, 0);
        g.Add(new ScrollView { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never, Content = chips }, 0, 1);
        g.Add(new ScrollView { Content = days }, 0, 2); g.Add(fab, 0, 2);
        Content = g;
    }

    protected override async void OnAppearing() { base.OnAppearing(); Draw(); await Store.EnsureNotif(); }

    void Chip(string text, string key, Color c)
    {
        bool on = filter == key;
        var b = T.Box(new Label { Text = text, TextColor = on ? Colors.Black : Colors.White, FontSize = 13 }, on ? c : T.Card, 8, 16, on ? c : T.Edge);
        b.Padding = new Thickness(14, 8);
        b.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => { filter = key; Draw(); }) });
        chips.Add(b);
    }

    void Draw()
    {
        weekStart = WeekOf(weekStart); days.Clear(); chips.Clear();
        var end = weekStart.AddDays(6);
        sub.Text = $"{weekStart:ddd d MMM} – {end:ddd d MMM yyyy}  ·  Week {ISOWeek.GetWeekOfYear(weekStart.AddDays(3))}";
        Chip("All", null, T.Accent);
        foreach (var c in Store.D.Categories) Chip(c.Name, c.Name, Color.FromArgb(c.Color));
        for (int i = 0; i < 7; i++)
        {
            var d = weekStart.AddDays(i); bool today = d == DateTime.Today;
            var list = Store.D.Tasks.Where(x => x.When.Date == d && (filter == null || x.Category == filter)).OrderBy(x => x.When).ToList();
            var top = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) } };
            top.Add(new HorizontalStackLayout { Spacing = 8, Children = {
                new Label { Text = d.Day.ToString(), FontSize = 28, FontAttributes = FontAttributes.Bold, TextColor = today ? T.Accent : Colors.White },
                new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = {
                    new Label { Text = d.ToString("ddd").ToUpper(), FontSize = 12, FontAttributes = FontAttributes.Bold, TextColor = today ? T.Accent : T.Muted },
                    new Label { Text = d.ToString("MMM"), FontSize = 12, TextColor = T.Muted } } } } }, 0);
            var plus = T.Btn("+", () => Go(null, d)); plus.WidthRequest = 44; plus.Padding = 0; top.Add(plus, 1);
            var col = new VerticalStackLayout { Spacing = 8, Children = { top } };
            if (list.Count == 0) col.Add(new Label { Text = "Nothing planned", TextColor = T.Muted, FontSize = 13, HorizontalOptions = LayoutOptions.Center, Margin = new Thickness(0, 6) });
            foreach (var t in list)
            {
                var tt = t; var c = Store.ColorOf(t.Category);
                var cb = new CheckBox { IsChecked = t.Done, Color = c, VerticalOptions = LayoutOptions.Center };
                cb.CheckedChanged += async (s, e) => { tt.Done = e.Value; Store.Save(); await Store.Schedule(tt); Draw(); };
                var info = new VerticalStackLayout { VerticalOptions = LayoutOptions.Center, Children = {
                    new Label { Text = t.Title, FontAttributes = FontAttributes.Bold, TextColor = t.Done ? T.Muted : Colors.White, TextDecorations = t.Done ? TextDecorations.Strikethrough : TextDecorations.None },
                    new Label { Text = $"{t.When.ToString(Store.TimeFmt)} · {t.Category}{(t.Subject != "" ? " · " + t.Subject : "")}{(t.Remind ? "  🔔" : "")}", FontSize = 12, TextColor = T.Muted } } };
                var row = new Grid { ColumnSpacing = 10, ColumnDefinitions = { new(5), new(GridLength.Star), new(GridLength.Auto) } };
                row.Add(new BoxView { Color = c, CornerRadius = 3 }, 0); row.Add(info, 1); row.Add(cb, 2);
                var card = T.Box(row, T.Item, 10, 12);
                info.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Go(tt, null)) });
                col.Add(card);
            }
            days.Add(T.Box(col, T.Card, 14, 18, today ? T.Accent : T.Edge));
        }
    }
}

public class TaskPage : ContentPage
{
    readonly TaskItem task;
    readonly Entry title = new() { Placeholder = "What needs to be done?" }, subject = new() { Placeholder = "Subject / detail (optional)" };
    readonly Editor notes = new() { Placeholder = "Notes (optional)", HeightRequest = 100 };
    readonly DatePicker date = new(); readonly TimePicker time = new() { Format = Store.D.Use24h ? "HH:mm" : "h:mm tt" };
    readonly Picker cat = new() { Title = "Category" };
    readonly Switch remind = new() { OnColor = T.Accent }, done = new() { OnColor = T.Accent };
    readonly Entry amount = new() { Keyboard = Keyboard.Numeric, WidthRequest = 70 };
    readonly Picker unit = new() { ItemsSource = Store.Units, WidthRequest = 120 };

    public TaskPage(TaskItem t, DateTime? day)
    {
        task = t; Title = t == null ? "New task" : "Edit task"; BackgroundColor = T.Bg;
        cat.ItemsSource = Store.D.Categories.Select(c => c.Name).ToList();
        var x = t ?? new TaskItem { When = (day ?? DateTime.Today).AddHours(12), Category = Store.D.Categories.FirstOrDefault()?.Name ?? "",
            Remind = Store.D.DefRemind, Amount = Store.D.DefAmount, Unit = Store.D.DefUnit };
        title.Text = x.Title; subject.Text = x.Subject; notes.Text = x.Notes; date.Date = x.When.Date; time.Time = x.When.TimeOfDay;
        cat.SelectedItem = x.Category; remind.IsToggled = x.Remind; done.IsToggled = x.Done; amount.Text = x.Amount.ToString(); unit.SelectedItem = x.Unit;
        var lay = new VerticalStackLayout { Spacing = 6, Padding = 16, Children = {
            T.L("TASK"), title, T.L("CATEGORY"), cat, T.L("SUBJECT"), subject, T.L("DUE"), date, time, T.L("REMINDER"),
            new HorizontalStackLayout { Spacing = 8, Children = { new Label { Text = "Remind me", VerticalOptions = LayoutOptions.Center }, remind, amount, unit, new Label { Text = "before", VerticalOptions = LayoutOptions.Center } } },
            T.L("NOTES"), notes,
            new HorizontalStackLayout { Spacing = 8, Margin = new Thickness(0, 8), Children = { new Label { Text = "Done", VerticalOptions = LayoutOptions.Center }, done } },
            new HorizontalStackLayout { Spacing = 8, Children = { T.Btn("Cancel", () => Navigation.PopAsync()), T.Btn("Save", async () => await Save(), true) } } } };
        if (t != null) lay.Add(T.Btn("Delete task", () => { Notifier.Cancel(global::Android.App.Application.Context, t.Id); Store.D.Tasks.Remove(t); Store.Save(); Navigation.PopAsync(); }));
        Content = new ScrollView { Content = lay };
    }

    async Task Save()
    {
        if (string.IsNullOrWhiteSpace(title.Text)) { await DisplayAlert("Oops", "Give it a title", "OK"); return; }
        var t = task;
        if (t == null) { t = new TaskItem { Id = Random.Shared.Next(1, 900000) }; Store.D.Tasks.Add(t); }
        t.Title = title.Text; t.Subject = subject.Text ?? ""; t.Notes = notes.Text ?? "";
        t.When = (date.Date + time.Time) ?? DateTime.Today.AddHours(12);
        t.Category = cat.SelectedItem as string ?? ""; t.Remind = remind.IsToggled; t.Done = done.IsToggled;
        t.Amount = int.TryParse(amount.Text, out var a) ? a : 1; t.Unit = unit.SelectedItem as string ?? "hours";
        Store.Save();
        var msg = await Store.Schedule(t);
        if (msg != null) await DisplayAlert("Reminder", msg, "OK");
        await Navigation.PopAsync();
    }
}

public class CategoriesPage : ContentPage
{
    readonly VerticalStackLayout list = new() { Spacing = 8 };
    readonly Entry name = new() { Placeholder = "New category name" }, hex = new() { Placeholder = "or custom color like #FF8800" };
    readonly Picker color = new() { Title = "Color", ItemsSource = Store.Palette.Keys.ToList() };
    public CategoriesPage()
    {
        Title = "Categories"; BackgroundColor = T.Bg;
        var add = T.Btn("Add category", () =>
        {
            if (string.IsNullOrWhiteSpace(name.Text) || Store.D.Categories.Any(c => c.Name == name.Text)) return;
            var col = Store.ValidHex(hex.Text ?? "") ? hex.Text : Store.Palette[color.SelectedItem as string ?? "Purple"];
            Store.D.Categories.Add(new Category { Name = name.Text, Color = col }); Store.Save(); name.Text = ""; hex.Text = ""; Draw();
        }, true);
        Content = new ScrollView { Content = new VerticalStackLayout { Padding = 16, Spacing = 8, Children = {
            new Label { Text = "Tap a category to rename or recolor it", TextColor = T.Muted }, list, T.L("NEW CATEGORY"), name, color, hex, add } } };
        Draw();
    }
    void Draw()
    {
        list.Clear();
        foreach (var c in Store.D.Categories.ToList())
        {
            var card = T.Box(new Label { Text = c.Name, TextColor = Colors.Black, FontAttributes = FontAttributes.Bold }, Color.FromArgb(c.Color), 12);
            card.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () =>
            {
                var n = await DisplayPromptAsync("Rename", "Category name", initialValue: c.Name);
                if (string.IsNullOrWhiteSpace(n)) return;
                var h = await DisplayPromptAsync("Color", "Hex color (e.g. #8B7CF6)", initialValue: c.Color);
                foreach (var t in Store.D.Tasks.Where(t => t.Category == c.Name)) t.Category = n;
                c.Name = n; if (h != null && Store.ValidHex(h)) c.Color = h; Store.Save(); Draw();
            }) });
            var row = new Grid { ColumnSpacing = 8, ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) } };
            row.Add(card, 0); row.Add(T.Btn("Remove", () => { Store.D.Categories.Remove(c); Store.Save(); Draw(); }), 1);
            list.Add(row);
        }
    }
}

public class SettingsPage : ContentPage
{
    static View Row(string t, View v) => new HorizontalStackLayout { Spacing = 8, Children = { new Label { Text = t, VerticalOptions = LayoutOptions.Center }, v } };
    public SettingsPage()
    {
        Title = "Settings"; BackgroundColor = T.Bg;
        var sun = new Switch { IsToggled = Store.D.WeekStartSunday, OnColor = T.Accent }; sun.Toggled += (s, e) => { Store.D.WeekStartSunday = e.Value; Store.Save(); };
        var h24 = new Switch { IsToggled = Store.D.Use24h, OnColor = T.Accent }; h24.Toggled += (s, e) => { Store.D.Use24h = e.Value; Store.Save(); };
        var rem = new Switch { IsToggled = Store.D.DefRemind, OnColor = T.Accent }; rem.Toggled += (s, e) => { Store.D.DefRemind = e.Value; Store.Save(); };
        var amt = new Entry { Keyboard = Keyboard.Numeric, Text = Store.D.DefAmount.ToString(), WidthRequest = 70 };
        amt.TextChanged += (s, e) => { if (int.TryParse(e.NewTextValue, out var a)) { Store.D.DefAmount = a; Store.Save(); } };
        var unit = new Picker { ItemsSource = Store.Units, SelectedItem = Store.D.DefUnit, WidthRequest = 120 };
        unit.SelectedIndexChanged += (s, e) => { Store.D.DefUnit = unit.SelectedItem as string ?? "hours"; Store.Save(); };
        Content = new ScrollView { Content = new VerticalStackLayout { Spacing = 14, Padding = 16, Children = {
            Row("Week starts on Sunday", sun), Row("24-hour clock", h24), Row("Reminder on for new tasks", rem),
            new Label { Text = "Default reminder before task:", TextColor = T.Muted }, new HorizontalStackLayout { Spacing = 8, Children = { amt, unit } },
            T.Btn("Open Android notification settings", () => Notifier.OpenSettings(global::Android.App.Application.Context)),
            T.Btn("Send test notification (10s)", async () => await DisplayAlert("Test", await Store.Test(), "OK"), true) } } };
    }
}
