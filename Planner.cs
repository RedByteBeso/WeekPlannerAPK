using System.Text.Json;
using Microsoft.Maui.Controls.Shapes;
using Plugin.LocalNotification;
namespace WeekPlanner;

public class Category { public string Name { get; set; } = ""; public string Color { get; set; } = "#888888"; }
public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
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
        new() { Name = "Work", Color = "#3B82F6" }, new() { Name = "School", Color = "#F59E0B" },
        new() { Name = "Hobby", Color = "#10B981" }, new() { Name = "Private", Color = "#EC4899" } };
    public List<TaskItem> Tasks { get; set; } = new();
    public bool WeekStartSunday { get; set; }
    public bool Use24h { get; set; } = true;
    public bool DefRemind { get; set; } = true;
    public int DefAmount { get; set; } = 3;
    public string DefUnit { get; set; } = "hours";
}

public static class Store
{
    static string P => System.IO.Path.Combine(FileSystem.AppDataDirectory, "planner.json");
    public static Data D = Load();
    static Data Load() { try { return JsonSerializer.Deserialize<Data>(File.ReadAllText(P)) ?? new(); } catch { return new(); } }
    public static void Save() => File.WriteAllText(P, JsonSerializer.Serialize(D));
    public static string TimeFmt => D.Use24h ? "HH:mm" : "h:mm tt";
    public static Color ColorOf(string cat) => Color.FromArgb(D.Categories.FirstOrDefault(c => c.Name == cat)?.Color ?? "#888888");
    public static bool ValidHex(string h) { try { Color.FromArgb(h); return h.StartsWith("#"); } catch { return false; } }
    public static readonly Dictionary<string, string> Palette = new() {
        ["Blue"] = "#3B82F6", ["Green"] = "#10B981", ["Orange"] = "#F59E0B", ["Pink"] = "#EC4899",
        ["Purple"] = "#8B5CF6", ["Red"] = "#EF4444", ["Teal"] = "#14B8A6", ["Gray"] = "#6B7280" };
    public static readonly string[] Units = { "minutes", "hours", "days" };

    public static async void Schedule(TaskItem t)
    {
        LocalNotificationCenter.Current.Cancel(t.Id);
        if (!t.Remind || t.Done) return;
        var span = t.Unit == "days" ? TimeSpan.FromDays(t.Amount) : t.Unit == "hours" ? TimeSpan.FromHours(t.Amount) : TimeSpan.FromMinutes(t.Amount);
        var at = t.When - span;
        if (at <= DateTime.Now) return;
        await LocalNotificationCenter.Current.Show(new NotificationRequest {
            NotificationId = t.Id, Title = t.Title,
            Description = $"{t.Category} • {t.When.ToString("ddd d MMM " + TimeFmt)}",
            Schedule = new NotificationRequestSchedule { NotifyTime = at } });
    }
}

public class MainPage : ContentPage
{
    DateTime weekStart = DateTime.Today;
    readonly VerticalStackLayout days = new() { Spacing = 8, Padding = 12 };
    readonly Label title = new() { FontAttributes = FontAttributes.Bold, FontSize = 18, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    static DateTime WeekOf(DateTime d) { int s = Store.D.WeekStartSunday ? 0 : 1; return d.Date.AddDays(-(((int)d.DayOfWeek - s + 7) % 7)); }

    public MainPage()
    {
        Title = "Week Planner";
        var prev = new Button { Text = "◀" }; prev.Clicked += (s, e) => { weekStart = weekStart.AddDays(-7); Draw(); };
        var next = new Button { Text = "▶" }; next.Clicked += (s, e) => { weekStart = weekStart.AddDays(7); Draw(); };
        var add = new Button { Text = "+ Task" }; add.Clicked += async (s, e) => await Navigation.PushAsync(new TaskPage(null, DateTime.Today));
        var cats = new Button { Text = "Categories" }; cats.Clicked += async (s, e) => await Navigation.PushAsync(new CategoriesPage());
        var set = new Button { Text = "Settings" }; set.Clicked += async (s, e) => await Navigation.PushAsync(new SettingsPage());
        var bar = new Grid { Padding = 8, ColumnDefinitions = { new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto) } };
        bar.Add(prev, 0); bar.Add(title, 1); bar.Add(next, 2);
        var row2 = new HorizontalStackLayout { Spacing = 8, Padding = new Thickness(8, 0), Children = { add, cats, set } };
        var grid = new Grid { RowDefinitions = { new(GridLength.Auto), new(GridLength.Auto), new(GridLength.Star) } };
        grid.Add(bar, 0, 0); grid.Add(row2, 0, 1); grid.Add(new ScrollView { Content = days }, 0, 2);
        Content = grid;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing(); Draw();
        try { if (!await LocalNotificationCenter.Current.AreNotificationsEnabled()) await LocalNotificationCenter.Current.RequestNotificationPermission(); } catch { }
    }

