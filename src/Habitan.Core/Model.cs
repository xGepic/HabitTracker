namespace Habitan.Core;

/// <summary>"Now" in the device's local time. Injected so tests can move the day.</summary>
public interface IClock { DateTime Now { get; } }

public sealed class SystemClock : IClock { public DateTime Now => DateTime.Now; }

public enum Direction { Build, Break }

public enum Period { Day, Week, Month }

/// <summary>How a Habit shows its Progress on the main list.</summary>
public enum DisplayStyle { Tile, Ring, Dots, MiniMap }

/// <summary>The kiln set: glazes a Build Habit may take. Break Habits are always oxblood.</summary>
public static class Glazes
{
    public const string Break = "oxblood";
    public static readonly IReadOnlyList<string> Kiln = ["slate", "jade", "moss", "ochre", "teal", "plum", "graphite"];
}

/// <summary>
/// Build: InProgress until Met, Unmet once ended short. Break: OnTrack while within the Limit, Met once ended within it,
/// Unmet as soon as it goes over. Paused: a Period touching a Pause that isn't Met; it counts neither for nor against.
/// </summary>
public enum PeriodState { InProgress, OnTrack, Met, Unmet, Paused }

/// <summary>Days on which a Habit, or every Habit when <paramref name="HabitId"/> is null, is not judged.</summary>
public sealed record Pause(Guid Id, Guid? HabitId, DateOnly From, DateOnly To)
{
    public bool Covers(DateOnly start, DateOnly end) => From <= end && To >= start;
}

/// <summary>One Habit's week: Periods Met out of those judged (ended, or already Met; Paused ones aren't judged).</summary>
public sealed record HabitScore(Habit Habit, int Met, int Judged)
{
    public double Rate => (double)Met / Judged;
}

/// <summary>
/// A week at a glance: Periods Met out of judged across daily and weekly Habits, the average Mood, and the strongest and
/// weakest Habit. <see cref="Weakest"/> is null when every Habit was fully Met.
/// </summary>
public sealed record WeekReview(DateOnly Start, int Met, int Judged, double? Mood, int MoodDays, HabitScore? Best, HabitScore? Weakest)
{
    public double? Rate => Judged == 0 ? null : (double)Met / Judged;
}

/// <summary>A Habit's record so far: its Streak and best Streak, and its Check-ins in all, this calendar month and last.</summary>
public sealed record HabitStats(int Streak, int BestStreak, int CheckIns, decimal Total, decimal ThisMonth, decimal LastMonth);

/// <summary>The average Mood on one weekday, over every day with a Mood; null when there is none yet.</summary>
public sealed record WeekdayMood(DayOfWeek Day, double? Average, int Days);

public sealed record Habit(Guid Id, string Name, Direction Direction, Period Period, string Unit, decimal Step, DateOnly Created,
    string? Cue, string Icon, string Glaze, DisplayStyle Style, Guid? GroupId, int Order, DateOnly? Archived = null);

/// <summary>The app's accent glaze, set in Settings.</summary>
public enum Accent { Cobalt, Jade, Amber }

/// <summary>Light or dark wall, set in Settings; Automatic follows the device.</summary>
public enum Theme { Light, Dark, Automatic }

public enum Rating { Positive, Neutral, Negative }

/// <summary>An existing behaviour on the Scorecard, honestly rated.</summary>
public sealed record ScorecardEntry(Guid Id, string Text, Rating Rating, int Order);

public sealed record ArchivedHabit(Habit Habit, int CheckIns);

/// <summary>A named, ordered section of Habits.</summary>
public sealed record Group(Guid Id, string Name, int Order);

/// <summary>A Goal (Build) or Limit (Break) in force from the Period starting at <paramref name="From"/>.</summary>
public sealed record GoalVersion(Guid HabitId, decimal Amount, DateOnly From);

/// <summary>One Period of a Habit's heat map. Build: <see cref="Intensity"/> is Progress over the Goal in force, capped at 1. Break: <see cref="Over"/> the Limit or within it.</summary>
public sealed record HeatCell(DateOnly PeriodStart, decimal Intensity, bool Over, bool Current, PeriodState State);

/// <summary>One Period of an overall heat map: the share of eligible Habits Met, or null when none were eligible.</summary>
public sealed record OverallCell(DateOnly PeriodStart, decimal? Share, bool Current);

public sealed record CheckIn(Guid Id, Guid HabitId, DateOnly Date, decimal Amount, string? Note, DateTime RecordedAt);

/// <summary>What the Habit editor sends, for a new Habit or an edit. <see cref="Amount"/> is the Goal or Limit.</summary>
public sealed record NewHabit(string Name, decimal Amount, string Unit, decimal Step = 1, Direction Direction = Direction.Build, Period Period = Period.Day,
    string? Cue = null, string Icon = "flame", string Glaze = "slate", DisplayStyle Style = DisplayStyle.Tile, Guid? GroupId = null);

/// <summary>A Habit's Progress in one Period. <see cref="Amount"/> is the Goal or Limit in force.</summary>
public sealed record HabitProgress(Habit Habit, decimal Amount, decimal Progress, PeriodState State, DateOnly PeriodStart, DateOnly PeriodEnd)
{
    public Guid Id => Habit.Id;
    public string Name => Habit.Name;
    public string Unit => Habit.Unit;
    public bool IsBreak => Habit.Direction == Direction.Break;
    /// <summary>A Build Habit with a Goal of 1 is a simple checkbox: a tap marks it done or not done.</summary>
    public bool IsCheckbox => !IsBreak && Amount == 1;
    /// <summary>Met, Paused, or for a Break Habit not yet over its Limit.</summary>
    public bool OnTrack => State == PeriodState.Paused || (IsBreak ? State != PeriodState.Unmet : State == PeriodState.Met);
    /// <summary>For a Break Habit: how much is still allowed this Period.</summary>
    public decimal Remaining => Math.Max(0, Amount - Progress);
}

public enum Language { English, German }

/// <summary>How a day felt, picked once per day on the Journal; worst first so the number reads as a score.</summary>
public enum Mood { Awful = 1, Bad, Okay, Good, Great }

/// <summary>A Habit's average Mood on days with a Check-in and on days without, and how many days each rests on.</summary>
public sealed record HabitMood(Habit Habit, double With, int DaysWith, double Without, int DaysWithout)
{
    /// <summary>How much higher the Mood is on logged days (negative: lower).</summary>
    public double Lift => With - Without;

    /// <summary>Half a Mood step or more; smaller differences are noise at a few weeks of data.</summary>
    public bool Clear => Math.Round(Math.Abs(Lift), 6) >= 0.5;
}

/// <summary>Free text about a day. <paramref name="Written"/> is when it was first written; edits keep it.</summary>
public sealed record JournalEntry(Guid Id, DateOnly Date, string Text, DateTime Written);
