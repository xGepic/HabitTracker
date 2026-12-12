# Habitan v1: Specification

Status: ready for implementation. Vocabulary follows [GLOSSARY.md](../GLOSSARY.md). Architecture follows [ADR 0001](adr/0001-maui-blazor-hybrid.md) and [ADR 0002](adr/0002-onedrive-sync-append-only-check-ins.md). Visual design follows [DESIGN.md](../DESIGN.md), and the clickable prototype is in [design/](../design/index.html).

## Problem Statement

I track my habits with Table Habit on my PC and Android phone. It works, but it doesn't look good. Its sync uses WebDAV, which other users report as fiddly and buggy. I want a tracker that follows *Atomic Habits*: daily, weekly and monthly habits, habits to build and habits to break, a forgiving "never miss twice" streak, habit stacking and a habit scorecard. It should look a lot better, let me customise it a little, and keep my phone and PC in sync with no effort from me.

## Solution

A personal app for Android and Windows, built with .NET MAUI Blazor Hybrid. Every device keeps a full local copy and works offline. The devices sync automatically through my own OneDrive.

Each Habit is either Build (reach a Goal) or Break (stay within a Limit), and has a Period of a day, a week or a month, with no due dates. I log Check-ins with a tap (one Step) or a long-press (any amount), and a tile, ring, dots or mini heat map fills up as I go.

Streaks forgive a single unmet Period, and two in a row reset them. Heat maps show each Habit's history and my overall consistency for daily, weekly and monthly Habits. A Scorecard lists my current behaviours, rated good, bad or neutral, and any entry can become a Habit with one tap.

The app is called **Habitan**. It has one visual theme, "Glaze & Grout": every Period is a glazed tile that Check-ins pour glaze into. There are three accent colours to choose from: Cobalt (the default), Jade and Amber.

## User Stories

### Creating and editing Habits

1. As the user, I want to create a Habit with a name, so that I can start tracking a behaviour.
2. As the user, I want to choose a Habit's Direction (Build or Break) when creating it, so that I can track both habits to build and habits to quit.
3. As the user, I want to choose a Habit's Period (day, week or month) when creating it, so that it fits how often the behaviour should happen.
4. As the user, I want to set a Goal with an amount and a free-text unit for a Build Habit (e.g. 2 L, 3 times), so that Progress means something concrete.
5. As the user, I want to set a Limit with an amount and a unit for a Break Habit (e.g. at most 0 cigarettes, at most 2 coffees), so that I know how much is still allowed.
6. As the user, I want "3 times a week" to mean any three days in the week, so that I never have to plan fixed weekdays.
7. As the user, I want a monthly Habit to count when done at any point in the month, so that there's no due date to miss.
8. As the user, I want to set a Habit's Step (e.g. 0.25 L, or 1 time), so that a single tap logs the amount I usually do.
9. As the user, I want to give a Habit a Habit Stack cue in free text ("After I pour my morning coffee"), so that I can anchor it to something I already do.
10. As the user, I want to give each Habit an icon, and each Build Habit a glaze colour from the kiln set, so that I can recognise it at a glance. Break Habits always use the oxblood outline, so they never look like Build Habits.
11. As the user, I want to choose each Habit's display style (tile, ring, dots, or mini heat map), so that each Habit shows its Progress the way I find clearest. The tile is the spec's "bar", drawn as a tile filling from the bottom.
12. As the user, I want a Habit with a Goal of 1 to show as a simple checkbox, so that yes/no habits stay simple.
13. As the user, I want to edit a Habit's name, colour, icon, Group, display style, unit, Step, Habit Stack cue and Goal or Limit, so that I can adjust it over time.
14. As the user, I want a changed Goal or Limit to apply from the current Period onward, so that earlier Periods are still judged by the Goal that was in force at the time.
15. As the user, I want a Habit's Period and Direction to be fixed after creation, so that its Streak and history keep their meaning.

### Logging Check-ins

