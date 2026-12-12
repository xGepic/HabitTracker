namespace Habitan.Core;

/// <summary>"Now" in the device's local time. Injected so tests can move the day.</summary>
public interface IClock { DateTime Now { get; } }

public sealed class SystemClock : IClock { public DateTime Now => DateTime.Now; }

public enum Direction { Build, Break }

public enum Period { Day, Week, Month }

/// <summary>Build: InProgress until Met, Unmet once ended short. Break: OnTrack while within the Limit, Met once ended within it, Unmet as soon as it goes over.</summary>
public enum PeriodState { InProgress, OnTrack, Met, Unmet }

public sealed record Habit(Guid Id, string Name, Direction Direction, Period Period, string Unit, decimal Step, DateOnly Created);

/// <summary>A Goal (Build) or Limit (Break) in force from the Period starting at <paramref name="From"/>.</summary>
public sealed record GoalVersion(Guid HabitId, decimal Amount, DateOnly From);

public sealed record CheckIn(Guid Id, Guid HabitId, DateOnly Date, decimal Amount, string? Note, DateTime RecordedAt);

public sealed record NewHabit(string Name, decimal Amount, string Unit, decimal Step = 1, Direction Direction = Direction.Build, Period Period = Period.Day);

/// <summary>A Habit's Progress in one Period. <see cref="Amount"/> is the Goal or Limit in force.</summary>
public sealed record HabitProgress(Habit Habit, decimal Amount, decimal Progress, PeriodState State, DateOnly PeriodStart, DateOnly PeriodEnd)
{
    public Guid Id => Habit.Id;
    public string Name => Habit.Name;
    public string Unit => Habit.Unit;
    public bool IsBreak => Habit.Direction == Direction.Break;
    /// <summary>Met, or for a Break Habit not yet over its Limit.</summary>
    public bool OnTrack => IsBreak ? State != PeriodState.Unmet : State == PeriodState.Met;
    /// <summary>For a Break Habit: how much is still allowed this Period.</summary>
    public decimal Remaining => Math.Max(0, Amount - Progress);
}
