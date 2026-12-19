namespace Habitan.Core.Tests;

public class GroupTests
{
    readonly MemoryOpLog log = new();
    readonly FakeClock clock = new(new DateTime(2026, 12, 12, 9, 0, 0));
    readonly Tracker tracker;

    public GroupTests() => tracker = new Tracker(clock, log);

    Guid Habit(string name, Guid? group = null) => tracker.CreateHabit(new NewHabit(name, 1, "time", GroupId: group));
    IEnumerable<string> ListOrder() => tracker.MainList().Select(h => h.Name);
    IEnumerable<string> GroupNames() => tracker.Groups().Select(g => g.Name);

    [Fact]
    public void A_Habit_moved_out_of_its_only_Group_can_go_back_into_it()
    {
        var morning = tracker.CreateGroup("Morning");
        var evening = tracker.CreateGroup("Evening");
        Habit("Water", morning);
        var read = Habit("Read", evening);
        clock.Now = clock.Now.AddMinutes(1);

        tracker.MoveHabit(read, morning, 0); // Evening is empty now, and hidden on Today
        Assert.Contains("Evening", GroupNames());
        clock.Now = clock.Now.AddMinutes(1);
        tracker.MoveHabit(read, evening, 0); // what Ctrl+Z does

        Assert.Equal(["Water", "Read"], ListOrder());
        Assert.Equal(evening, tracker.MainList().Single(h => h.Name == "Read").Habit.GroupId);
    }

    [Fact]
    public void Groups_can_be_created_renamed_and_reordered()
    {
        var morning = tracker.CreateGroup("Morning");
        var health = tracker.CreateGroup("Health");
        var money = tracker.CreateGroup("Money");

        tracker.RenameGroup(health, "Body");
        tracker.MoveGroup(money, 0);

        Assert.Equal(["Money", "Morning", "Body"], GroupNames());
        Assert.Equal(["Money", "Morning", "Body"], new Tracker(clock, log).Groups().Select(g => g.Name)); // survives a restart
        Assert.Throws<ArgumentException>(() => tracker.RenameGroup(morning, " "));
    }

    [Fact]
    public void The_main_list_follows_group_order_then_habit_order_with_ungrouped_habits_first()
    {
        var morning = tracker.CreateGroup("Morning");
        var health = tracker.CreateGroup("Health");
        Habit("Gym", health);
        Habit("Water", morning);
        Habit("Journal");
        Habit("Meditate", morning);

        Assert.Equal(["Journal", "Water", "Meditate", "Gym"], ListOrder());

        tracker.MoveGroup(health, 0);
        Assert.Equal(["Journal", "Gym", "Water", "Meditate"], ListOrder());
    }

    [Fact]
    public void Habits_can_be_reordered_within_their_group()
    {
        var morning = tracker.CreateGroup("Morning");
        Habit("Water", morning);
        Habit("Stretch", morning);
        var meditate = Habit("Meditate", morning);

        tracker.MoveHabit(meditate, 0);

        Assert.Equal(["Meditate", "Water", "Stretch"], ListOrder());
    }

    [Fact]
    public void A_habits_group_can_be_set_or_cleared_in_the_editor_and_it_joins_the_end()
    {
        var morning = tracker.CreateGroup("Morning");
        Habit("Water", morning);
        var read = Habit("Read");

        tracker.EditHabit(read, new NewHabit("Read", 1, "time", GroupId: morning));
        Assert.Equal(["Water", "Read"], ListOrder());
        Assert.Equal(morning, tracker.MainList()[1].Habit.GroupId);

        tracker.EditHabit(read, new NewHabit("Read", 1, "time"));
        Assert.Null(tracker.MainList().Single(h => h.Name == "Read").Habit.GroupId);
    }

    [Fact]
    public void Deleting_a_group_keeps_its_habits_ungrouped()
    {
        var morning = tracker.CreateGroup("Morning");
        var water = Habit("Water", morning);
        tracker.LogCheckIn(water);

        tracker.DeleteGroup(morning);

        Assert.Empty(tracker.Groups());
        var h = Assert.Single(tracker.MainList());
        Assert.Equal(("Water", null, 1m), (h.Name, h.Habit.GroupId, h.Progress));
        Assert.Null(new Tracker(clock, log).MainList().Single().Habit.GroupId);
    }

    [Fact]
    public void A_deleted_group_stays_deleted_even_if_a_rename_arrives_later()
    {
        var morning = tracker.CreateGroup("Morning");
        var rename = new GroupUpserted(clock.Now, new Group(morning, "Mornings", 0)); // e.g. from another device, synced late
        tracker.DeleteGroup(morning);
        log.Append(rename);

        Assert.Empty(new Tracker(clock, log).Groups());
    }

    [Fact]
    public void A_habit_cannot_join_a_group_that_does_not_exist() =>
        Assert.Throws<ArgumentException>(() => Habit("Water", Guid.NewGuid()));
}