16. As the user, I want to tap a Habit to add one Step, so that logging takes a second.
17. As the user, I want to long-press a Habit to enter any amount, so that I can log 1 L when my Step is 0.25 L.
18. As the user, I want to log several Check-ins in one Period (e.g. 1 L now, 0.5 L later), so that Progress builds up over the day.
19. As the user, I want to attach an optional note to a Check-in, so that I can remember what happened.
20. As the user, I want to undo the last Check-in, so that a mistaken tap is easy to fix.
21. As the user, I want to delete any Check-in, so that I can correct wrong entries.
22. As the user, I want to fix a wrong amount by deleting the Check-in and adding a new one, so that Check-ins are never edited in place.
23. As the user, I want to go to any past date and add or delete Check-ins there, so that I can backfill days I forgot.
24. As the user, I want backfilling before a Habit's creation date to move its Start back, so that its history covers when I actually began.
25. As the user, I want a Check-in logged at 00:30 to count for the new day, so that days always start at midnight.
26. As the user, I want to log each time a Break Habit happens, so that I can see whether I stayed within the Limit.
27. As the user, I want Progress to go beyond the Goal (e.g. 2.5 L against a Goal of 2 L), so that doing extra is recorded and the Period still counts as Met.

### Progress, Met and Streaks

28. As the user, I want each Habit's current Progress shown against its Goal or Limit, so that I can see how far along I am.
29. As the user, I want a Build Habit's Period to be Met once Progress reaches the Goal, so that it's clear when I'm done.
30. As the user, I want a Break Habit's Period to be Met when it ends without going over the Limit, including when there are no Check-ins at all, so that resisting counts as a win.
31. As the user, I want to see a Break Habit's current Period as over the Limit as soon as Progress passes it, so that I know the Period is lost.
32. As the user, I want each Habit's Streak counted in its own Periods (days, weeks or months), so that weekly and monthly Streaks make sense.
33. As the user, I want one unmet Period to leave my Streak intact without adding to it, so that a single bad day doesn't wipe out weeks of work.
34. As the user, I want two unmet Periods in a row to reset my Streak to zero, so that "never miss twice" means something.
35. As the user, I don't want single misses flagged or highlighted, so that the app encourages me rather than scolds me.
36. As the user, I want a Period still in progress never to count as a miss, so that my Streak doesn't drop before the Period is over.
37. As the user, I want the Period containing a Habit's Start to count if it's Met but never count as a miss, so that starting a weekly Habit on a Saturday isn't held against me.

### Main screen and organisation

38. As the user, I want one main list with all my Habits, daily, weekly and monthly together, each showing Progress for its current Period, so that I see everything in one place.
39. As the user, I want to sort Habits into Groups (e.g. "Morning", "Health"), so that the list is organised.
40. As the user, I want each Habit to be in at most one Group, and to be allowed to stay ungrouped, so that organising stays simple.
41. As the user, I want to reorder Groups and the Habits within them by hand, so that the list follows my day.
42. As the user, I want to create, rename and delete Groups, so that I can change how I organise things. Deleting a Group makes its Habits ungrouped.
43. As the user, I want to step to earlier days from the main list, so that I can see and backfill past Periods.
44. As the user, I want to open a Habit's detail screen, so that I can see its Streak, heat map and Check-ins.

### Archiving and deleting

45. As the user, I want to archive a Habit I've stopped, so that it leaves the main list while its history stays unchanged.
46. As the user, I want to see my Archived Habits in an archive view, so that I can look back at them.
47. As the user, I want to restore an Archived Habit with its history intact, so that I can pick it up again.
48. As the user, I want to permanently delete a Habit from the archive view after confirming, so that I can remove habits I created by mistake.

### Heat maps

49. As the user, I want a heat map on each Habit's detail screen with one cell per Period, coloured by Progress against the Goal, so that I can see its history at a glance.
50. As the user, I want a mini heat map of a Habit's 12 most recent Periods as a display style in the list, so that I can see recent consistency without opening the Habit.
51. As the user, I want an overall heat map for daily Habits (one cell per day), weekly Habits (one cell per week) and monthly Habits (one cell per month), coloured by the share of those Habits that were Met, so that I can see my overall consistency.
52. As the user, I want Archived Habits to keep counting in the overall heat maps for Periods before they were archived, and not after, so that archiving never changes history.
53. As the user, I want a permanently deleted Habit to disappear from all heat maps, so that mistakes leave no trace.

### Scorecard

54. As the user, I want to list my existing behaviours on a Scorecard, so that I notice what I already do.
55. As the user, I want to rate each Scorecard entry as positive, negative or neutral, so that I can see which behaviours help me.
56. As the user, I want to edit, reorder and delete Scorecard entries, so that the Scorecard stays current.
57. As the user, I want to turn a Scorecard entry into a Habit with one tap (a Build Habit for a positive entry, a Break Habit for a negative one, with the name filled in), so that awareness turns into action.

### Sync