    void Draw()
    {
        weekStart = WeekOf(weekStart);
        days.Clear();
        title.Text = $"{weekStart:d MMM} – {weekStart.AddDays(6):d MMM yyyy}";
        for (int i = 0; i < 7; i++)
        {
            var d = weekStart.AddDays(i);
            var head = new Label { Text = d.ToString("dddd d MMM"), FontAttributes = FontAttributes.Bold, FontSize = 16,
                TextColor = d == DateTime.Today ? Colors.OrangeRed : null, Margin = new Thickness(0, 8, 0, 0) };
            head.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => await Navigation.PushAsync(new TaskPage(null, d))) });
            days.Add(head);
            foreach (var t in Store.D.Tasks.Where(x => x.When.Date == d).OrderBy(x => x.When))
            {
                var tt = t;
                var lbl = new Label { Text = $"{(t.Done ? "✓ " : "")}{t.When.ToString(Store.TimeFmt)}  {t.Title}{(t.Remind ? "  🔔" : "")}",
                    TextColor = Colors.White, TextDecorations = t.Done ? TextDecorations.Strikethrough : TextDecorations.None };
                var card = new Border { BackgroundColor = Store.ColorOf(t.Category), Padding = 10, StrokeShape = new RoundRectangle { CornerRadius = 8 }, Content = lbl };
                card.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () => await Navigation.PushAsync(new TaskPage(tt, null))) });
                days.Add(card);
            }
        }
    }
}

public class TaskPage : ContentPage
{
    readonly TaskItem task;
    readonly Entry title = new() { Placeholder = "Title" };
    readonly Editor notes = new() { Placeholder = "Notes", HeightRequest = 90 };
    readonly DatePicker date = new(); readonly TimePicker time = new() { Format = Store.D.Use24h ? "HH:mm" : "h:mm tt" };
    readonly Picker cat = new() { Title = "Category" };
    readonly Switch remind = new(); readonly Switch done = new();
    readonly Entry amount = new() { Keyboard = Keyboard.Numeric, WidthRequest = 70 };
    readonly Picker unit = new() { ItemsSource = Store.Units, WidthRequest = 120 };

    public TaskPage(TaskItem t, DateTime? day)
    {
        task = t; Title = t == null ? "New task" : "Edit task";
        cat.ItemsSource = Store.D.Categories.Select(c => c.Name).ToList();
        var x = t ?? new TaskItem { When = (day ?? DateTime.Today).AddHours(12), Category = Store.D.Categories.FirstOrDefault()?.Name ?? "",
            Remind = Store.D.DefRemind, Amount = Store.D.DefAmount, Unit = Store.D.DefUnit };
        title.Text = x.Title; notes.Text = x.Notes; date.Date = x.When.Date; time.Time = x.When.TimeOfDay;
        cat.SelectedItem = x.Category; remind.IsToggled = x.Remind; done.IsToggled = x.Done;
        amount.Text = x.Amount.ToString(); unit.SelectedItem = x.Unit;

        var save = new Button { Text = "Save" }; save.Clicked += async (s, e) => await Save();
        var layout = new VerticalStackLayout { Spacing = 8, Padding = 16, Children = {
            title, notes, new Label { Text = "Date" }, date, new Label { Text = "Time" }, time, cat,
            new HorizontalStackLayout { Spacing = 8, Children = { new Label { Text = "Remind me", VerticalOptions = LayoutOptions.Center }, remind } },
            new HorizontalStackLayout { Spacing = 8, Children = { amount, unit, new Label { Text = "before", VerticalOptions = LayoutOptions.Center } } },
            new HorizontalStackLayout { Spacing = 8, Children = { new Label { Text = "Done", VerticalOptions = LayoutOptions.Center }, done } },
            save } };
        if (t != null)
        {
            var del = new Button { Text = "Delete", BackgroundColor = Colors.Red, TextColor = Colors.White };
            del.Clicked += async (s, e) => { LocalNotificationCenter.Current.Cancel(t.Id); Store.D.Tasks.Remove(t); Store.Save(); await Navigation.PopAsync(); };
            layout.Add(del);
        }
        Content = new ScrollView { Content = layout };
    }

    async Task Save()
    {
        if (string.IsNullOrWhiteSpace(title.Text)) { await DisplayAlert("Oops", "Give it a title", "OK"); return; }
        var t = task;
        if (t == null) { t = new TaskItem { Id = Random.Shared.Next(1, int.MaxValue) }; Store.D.Tasks.Add(t); }
        t.Title = title.Text; t.Notes = notes.Text ?? ""; t.When = (date.Date + time.Time) ?? DateTime.Today.AddHours(12);
        t.Category = cat.SelectedItem as string ?? ""; t.Remind = remind.IsToggled; t.Done = done.IsToggled;
        t.Amount = int.TryParse(amount.Text, out var a) ? a : 3; t.Unit = unit.SelectedItem as string ?? "hours";
        Store.Save(); Store.Schedule(t);
        await Navigation.PopAsync();
    }
}

