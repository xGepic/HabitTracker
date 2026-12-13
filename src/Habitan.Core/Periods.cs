namespace Habitan.Core;

/// <summary>Period arithmetic on local dates. Weeks start on Monday; months are calendar months.</summary>
public static class Periods
{
    public static DateOnly Start(Period p, DateOnly day) => p switch
    {
        Period.Day => day,
        Period.Week => day.AddDays(-(((int)day.DayOfWeek + 6) % 7)),
        Period.Month => new DateOnly(day.Year, day.Month, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(p)),
    };

    public static DateOnly End(Period p, DateOnly day) => p switch
    {
        Period.Day => day,
        Period.Week => Start(p, day).AddDays(6),
        Period.Month => Start(p, day).AddMonths(1).AddDays(-1),
        _ => throw new ArgumentOutOfRangeException(nameof(p)),
    };

    /// <summary>Start of the Period after the one containing <paramref name="day"/>.</summary>
    public static DateOnly Next(Period p, DateOnly day) => End(p, day).AddDays(1);

    /// <summary>Monday of the week <paramref name="weeks"/> weeks before the one containing <paramref name="day"/>: where a calendar or heat wall ending this week starts.</summary>
    public static DateOnly WeeksBack(DateOnly day, int weeks) => Start(Period.Week, day).AddDays(-7 * weeks);

    /// <summary>Start of the Period before the one containing <paramref name="day"/>.</summary>
    public static DateOnly Previous(Period p, DateOnly day) => Start(p, Start(p, day).AddDays(-1));
}