58. As the user, I want to sign in to my Microsoft account once per device, so that sync uses my own OneDrive.
59. As the user, I want the app to sync when it opens, a few seconds after each change, and when I pull to refresh, so that I never think about sync.
60. As the user, I want the app to work fully offline and send queued changes once I'm back online, so that logging never depends on a connection.
61. As the user, I want Check-ins made on two devices while offline to both be kept after syncing, so that nothing is lost.
62. As the user, I want a Check-in deleted on one device to stay deleted after syncing, even if the other device was offline, so that deletes are reliable.
63. As the user, I want edits to Habits, Groups, Scorecard entries and settings to sync too, with the most recent edit winning, so that both devices end up identical.
64. As the user, I never want to see a sync conflict prompt, so that syncing stays invisible.

### Look and customisation

65. As the user, I want one carefully designed theme (Glaze & Grout), so that the app looks a lot better than Table Habit.
66. As the user, I want to choose one of three accent colours in settings (Cobalt, Jade or Amber), so that I can personalise it a little.
67. As the user, I want the same app and data on my Android phone and my Windows PC, so that I can use whichever device is at hand.

## Implementation Decisions

### Platform

- .NET MAUI Blazor Hybrid, with Android and Windows as targets (ADR 0001). The UI is Blazor components inside a native MAUI shell.
- The local store on each device is SQLite. The choice of SQLite library is left to implementation.
- All dates are the device's local calendar dates. Days start at 00:00, weeks start on Monday, and months are calendar months. Time zones and travel are not handled.

### Modules

1. **Core (domain).** A plain .NET class library with no MAUI or UI dependency, holding all the domain rules:
   - entities: Habit, Group, Check-in, Scorecard entry, and Goal/Limit versions
   - Period arithmetic: which Period a date falls in, the Period before it, the Periods in a range
   - evaluation: Progress, Met, Streak, per-Habit heat map cells, overall heat map cells and the mini heat map
   - commands: create or edit a Habit, log a Check-in, undo, delete, archive, restore, delete permanently, manage Groups, manage the Scorecard, convert a Scorecard entry

   "Today" comes from an injected clock. Core exposes a small facade (commands plus queries). The UI talks only to that facade.

2. **Local store.** Saves Core's state to SQLite and records every change as an operation for sync.

3. **Sync engine.** Merges local and remote operations (ADR 0002). It is pure merge logic plus a remote-store interface, so it can be tested without OneDrive.

4. **OneDrive remote store.** Implements the remote-store interface using Microsoft Graph and the app's own folder in the user's OneDrive (`Files.ReadWrite.AppFolder` scope), with sign-in through MSAL on Android and Windows. Each device writes only its own operations file in that folder and reads all the others. No two devices ever write the same file, so OneDrive never has a write conflict to resolve.

5. **UI (Blazor).** The screens are: main list with date stepping, Habit editor, Habit detail (Streak, heat map, Check-ins), overall heat maps, Scorecard, archive, and settings (accent colour, Microsoft sign-in). The visual design is finished. Build the screens to match [DESIGN.md](../DESIGN.md) and the prototype in [design/](../design/index.html), and reuse its stylesheet (habitan.css) and its self-hosted Figtree font as the app's styles.

### Data shape

- **Habit**: id, name, Direction (fixed), Period (fixed), unit, Step, Habit Stack cue, glaze colour (Build only; Break is always oxblood), icon, display style (tile, ring, dots or mini heat map), Group id or none, order, created date, archived date or none.
- **Goal/Limit version**: Habit id, amount, and the start of the Period it takes effect from. The version in force for a Period is the latest one whose effective Period is not after it. Versions are only ever added.
- **Check-in**: unique id, Habit id, local date it counts for, amount (decimal, greater than 0), optional note, recorded-at timestamp. It is only ever added or deleted. A delete is stored as a tombstone so it can sync.
- **Group**: id, name, order.
- **Scorecard entry**: id, text, rating (positive, negative or neutral), order.
- **Settings**: accent colour, one of Cobalt (default), Jade or Amber.
- **Sync operations**:
  - Check-ins: add and delete. Merging is a union, and a delete always wins.
  - Goal/Limit versions: add only, merged by union.
  - Habits, Groups, Scorecard entries and settings: an upsert per entity with a timestamp, where the last write wins, plus deletes for permanent removal.

### Rules (Core)

