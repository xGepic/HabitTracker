using Microsoft.JSInterop;
using System.Globalization;
using Habitan.Core;

namespace Habitan.App.Components;

/// <summary>Presentation helpers shared by the screens: wording, numbers, tile classes.</summary>
public static class Ui
{
    public static readonly CultureInfo En = CultureInfo.GetCultureInfo("en-GB");

    public static readonly (string Id, string Label)[] Icons =
    [
        ("flame", "Flame"), ("droplet", "Droplet"), ("dumbbell", "Dumbbell"), ("book-open", "Book"),
        ("brain", "Mind"), ("coffee", "Coffee"), ("wallet", "Wallet"), ("cigarette-off", "No smoking"),
    ];

    public static string Num(decimal n) => Math.Round(n, 2).ToString("0.##", CultureInfo.InvariantCulture);

    public static decimal? ParseAmount(string? s) =>
        decimal.TryParse(s?.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : null;

    public static string Adjective(Period p) => p switch { Period.Day => "Daily", Period.Week => "Weekly", _ => "Monthly" };

    public static string StreakUnit(Period p, int n) => (p switch { Period.Day => "day", Period.Week => "week", _ => "month" }) + (n == 1 ? "" : "s");

    /// <summary>"today", "this week", or for a past Period "on Friday", "that week", "in November".</summary>
    public static string PeriodWord(HabitProgress h, DateOnly today)
    {
        var current = h.PeriodStart <= today && today <= h.PeriodEnd;
        return h.Habit.Period switch
        {
            Period.Day => current ? "today" : "on " + h.PeriodStart.ToString("dddd", En),
            Period.Week => current ? "this week" : "that week",
            _ => current ? "this month" : "in " + h.PeriodStart.ToString("MMMM", En),
        };
    }

    /// <summary>A Build Habit with a Goal of 1 is a simple checkbox.</summary>
    public static bool IsCheckbox(HabitProgress h) => !h.IsBreak && h.Amount == 1;

    public static string Meta(HabitProgress h, DateOnly today)
    {
        var w = PeriodWord(h, today);
        if (h.IsBreak)
        {
            if (h.Amount == 0) return h.Progress == 0 ? $"None {w}" : $"{Num(h.Progress)} {w} · limit is none";
            return h.State == PeriodState.Unmet
                ? $"{Num(h.Progress)} {w} · over the limit of {Num(h.Amount)}"
                : $"{Num(h.Progress)} of at most {Num(h.Amount)} {w} · {Num(h.Remaining)} more allowed";
        }
        if (IsCheckbox(h)) return h.State == PeriodState.Met ? $"Done {w}" : $"Not yet {w}";
        return $"{Num(h.Progress)} of {Num(h.Amount)} {h.Unit} {w}";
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

    /// <summary>Restyles the whole app: habitan.css keys every accent colour off data-accent on the html element.</summary>
    public static async Task ApplyAccent(IJSRuntime js, Accent a)
    {
        try { await js.InvokeVoidAsync("setAccent", a.ToString().ToLowerInvariant()); }
        catch (JSException) { } // the page is going away; the next start applies it again
    }
}
