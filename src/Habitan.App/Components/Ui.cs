using Microsoft.JSInterop;
using System.Globalization;
using Habitan.Core;

namespace Habitan.App.Components;

/// <summary>Presentation helpers shared by the screens: wording, numbers, tile classes.</summary>
public static class Ui
{
    // ---- language (ticket 17) ----

    /// <summary>The language every screen renders in; only MainLayout sets it, from the Tracker, on start and on every change.</summary>
    public static Language Lang { get; private set; }
    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("en-GB");

    public static void SetLanguage(Language language)
    {
        (Lang, Culture) = (language, CultureInfo.GetCultureInfo(language == Language.German ? "de-AT" : "en-GB"));
    }

    /// <summary>A UI text in the current language. Keys are the English text; German lives in Core's <see cref="German"/>.</summary>
    public static string T(string english) =>
        Lang == Language.German && German.Texts.TryGetValue(english, out var de) ? de : english;

    public static string T(string english, params object?[] args) => string.Format(Culture, T(english), args);

    public static (string Id, string Label)[] Icons =>
    [
        ("flame", T("Flame")), ("droplet", T("Droplet")), ("dumbbell", T("Dumbbell")), ("book-open", T("Book")),
        ("brain", T("Mind")), ("coffee", T("Coffee")), ("wallet", T("Wallet")), ("cigarette-off", T("No smoking")),
        ("moon", T("Sleep")), ("utensils", T("Food")), ("footprints", T("Running")), ("music", T("Music")),
        ("sparkles", T("Cleaning")), ("graduation-cap", T("Learning")), ("heart", T("Heart")), ("sprout", T("Plant")),
        ("sun", T("Sun")), ("smartphone", T("Phone")), ("bike", T("Bike")), ("pill", T("Medication")),
    ];

    public static string GlazeName(string glaze) => glaze switch
    {
        "slate" => T("Slate"), "jade" => T("Jade"), "moss" => T("Moss"), "ochre" => T("Ochre"),
        "teal" => T("Teal"), "plum" => T("Plum"), "graphite" => T("Graphite"),
        "indigo" => T("Indigo"), "rose" => T("Rose"), "red" => T("Red"), "sky" => T("Sky"), "periwinkle" => T("Periwinkle"),
        "lavender" => T("Lavender"), "pink" => T("Pink"), "coral" => T("Coral"), "yellow" => T("Yellow"), "lime" => T("Lime"),
        "mint" => T("Mint"), "aqua" => T("Aqua"), "sand" => T("Sand"), _ => glaze,
    };

    public static string Name(Direction d) => d == Direction.Build ? T("Build") : T("Break");

    public static string Num(decimal n) => Math.Round(n, 2).ToString("0.##", Culture);

    public static string Adjective(Period p) => p switch { Period.Day => T("Daily"), Period.Week => T("Weekly"), _ => T("Monthly") };

    public static string StreakUnit(Period p, int n) => (p, n == 1) switch
    {
        (Period.Day, true) => T("day"), (Period.Day, false) => T("days"),
        (Period.Week, true) => T("week"), (Period.Week, false) => T("weeks"),
        (_, true) => T("month"), _ => T("months"),
    };

    /// <summary>"today", "this week", or for a past Period "on Friday", "that week", "in November".</summary>
    public static string PeriodWord(HabitProgress h, DateOnly today)
    {
        var current = h.PeriodStart <= today && today <= h.PeriodEnd;
        return h.Habit.Period switch
        {
            Period.Day => current ? T("today") : T("on {0}", h.PeriodStart.ToString("dddd", Culture)),
            Period.Week => current ? T("this week") : T("that week"),
            _ => current ? T("this month") : T("in {0}", h.PeriodStart.ToString("MMMM", Culture)),
        };
    }

    public static string Meta(HabitProgress h, DateOnly today)
    {
        var w = PeriodWord(h, today);
        if (h.State == PeriodState.Paused) return T("Paused {0}", w);
        if (h.IsBreak)
        {
            if (h.Amount == 0) return h.Progress == 0 ? T("None {0}", w) : T("{0} {1}, limit is none", Num(h.Progress), w);
            return h.State == PeriodState.Unmet
                ? T("{0} {1}, over the limit of {2}", Num(h.Progress), w, Num(h.Amount))
                : T("{0} of at most {1} {2}, {3} more allowed", Num(h.Progress), Num(h.Amount), w, Num(h.Remaining));
        }
        if (h.IsCheckbox) return h.State == PeriodState.Met ? T("Done {0}", w) : T("Not yet {0}", w);
        var meta = T("{0} of {1} {2} {3}", Num(h.Progress), Num(h.Amount), Unit(h.Unit), w);
        if (h.Eased) return T("{0}, two-minute version", meta);
        return h.State == PeriodState.Met && h.Stretch is { } s && !h.Stretched ? T("{0}, stretch {1}", meta, Num(s)) : meta;
    }

    /// <summary>What the toast says after a Check-in: the Streak milestone it reached (ticket 44), or what was logged.</summary>
    public static string Logged(HabitProgress h, decimal? amount, int? milestone)
    {
        var (n, unit) = (Num(amount ?? h.Habit.Step), Unit(h.Unit));
        return milestone is { } m ? T("{2}: {0} {1} in a row", m, StreakUnit(h.Habit.Period, m), h.Name)
            : h.IsBreak ? T("{2}: logged {0} {1}", n, unit, h.Name) : T("{2}: added {0} {1}", n, unit, h.Name);
    }