- **Habit Start**: the earlier of the creation date and the date of the earliest Check-in.
- **Progress** of a Period: the sum of that Period's Check-in amounts.
- **Met (Build)**: Progress is at least the Goal in force for that Period. A Period still in progress can already be Met.
- **Met (Break)**: the Period has ended and Progress never went over the Limit in force. A Break Period still in progress is "on track" while Progress is within the Limit, and is already unmet once Progress goes over it.
- **Streak**: walk the Habit's Periods from the Start to the current one:
  - A Met Period adds 1 and resets the miss count.
  - An unmet, ended Period adds a miss. A second miss in a row resets the Streak to 0.
  - The current Period counts only if it's Met, and is never a miss.
  - The Period containing the Start counts only if it's Met, and is never a miss.
  - Archived Habits are walked only up to their archive date.
- **Per-Habit heat map**: one cell per Period from the Start onward.
  - Build: intensity is Progress divided by the Goal, capped at 1.
  - Break: the cell shows within the Limit or over it.
- **Mini heat map**: the same cells, limited to the 12 most recent Periods.
- **Overall heat map** (one each for day, week and month): a cell is the share of eligible Habits with that Period that are Met. In the current Period, Break Habits that are on track count as Met.
  - Eligible means the Habit's Start is on or before the end of that Period, and the Habit was not archived before the Period began.
  - Permanently deleted Habits are excluded.
  - A Period with no eligible Habits is shown empty, not as 0%.
- **Scorecard conversion**: a positive or neutral entry becomes a Build Habit, and a negative entry becomes a Break Habit. The entry's text becomes the Habit's name, and the Habit editor opens to finish it. The Scorecard entry stays.

### Interactions

- Tap adds one Step as a Check-in for the selected date. Long-press opens an amount field and an optional note.
- Undo deletes the most recent Check-in.
- Sync runs when the app opens, a few seconds after a change (debounced), and on pull-to-refresh. Changes queue while offline. No conflict UI exists.

## Testing Decisions

- **What a good test is**: it drives behaviour through a module's public interface and checks results that can be observed: Progress, Met, Streak values, heat map cells, and the merged state. It never asserts on internal fields, SQL or file layouts.
- **Seam 1: the Core facade** (the main one). Tests issue commands and run queries with a fake clock. They cover:
  - Period boundaries: midnight, Monday week start, month edges
  - Build and Break Met rules, including the empty Break Period
  - Streak forgiveness: one miss, two misses, the current Period, the Start Period
  - Goal changes and old Periods keeping the old Goal
  - backfilling before creation
  - archiving and its effect on the overall heat maps
  - heat map intensities
  - Scorecard conversion
- **Seam 2: the Sync engine**, using an in-memory remote store. Tests simulate two devices making changes offline and then syncing, and assert that both end up identical. They cover:
  - concurrent Check-in additions (both kept)
  - a delete on one device winning over the other device
  - last-write-wins edits to Habits
  - union of Goal versions
  - running the same sync twice changes nothing
- **Not unit-tested**: the OneDrive remote store and the Blazor UI. These are checked by hand on a real Android phone and a Windows PC.
- **Framework**: xUnit. There are no existing tests to copy (the repo is new).
- **Spike first**: before building on it, prove a Microsoft sign-in and a read and write to the app's OneDrive folder from MAUI on both Android and Windows.

## Out of Scope

- iOS, macOS, Linux and web builds
- more than one user, sharing, and accounts other than the user's Microsoft account
- reminders and notifications
- Identity ("I am a person who…") grouping
- fixed weekdays or schedules for Habits
- a configurable day start (days always start at midnight)
- light/dark themes or more than one theme (there is one theme with three accent colours)
- a colour choice for Break Habits (they are always oxblood)
- import and export, including from Table Habit
- tags, or a Habit in more than one Group
- links between Habits in a Habit Stack (the cue is free text only)
- flagging or highlighting single missed Periods
- changing a Habit's Period or Direction after creation
- time-zone and travel handling
- sync providers other than OneDrive, and any self-hosted server

## Further Notes

- Table Habit (open source, Flutter, WebDAV sync) was the reference. The main areas where this app improves on it are the look, easier sync, faster logging of amounts (Step plus long-press), never-miss-twice Streaks, and overall heat maps.
- The biggest technical risk is MSAL and Graph access from MAUI on Android, which the spike above addresses.
- The visual design is done and approved by a finish review: see [DESIGN.md](../DESIGN.md) and [design/](../design/index.html). The animations have not been reviewed in motion.
- The design's CSS uses `color-mix()` and `@property`, so the Android WebView must be Chrome 111 or later. Check this during the OneDrive spike.
