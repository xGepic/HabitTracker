namespace Habitan.Core;

/// <summary>Fills an empty log with ~three months of plausible use, for looking at the app as it would be in production.</summary>
public static class DemoData
{
    sealed class StepClock(DateTime now) : IClock { public DateTime Now { get; set; } = now; }

    public static void Seed(IOpLog log, string device, DateTime now, int days = 90)
    {
        var rnd = new Random(7); // fixed: the same demo every time
        var clock = new StepClock(now.Date.AddDays(-days).AddHours(8));
        var t = new Tracker(clock, log, device);
        t.SetLanguage(Language.German);

        var morning = t.CreateGroup("Morgen");
        var evening = t.CreateGroup("Abend");
        var water = t.CreateHabit(new NewHabit("Wasser trinken", 8, "Gläser", Icon: "droplet", Glaze: "teal", GroupId: morning, Small: 3));
        var meditate = t.CreateHabit(new NewHabit("Meditieren", 10, "Minuten", Step: 5, Icon: "brain", Glaze: "plum", Style: DisplayStyle.Ring,
            GroupId: morning, Cue: "Nach dem ersten Kaffee", Place: "Wohnzimmer", Small: 2, Timer: true));
        var read = t.CreateHabit(new NewHabit("Lesen", 20, "Seiten", Step: 5, Icon: "book-open", Glaze: "ochre", Style: DisplayStyle.MiniMap,
            GroupId: evening, Cue: "Im Bett, statt Handy", Small: 2, Stretch: 40));
        var run = t.CreateHabit(new NewHabit("Laufen", 3, "Läufe", Period: Period.Week, Icon: "dumbbell", Glaze: "jade", Style: DisplayStyle.Dots));
        var coffee = t.CreateHabit(new NewHabit("Kaffee", 2, "Tassen", Direction: Direction.Break, Icon: "coffee"));
        var save = t.CreateHabit(new NewHabit("Sparen", 200, "€", Step: 50, Period: Period.Month, Icon: "wallet", Glaze: "moss"));

        t.AddEntry("Wecker sofort ausmachen", Rating.Positive);
        t.AddEntry("Handy im Bett", Rating.Negative);
        t.AddEntry("Kaffee nach 15 Uhr", Rating.Negative);
        t.AddEntry("Zähne putzen", Rating.Neutral);

        string[] notes = ["Heute fiel es leicht.", "Müde, aber durchgezogen.", "Guter Lauf am Fluss.", "Zu viel Kaffee im Büro.",
            "Endlich das Buch fertig.", "Stressiger Tag, trotzdem kurz meditiert.", "Sonntag: alles in Ruhe."];

        for (var d = days; d >= 0; d--)
        {
            clock.Now = d == 0 ? now : now.Date.AddDays(-d).AddHours(21);
            var day = t.Today;
            var habit = 0.55 + 0.35 * (days - d) / days; // gets better over the weeks
            if (d is 40 or 17) t.SetBadDay(day, true);
            var bad = t.IsBadDay(day);

            if (d > 0 && rnd.NextDouble() < habit) t.LogCheckIn(water, bad ? 3 : rnd.Next(6, 10), on: day);
            if (rnd.NextDouble() < habit) t.LogCheckIn(meditate, bad ? 2 : 10, on: day);
            if (d > 0 && rnd.NextDouble() < habit) t.LogCheckIn(read, bad ? 2 : rnd.Next(4) == 0 ? 45 : rnd.Next(15, 30), on: day);
            if (rnd.NextDouble() < 0.45) t.LogCheckIn(run, on: day);
            t.LogCheckIn(coffee, rnd.NextDouble() < habit ? rnd.Next(1, 3) : 3, on: day);
            if (day.Day is 1 or 15) t.LogCheckIn(save, rnd.Next(2, 5) * 50, on: day);

            if (d > 0 || rnd.NextDouble() < 0.5)
                t.SetMood(day, bad ? Mood.Bad : (Mood)Math.Clamp((int)Math.Round(2 + 3 * habit + rnd.NextDouble() - 0.5), 1, 5));
            if (d % 6 == 0) t.WriteJournal(notes[d / 6 % notes.Length], day);
        }

        var holiday = DateOnly.FromDateTime(now).AddDays(-28);
        t.Pause(run, holiday, holiday.AddDays(6)); // a week off running, on holiday
    }
}
