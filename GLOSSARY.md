# Habit Tracker

A personal habit tracker, in the style of *Atomic Habits*, for one person across their phone and PC.

## Habits

**Habit**:
A behaviour the user wants to build or break, with a Direction, a Period and a Goal or Limit.
_Avoid_: Task, routine, todo

**Direction**:
Whether a Habit is one to **Build** (reach a Goal) or **Break** (stay within a Limit).
_Avoid_: Type, polarity, positive/negative habit

**Limit**:
The most a Break Habit may happen per Period, with a unit (e.g. at most 2 coffees). A Limit of 0 means not at all.
_Avoid_: Maximum, cap

**Group**:
A named, ordered section of Habits. A Habit belongs to at most one Group.
_Avoid_: Category, tag, folder

**Archived Habit**:
A Habit the user has stopped, hidden from the main list. Its recorded history stays unchanged.
_Avoid_: Deleted, inactive, paused

**Period**:
The time window a Habit's Goal applies to: a day, a week or a month. There are no due dates; any point inside the Period counts.
_Avoid_: Frequency, interval, schedule

**Goal**:
The amount a Habit needs per Period, with a unit (e.g. 2 L, 3 times). "3 times a week" is a Goal of 3 in the unit "times".
_Avoid_: Target, quota

**Check-in**:
One recorded amount for a Habit at a point in time, with an optional note: progress toward a Goal, or an occurrence against a Limit. A Period can have many Check-ins.
_Avoid_: Entry, log, record, completion

**Step**:
A Habit's default Check-in amount (e.g. 0.25 L, or 1 time).
_Avoid_: Increment, default amount

**Start**:
The first day of a Habit's history: its creation date or its earliest Check-in, whichever is earlier. The Period containing the Start is never counted as unmet.
_Avoid_: Created date, begin date

**Progress**:
The sum of a Period's Check-ins measured against the Goal, shown as a filling bar.

**Pause**:
A range of days on which one Habit, or every Habit, is not judged, e.g. a holiday. A Period touching a Pause that isn't Met is Paused: it counts neither for nor against the Streak.
_Avoid_: Vacation, skip, freeze

**Met**:
A Period whose Progress has reached the Goal (Build), or has ended without exceeding the Limit (Break).
_Avoid_: Done, completed, achieved

## Consistency

**Streak**:
The number of Met Periods in a row for a Habit, counted in that Habit's Periods. A single unmet Period does not break it, but it isn't counted either; two unmet Periods in a row reset it to zero. A Period still in progress is never unmet.
_Avoid_: Chain, run

**Implementation intention**:
A Habit's plan, in the form "I will [Habit] [when] [where]": a free-text when (a time, or an existing habit to stack on, "after my coffee") and a free-text where. Replaces the v1 Habit Stack cue, whose text became the when.
_Avoid_: Trigger, chain, cue

**Mended**:
A Met Period that comes right after a single unmet one while a Streak was running: the Streak survived, and the Period shows a gold kintsugi seam.
_Avoid_: Recovered, comeback

**Stretch goal**:
An optional amount above a Build Habit's Goal. Reaching it turns the Period gold; the Goal alone still makes it Met. Versioned with the Goal.
_Avoid_: Bonus, target

**Bad day**:
A day the user marks as hard. On it, a daily Build Habit with a **Two-minute version** needs only that amount to be Met.
_Avoid_: Sick day, easy mode

**Two-minute version**:
The smallest form of a daily Build Habit (e.g. one glass of water), which counts as its Goal on a Bad day.
_Avoid_: Minimum, fallback

**Challenge**:
A Habit with an end date. After it, the Habit leaves Today and shows its result until the user archives it or keeps going.
_Avoid_: Sprint, trial

**Graduated Habit**:
An Archived Habit that became automatic (66 days, Met at least 9 times in 10) and sits in the Hall of Fame.
_Avoid_: Completed, done

## Self-assessment

**Scorecard**:
A list of the user's existing behaviours, each rated as positive, negative or neutral, used to notice habits before changing them.
_Avoid_: Audit, review

**Journal entry**:
Free text the user writes about a day. It belongs to a date and is separate from any Habit; a day can have several.
_Avoid_: Note (that is part of a Check-in), post, log

**Mood**:
How a day felt, one of five from Great to Awful, picked on the Journal. A day has at most one; it is separate from Journal entries.
_Avoid_: Feeling, rating (that is the Scorecard's)