    public static string Glaze(Habit h) => $"var(--g-{h.Glaze})";

    /// <summary>Fill level for the tile and ring.</summary>
    public static string Pct(HabitProgress h) =>
        (h.IsBreak ? 0 : Math.Min(h.Progress / h.Amount, 1) * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";

    public static string TileClass(HabitProgress h, bool firing = false) => string.Join(' ', new[]
    {
        "tile",
        h.State == PeriodState.Paused ? "paused" : null,
        h.IsBreak ? "brk" : h.Habit.Style == DisplayStyle.Ring ? "dish" : null,
        h.IsBreak ? (h.State == PeriodState.Unmet ? "over" : "met")
            : h.State == PeriodState.Met ? (h.Habit.Style == DisplayStyle.Ring ? "met" : "met full") : null,
        !h.IsBreak && h.Progress == 0 ? "empty" : null,
        firing ? "firing" : null,
        h.Eased ? "eased" : null,                       // ticket 48: a Bad day's thinner glaze
        h.Mended && h.State == PeriodState.Met ? "mended" : null, // ticket 50: the kintsugi seam
        h.Stretched ? "gold" : null,                    // ticket 53
    }.Where(c => c != null));

    /// <summary>A heat-map cell's extra classes: kintsugi seam, gold Stretch, thinner Bad-day glaze.</summary>
    public static string CellExtras(HeatCell c) =>
        $"{(c.Mended ? "mended" : "")} {(c.Stretched ? "gold" : "")} {(c.Eased ? "eased" : "")}".Trim();

    /// <summary>
    /// The Implementation intention's when and where (ticket 49), as typed: "at 7:00 in the kitchen". Null when neither is set.
    /// </summary>
    public static string? Plan(Habit h) => string.Join(' ', new[] { h.Cue, h.Place }.Where(x => x != null)) is { Length: > 0 } s ? s : null;

    /// <summary>Today lists only what is still open. A choice per device (a small phone, a wide PC), so it lives in Preferences, not the synced log.</summary>
    public static bool HideDone
    {
        get => Preferences.Default.Get("hide-done", false);
        set => Preferences.Default.Set("hide-done", value);
    }

    /// <summary>Today shows its Habits as a grid of tiles, not a list. Per device, like <see cref="HideDone"/>.</summary>
    public static bool Grid
    {
        get => Preferences.Default.Get("grid", false);
        set => Preferences.Default.Set("grid", value);
    }


    /// <summary>The five-step ramp: 0 is empty, 4 only when the Goal is reached.</summary>
    public static int Level(decimal intensity) => intensity <= 0 ? 0 : intensity >= 1 ? 4 : (int)Math.Ceiling(intensity * 3);

    /// <summary>Dots style: (dots shown, dots filled), at most 12.</summary>
    public static (int Count, int On) Dots(HabitProgress h)
    {
        if (h.IsBreak)
        {
            var on = (int)Math.Min(Math.Ceiling(h.Progress), 12);
            return ((int)Math.Min(Math.Max(Math.Ceiling(h.Amount), on), 12), on);
        }
        var n = (int)Math.Min(Math.Ceiling(h.Amount), 12);
        return (n, (int)Math.Floor(Math.Min(h.Progress / h.Amount, 1) * n));
    }

    /// <summary>The Moods from good to bad, as the Journal's day row shows them.</summary>
    public static readonly Mood[] Faces = [Mood.Great, Mood.Good, Mood.Okay, Mood.Bad, Mood.Awful];

    public static string Face(Mood m) => m switch { Mood.Great => "😄", Mood.Good => "🙂", Mood.Okay => "😐", Mood.Bad => "🙁", _ => "😢" };

    /// <summary>A unit as shown: the app's own default units are translated, a unit the user typed is shown as typed.</summary>
    public static string Unit(string unit) => unit is "time" or "times" ? T(unit) : unit;

    public static string MoodName(Mood m) => m switch { Mood.Great => T("Great"), Mood.Good => T("Good"), Mood.Okay => T("Okay"), Mood.Bad => T("Bad"), _ => T("Awful") };

    /// <summary>An average Mood (1-5) as the nearest Mood.</summary>
    public static Mood NearestMood(double average) => (Mood)(int)Math.Round(average, MidpointRounding.AwayFromZero);

    /// <summary>Applies the accent, language and theme to the page; the page also remembers accent and theme for the next start.</summary>
    public static async Task ApplyLook(IJSRuntime js, Tracker t)
    {
        try { await js.InvokeVoidAsync("setLook", t.Accent.ToString().ToLowerInvariant(), Lang == Language.German ? "de" : "en", t.Theme.ToString().ToLowerInvariant()); }
        catch (JSException) { } // the page is going away; the next start applies it again
        // Behind Android's system bars the native page shows (MainPage.xaml): it takes the theme's panel colour, untinted.
        if (Application.Current?.Windows is [{ Page: { } page }, ..])
        {
            var (light, dark) = (Color.FromArgb("#F7F9F8"), Color.FromArgb("#15181A"));
            if (t.Theme == Theme.Automatic) page.SetAppThemeColor(VisualElement.BackgroundColorProperty, light, dark);
            else page.BackgroundColor = t.Theme == Theme.Dark ? dark : light;
        }
    }
}