public class CategoriesPage : ContentPage
{
    readonly VerticalStackLayout list = new() { Spacing = 6, Padding = 16 };
    readonly Entry name = new() { Placeholder = "New category name" };
    readonly Picker color = new() { Title = "Color", ItemsSource = Store.Palette.Keys.ToList() };
    readonly Entry hex = new() { Placeholder = "or custom color like #FF8800" };

    public CategoriesPage()
    {
        Title = "Categories";
        var add = new Button { Text = "Add" };
        add.Clicked += (s, e) =>
        {
            if (string.IsNullOrWhiteSpace(name.Text) || Store.D.Categories.Any(c => c.Name == name.Text)) return;
            var col = Store.ValidHex(hex.Text ?? "") ? hex.Text : Store.Palette[color.SelectedItem as string ?? "Gray"];
            Store.D.Categories.Add(new Category { Name = name.Text, Color = col });
            Store.Save(); name.Text = ""; hex.Text = ""; Draw();
        };
        Content = new ScrollView { Content = new VerticalStackLayout { Children = {
            new Label { Text = "Tap a category to rename or recolor it", Margin = new Thickness(16, 8, 16, 0) }, list,
            new VerticalStackLayout { Padding = 16, Spacing = 6, Children = { name, color, hex, add } } } } };
        Draw();
    }

    void Draw()
    {
        list.Clear();
        foreach (var c in Store.D.Categories.ToList())
        {
            var del = new Button { Text = "Remove" };
            del.Clicked += (s, e) => { Store.D.Categories.Remove(c); Store.Save(); Draw(); };
            var card = new Border { BackgroundColor = Color.FromArgb(c.Color), Padding = 10, StrokeShape = new RoundRectangle { CornerRadius = 8 }, Content = new Label { Text = c.Name, TextColor = Colors.White } };
            card.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(async () =>
            {
                var n = await DisplayPromptAsync("Rename", "Category name", initialValue: c.Name);
                if (string.IsNullOrWhiteSpace(n)) return;
                var h = await DisplayPromptAsync("Color", "Hex color (e.g. #3B82F6)", initialValue: c.Color);
                foreach (var t in Store.D.Tasks.Where(t => t.Category == c.Name)) t.Category = n;
                c.Name = n; if (h != null && Store.ValidHex(h)) c.Color = h;
                Store.Save(); Draw();
            }) });
            var row = new Grid { ColumnDefinitions = { new(GridLength.Star), new(GridLength.Auto) }, ColumnSpacing = 6 };
            row.Add(card, 0); row.Add(del, 1);
            list.Add(row);
        }
    }
}

public class SettingsPage : ContentPage
{
    static View Row(string t, View v) => new HorizontalStackLayout { Spacing = 8, Children = { new Label { Text = t, VerticalOptions = LayoutOptions.Center }, v } };
    public SettingsPage()
    {
        Title = "Settings";
        var sun = new Switch { IsToggled = Store.D.WeekStartSunday }; sun.Toggled += (s, e) => { Store.D.WeekStartSunday = e.Value; Store.Save(); };
        var h24 = new Switch { IsToggled = Store.D.Use24h }; h24.Toggled += (s, e) => { Store.D.Use24h = e.Value; Store.Save(); };
        var rem = new Switch { IsToggled = Store.D.DefRemind }; rem.Toggled += (s, e) => { Store.D.DefRemind = e.Value; Store.Save(); };
        var amt = new Entry { Keyboard = Keyboard.Numeric, Text = Store.D.DefAmount.ToString(), WidthRequest = 70 };
        amt.TextChanged += (s, e) => { if (int.TryParse(e.NewTextValue, out var a)) { Store.D.DefAmount = a; Store.Save(); } };
        var unit = new Picker { ItemsSource = Store.Units, SelectedItem = Store.D.DefUnit, WidthRequest = 120 };
        unit.SelectedIndexChanged += (s, e) => { Store.D.DefUnit = unit.SelectedItem as string ?? "hours"; Store.Save(); };
        Content = new VerticalStackLayout { Spacing = 14, Padding = 16, Children = {
            Row("Week starts on Sunday", sun), Row("24-hour clock", h24),
            Row("Reminder on for new tasks", rem),
            new Label { Text = "Default reminder time before task:" },
            new HorizontalStackLayout { Spacing = 8, Children = { amt, unit } } } };
    }
}
