using Microsoft.JSInterop;
using System.Globalization;
using Habitan.Core;

namespace Habitan.App.Components;

/// <summary>Presentation helpers shared by the screens: wording, numbers, tile classes.</summary>
public static class Ui
{
    // ---- language (ticket 17) ----

    /// <summary>The language every screen renders in; MainLayout sets it from the Tracker on start.</summary>
    public static Language Lang { get; private set; }
    public static CultureInfo Culture { get; private set; } = CultureInfo.GetCultureInfo("en-GB");
    /// <summary>Raised on a switch, so the always-mounted layout re-renders too.</summary>
    public static event Action? LanguageChanged;

    public static void SetLanguage(Language language)
    {
        (Lang, Culture) = (language, CultureInfo.GetCultureInfo(language == Language.German ? "de-AT" : "en-GB"));
        LanguageChanged?.Invoke();
    }

    /// <summary>A UI text in the current language. Keys are the English text; German lives in Core's <see cref="German"/>.</summary>
    public static string T(string english) =>
        Lang == Language.German && German.Texts.TryGetValue(english, out var de) ? de : english;

    public static string T(string english, params object?[] args) => string.Format(Culture, T(english), args);

    public static (string Id, string Label)[] Icons =>
    [
        ("flame", T("Flame")), ("droplet", T("Droplet")), ("dumbbell", T("Dumbbell")), ("book-open", T("Book")),
        ("brain", T("Mind")), ("coffee", T("Coffee")), ("wallet", T("Wallet")), ("cigarette-off", T("No smoking")),
    ];

    public static string GlazeName(string glaze) => glaze switch
    {
        "slate" => T("Slate"), "jade" => T("Jade"), "moss" => T("Moss"), "ochre" => T("Ochre"),
        "teal" => T("Teal"), "plum" => T("Plum"), "graphite" => T("Graphite"), _ => glaze,
    };

    public static string Name(Direction d) => d == Direction.Build ? T("Build") : T("Break");

    public static string Num(decimal n) => Math.Round(n, 2).ToString("0.##", Culture);

    public static decimal? ParseAmount(string? s) =>
        decimal.TryParse(s?.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : null;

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

    /// <summary>A Build Habit with a Goal of 1 is a simple checkbox.</summary>
    public static bool IsCheckbox(HabitProgress h) => !h.IsBreak && h.Amount == 1;

    public static string Meta(HabitProgress h, DateOnly today)
    {
        var w = PeriodWord(h, today);
        if (h.IsBreak)
        {
            if (h.Amount == 0) return h.Progress == 0 ? T("None {0}", w) : T("{0} {1} · limit is none", Num(h.Progress), w);
            return h.State == PeriodState.Unmet
                ? T("{0} {1} · over the limit of {2}", Num(h.Progress), w, Num(h.Amount))
                : T("{0} of at most {1} {2} · {3} more allowed", Num(h.Progress), Num(h.Amount), w, Num(h.Remaining));
        }
        if (IsCheckbox(h)) return h.State == PeriodState.Met ? T("Done {0}", w) : T("Not yet {0}", w);
        return T("{0} of {1} {2} {3}", Num(h.Progress), Num(h.Amount), h.Unit, w);
    }

    public static string Glaze(Habit h) => $"var(--g-{h.Glaze})";

    /// <summary>Fill level for the tile and ring.</summary>
    public static string Pct(HabitProgress h) =>
        (h.IsBreak ? 0 : Math.Min(h.Progress / h.Amount, 1) * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";

    public static string TileClass(HabitProgress h, bool firing = false) => string.Join(' ', new[]
    {
        "tile",
        h.IsBreak ? "brk" : h.Habit.Style == DisplayStyle.Ring ? "dish" : null,
        h.IsBreak ? (h.State == PeriodState.Unmet ? "over" : "met")
            : h.State == PeriodState.Met ? (h.Habit.Style == DisplayStyle.Ring ? "met" : "met full") : null,
        !h.IsBreak && h.Progress == 0 ? "empty" : null,
        firing ? "firing" : null,
    }.Where(c => c != null));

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

    /// <summary>
    /// Restyles the whole app: habitan.css keys every accent colour off data-accent on the html element, and lang
    /// tells screen readers which voice to use.
    /// </summary>
    /// <summary>The Moods from good to bad, as the Journal's day row shows them.</summary>
    public static readonly Mood[] Faces = [Mood.Great, Mood.Good, Mood.Okay, Mood.Bad, Mood.Awful];

    public static string Face(Mood m) => m switch { Mood.Great => "😄", Mood.Good => "🙂", Mood.Okay => "😐", Mood.Bad => "🙁", _ => "😢" };

    public static string MoodName(Mood m) => m switch { Mood.Great => T("Great"), Mood.Good => T("Good"), Mood.Okay => T("Okay"), Mood.Bad => T("Bad"), _ => T("Awful") };

    /// <summary>An average Mood (1-5) as the nearest Mood.</summary>
    public static Mood NearestMood(double average) => (Mood)(int)Math.Round(average, MidpointRounding.AwayFromZero);

    /// <summary>Applies the accent, language and theme to the page; the page also remembers accent and theme for the next start.</summary>
    public static async Task ApplyLook(IJSRuntime js, Tracker t)
    {
        try { await js.InvokeVoidAsync("setLook", t.Accent.ToString().ToLowerInvariant(), Lang == Language.German ? "de" : "en", t.Theme.ToString().ToLowerInvariant()); }
        catch (JSException) { } // the page is going away; the next start applies it again
    }
}
