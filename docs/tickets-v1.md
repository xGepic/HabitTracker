# Habitan v1: Tickets

Source: [spec-v1.md](spec-v1.md). Vocabulary follows [GLOSSARY.md](../GLOSSARY.md). A ticket can start once every ticket in its "Blocked by" list is done.

## Status

| # | Ticket | Blocked by | Ready for agent | Done |
|---|--------|------------|:---------------:|:----:|
| 01 | Spike: OneDrive sign-in and app-folder read/write | None | [x] | [ ] |
| 02 | Tracer bullet: daily Build Habit, tap to log, Progress on the main list | None | [x] | [x] |
| 03 | Weekly and monthly Periods | 02 | [x] | [x] |
| 04 | Long-press amount and note, undo, delete Check-in | 02 | [x] | [x] |
| 05 | Break Habits | 02 | [x] | [x] |
| 06 | Full Habit editor and display styles | 02 | [x] | [x] |
| 07 | Date stepping and backfill | 03, 04 | [x] | [x] |
| 08 | Habit detail screen with never-miss-twice Streak | 03, 05 | [x] | [x] |
| 09 | Per-Habit heat map and mini heat map display style | 06, 08 | [x] | [x] |
| 10 | Groups | 02 | [x] | [x] |
| 11 | Archive, restore, permanent delete | 08 | [x] | [x] |
| 12 | Overall heat maps (day, week, month) | 09, 11 | [x] | [x] |
| 13 | Scorecard | 05, 06 | [x] | [x] |
| 14 | Settings: accent colour | 02 | [x] | [x] |
| 15 | Sync engine with in-memory remote store | 04, 06 | [x] | [x] |
| 16 | OneDrive remote store and sync triggers | 01, 14, 15 | [x] | [ ] |
| 17 | Language setting: English and German | 14 | [x] | [x] |
| 18 | Journal | 02 | [x] | [x] |
| 19 | Mood on the Journal | 18 | [x] | [x] |
| 20 | Mood beside each Journal day | 19 | [x] | [x] |
| 21 | Mood and Habits | 19 | [x] | [x] |
| 22 | Mood heat map | 12, 19 | [x] | [x] |
| 23 | Journal search | 18 | [x] | [x] |
| 24 | Accent without a flash on start | 14 | [x] | [x] |
| 25 | An Archived Habit ignores offline edits | 11, 15 | [x] | [x] |
| 26 | Deleting for good removes the data | 11, 15, 18 | [x] | [x] |
| 27 | Still-to-do bell | 02 | [x] | [x] |
| 28 | Check off from the bell | 27 | [x] | [x] |
| 29 | Today's Mood in the bell | 19, 27 | [x] | [x] |
| 30 | Clear differences in Mood and habits | 21 | [x] | [x] |
| 31 | One save for entry and Mood | 19 | [x] | [x] |
| 32 | Dark mode | 14 | [x] | [x] |

Every ticket that adds or changes data (Habits, Goal/Limit versions, Check-ins, Groups, Scorecard entries, settings) records each change as a sync operation in the local store, so ticket 15 can sync it without those tickets having to land first.

---

# 01: Spike: OneDrive sign-in and app-folder read/write

**What to build:** A throwaway MAUI Blazor Hybrid app that proves the biggest technical risk: a Microsoft sign-in through MSAL, then a read and a write of a file in the app's own OneDrive folder (`Files.ReadWrite.AppFolder` scope) through Microsoft Graph, on both Android and Windows.

**Blocked by:** None (can start immediately)

**Status:** in progress. The spike app is built (`spikes/OneDriveSpike`); it still needs an Entra client ID and a run on real devices. Steps and findings so far: [spike-01-onedrive.md](spike-01-onedrive.md).

- [ ] Sign-in works on a real Android phone and on Windows, and the token is reused on the next launch without signing in again
- [ ] A file written from one device can be read from the other through the app folder
- [ ] The Android WebView version is checked to be Chrome 111 or later (the design CSS needs `color-mix()` and `@property`)
- [ ] Findings (app registration settings, redirect URIs, platform quirks) are written down for ticket 16

---

# 02: Tracer bullet: daily Build Habit, tap to log, Progress on the main list

**What to build:** The first end-to-end slice. The user creates a daily Build Habit with a name and a Goal (amount plus free-text unit), sees it on the main list, taps it to add one Step as a Check-in, and watches the tile fill with Progress. Closing and reopening the app keeps everything.

This ticket sets up the solution structure from the spec:
- a Core domain library with no MAUI dependency, which exposes a facade of commands and queries and takes "today" from an injected clock
- a SQLite local store that records every change as an operation
- the Blazor UI shell, styled with the prototype's habitan.css and its self-hosted Figtree font
- an xUnit test project that drives the Core facade with a fake clock

**Blocked by:** None (can start immediately)

**Status:** done

- [x] The user can create a daily Build Habit with a name, a Goal amount and a unit, and it appears on the main list
- [x] Tapping the Habit adds one Step (default 1) as a Check-in for today, and Progress against the Goal updates immediately
- [x] The current Period shows as Met once Progress reaches the Goal, and Progress can go past the Goal
- [x] A Check-in recorded at 00:30 counts for the new day
- [x] Data survives an app restart (SQLite)
- [x] Every change is also recorded as a sync operation
- [x] The UI reaches Core only through the facade
- [x] Core tests cover Progress, Met and the midnight boundary through the facade with a fake clock
- [x] The main list matches DESIGN.md and the prototype

---

# 03: Weekly and monthly Periods

**What to build:** The user can choose a Period of day, week or month when creating a Habit. Weekly and monthly Habits show on the same main list as daily ones, with Progress for their current Period. "3 times a week" means any three days in the week, and a monthly Habit counts whenever it is done in the month.

**Blocked by:** 02

**Status:** done

- [x] The Period can be chosen at creation and cannot be changed afterwards
- [x] Weeks start on Monday and months are calendar months, in the device's local dates
- [x] Progress sums every Check-in in the current Period
- [x] Core tests cover the Monday week start, month edges (including February and 31-day months) and the Period before a given Period

---

# 04: Long-press amount and note, undo, delete Check-in

**What to build:** A long-press on a Habit opens an amount field and an optional note, so the user can log 1 L when the Step is 0.25 L. Several Check-ins can be logged in one Period. The user can undo the most recent Check-in and delete any Check-in. Check-ins are never edited in place: a wrong amount is fixed by deleting the Check-in and adding a new one.

**Blocked by:** 02

**Status:** done

- [x] A long-press logs any amount greater than 0, with an optional note
- [x] Several Check-ins in one Period add up in Progress
- [x] Undo deletes the most recent Check-in
- [x] Any Check-in can be deleted, and the delete is stored as a tombstone (an operation) rather than removing it without trace
- [x] No way exists to edit a Check-in in place
- [x] Core tests cover several Check-ins per Period, undo and delete

---

# 05: Break Habits

**What to build:** The user can create a Break Habit with a Limit (amount and unit, e.g. at most 0 cigarettes, at most 2 coffees) and log each time it happens. A Period is Met when it ends without going over the Limit, including when there are no Check-ins at all. In the current Period the Habit shows "on track" while within the Limit, and "over the Limit" as soon as Progress passes it. Break Habits always use the oxblood outline, so they never look like Build Habits.

**Blocked by:** 02

**Status:** done

- [x] The Direction (Build or Break) can be chosen at creation and cannot be changed afterwards
- [x] A Break Habit has a Limit instead of a Goal, and the UI shows how much is still allowed
- [x] An ended Period with no Check-ins is Met
- [x] The current Period is on track within the Limit and unmet once over it
- [x] Break Habits always render in oxblood, and no colour choice is offered for them
- [x] Core tests cover the Break Met rules, including the empty Period and the over-Limit current Period

---

# 06: Full Habit editor and display styles

**What to build:** The Habit editor has every field from the spec, and existing Habits can be edited. Each Habit shows its Progress in its chosen display style. A changed Goal or Limit applies from the current Period onward, so earlier Periods are still judged by the Goal that was in force at the time.

**Blocked by:** 02

**Status:** done

- [x] The editor sets name, unit, Step, Habit Stack cue (free text), icon, glaze colour from the kiln set (Build only) and display style
- [x] The tile, ring and dots display styles all render Progress (the mini heat map style comes in ticket 09)
- [x] A Habit with a Goal of 1 shows as a simple checkbox
- [x] Name, colour, icon, display style, unit, Step, Habit Stack cue and Goal or Limit can be edited later; Period and Direction cannot
- [x] Changing the Goal or Limit adds a Goal/Limit version effective from the current Period; versions are only ever added
- [x] Core tests show old Periods keeping the old Goal and the current Period using the new one

---

# 07: Date stepping and backfill

**What to build:** From the main list the user can step back to earlier days and see each Habit's Progress for the Period containing that day. They can add and delete Check-ins on that date to backfill days they forgot. Backfilling before a Habit's creation date moves its Start back.

**Blocked by:** 03, 04

**Status:** done

- [x] The main list can step to earlier days and back to today
- [x] Tap, long-press, undo and delete all work against the selected date
- [x] A Habit's Start is the earlier of its creation date and its earliest Check-in
- [x] Core tests cover backfilling before creation moving the Start back

---

# 08: Habit detail screen with never-miss-twice Streak

**What to build:** Opening a Habit shows its detail screen with its Streak and its Check-ins. The Streak is counted in the Habit's own Periods and forgives a single miss: one unmet Period leaves it intact without adding to it, and two in a row reset it to zero. Single misses are never flagged or highlighted.

**Blocked by:** 03, 05

**Status:** done

- [x] The detail screen opens from the main list and shows the Streak and the list of Check-ins
- [x] A Met Period adds 1 and resets the miss count; a second unmet ended Period in a row resets the Streak to 0
- [x] The current Period counts only if Met and is never a miss
- [x] The Period containing the Start counts only if Met and is never a miss
- [x] Single misses are not flagged anywhere in the UI
- [x] Core tests cover one miss, two misses, the current Period and the Start Period, for daily, weekly and monthly Habits and for Build and Break

---

# 09: Per-Habit heat map and mini heat map display style

**What to build:** The Habit detail screen shows a heat map with one cell per Period from the Start onward. Build cells are coloured by Progress against the Goal. Break cells show within the Limit or over it. The same cells, limited to the 12 most recent Periods, are available as the "mini heat map" display style on the main list.

**Blocked by:** 06, 08

**Status:** done

- [x] Build cell intensity is Progress divided by the Goal in force for that Period, capped at 1
- [x] Break cells show within the Limit or over it
- [x] The mini heat map can be chosen as a display style and shows the 12 most recent Periods
- [x] Core tests cover heat map intensities, including a Goal change part-way through history

---

# 10: Groups

**What to build:** The user can create, rename, reorder and delete Groups (e.g. "Morning", "Health") and sort Habits into them. A Habit is in at most one Group or stays ungrouped. Habits can be reordered by hand within their Group. Deleting a Group makes its Habits ungrouped.

**Blocked by:** 02

**Status:** done

- [x] Groups can be created, renamed, reordered and deleted
- [x] A Habit's Group can be set or cleared in the Habit editor
- [x] Habits can be reordered within a Group, and the main list follows that order
- [x] Deleting a Group keeps its Habits, now ungrouped
- [x] Core tests cover the Group delete behaviour and ordering

---

# 11: Archive, restore, permanent delete

**What to build:** The user can archive a Habit they've stopped. It leaves the main list, and its history stays unchanged. An archive view lists the Archived Habits, and each one can be restored with its history intact or permanently deleted after a confirmation.

**Blocked by:** 08

**Status:** done

- [x] Archiving removes the Habit from the main list and records the archive date
- [x] The archive view lists Archived Habits and opens their detail screen
- [x] Restoring returns the Habit to the main list with all its history
- [x] Permanent delete asks for confirmation and removes the Habit and its data
- [x] An Archived Habit's Streak is walked only up to its archive date
- [x] Core tests cover archive, restore, permanent delete and the archived Streak

---

# 12: Overall heat maps (day, week, month)

**What to build:** An overall heat maps screen with three maps: daily Habits (one cell per day), weekly Habits (one cell per week) and monthly Habits (one cell per month). Each cell is coloured by the share of eligible Habits with that Period that were Met.

**Blocked by:** 09, 11

**Status:** done

- [x] A Habit is eligible for a Period if its Start is on or before the end of that Period and it was not archived before the Period began
- [x] Archived Habits still count for Periods before they were archived, and not after
- [x] Permanently deleted Habits are excluded from every heat map
- [x] In the current Period, Break Habits that are on track count as Met
- [x] A Period with no eligible Habits is shown empty, not as 0%
- [x] Core tests cover eligibility, archiving and deleting, the current-Period Break rule and the empty cell

---

# 13: Scorecard

**What to build:** A Scorecard screen where the user lists existing behaviours and rates each one positive, negative or neutral. Entries can be edited, reordered and deleted. One tap turns an entry into a Habit: positive and neutral entries become Build Habits and negative entries become Break Habits. The entry's text becomes the Habit's name, and the Habit editor opens to finish it. The Scorecard entry stays.

**Blocked by:** 05, 06

**Status:** done

- [x] Entries can be added, rated, edited, reordered and deleted
- [x] Converting opens the Habit editor with the name and Direction filled in
- [x] The Scorecard entry remains after conversion
- [x] Core tests cover conversion for each rating

---

# 14: Settings: accent colour

**What to build:** A settings screen where the user picks the accent colour, Cobalt (default), Jade or Amber, and the whole app restyles to it. The screen is also where Microsoft sign-in goes in ticket 16.

**Blocked by:** 02

**Status:** done

- [x] Settings shows the three accent colours, with Cobalt selected by default
- [x] Choosing a colour applies it across the app immediately and keeps it after a restart
- [x] The choice is recorded as a sync operation

---

# 15: Sync engine with in-memory remote store

**What to build:** The sync engine that merges a device's local operations with every other device's operations (ADR 0002). It is pure merge logic behind a remote-store interface. An in-memory remote store lets two simulated devices make changes offline, sync, and end up identical, with no conflict prompt ever needed.

**Blocked by:** 04, 06

**Status:** done

- [x] Check-ins merge by union of additions minus union of deletions, so a delete always wins
- [x] Goal/Limit versions merge by union
- [x] Habits, Groups, Scorecard entries and settings merge by last write wins on a per-entity timestamp, with deletes for permanent removal
- [x] Each device writes only its own operations and reads everyone else's
- [x] Running the same sync twice changes nothing
- [x] Sync-engine tests with two simulated devices cover: concurrent Check-in additions (both kept), a delete on one device winning over the other, last-write-wins Habit edits, union of Goal versions, and idempotent sync

---

# 16: OneDrive remote store and sync triggers

**What to build:** Real sync between the user's phone and PC through their own OneDrive. The user signs in to their Microsoft account once per device from settings. After that, the app syncs when it opens, a few seconds after each change, and on pull-to-refresh. It works fully offline and sends queued changes once it's back online. The user never sees a conflict prompt.

**Blocked by:** 01, 14, 15

**Status:** in progress. The code is built and tested against a fake Graph; it needs the client ID from ticket 01 (`OneDriveAccount.ClientId`, see [spike-01-onedrive.md](spike-01-onedrive.md)) and the device check below.

- [x] The OneDrive remote store implements the remote-store interface using Microsoft Graph and the app folder, and each device writes only its own operations file
- [ ] Sign-in through MSAL works from settings on Android and Windows, once per device (built; not run without a client ID)
- [x] Sync runs on app open, debounced after changes, and on pull-to-refresh
- [x] Changes made offline are queued and sent when back online
- [ ] Checked by hand on a real Android phone and a Windows PC: Check-ins made offline on both are kept, a delete on one stays deleted, and Habit edits end up identical

---

# 17: Language setting: English and German

**What to build:** A language choice in settings, English (default) or Deutsch. Switching applies across the whole app immediately: every label, message, date and weekday. The choice is kept after a restart and syncs like the accent. Habit names, units, cues and Scorecard text are the user's own words and are never translated.

**Source:** user request after v1 planning; not in spec-v1.

**Blocked by:** 14

**Status:** done

German vocabulary, used everywhere so the domain words stay consistent:

| English | Deutsch |
|---|---|
| Habit | Gewohnheit |
| Build / Break | Aufbauen / Ablegen |
| Goal / Limit | Ziel / Limit |
| Period: daily, weekly, monthly | Zeitraum: täglich, wöchentlich, monatlich |
| Check-in | Check-in |
| Step | Schritt |
| Streak | Serie |
| Met | Erreicht |
| Habit Stack | Gewohnheitskette |
| Group | Gruppe |
| Archived Habit | Archivierte Gewohnheit |
| Scorecard | Scorecard |
| Heat map | Heatmap |
| Glaze | Farbe |
| Journal entry | Tagebucheintrag |

- [x] Settings offers English and Deutsch, each named in its own language, with English selected by default
- [x] Choosing a language applies it across every screen immediately and keeps it after a restart
- [x] Dates and weekdays follow the language, with Austrian month names (e.g. "Montag, 4. Jänner")
- [x] The choice is recorded as a sync operation, last write wins
- [x] A test fails if any text shown in the app has no German translation, or a translation drops one of its placeholders
- [x] Core tests cover the default, the choice surviving a restart and syncing

---

# 18: Journal

**What to build:** A Journal screen where the user writes free-text Journal entries about their day. An entry belongs to a date (today by default, or an earlier day for catching up) and records when it was written. Entries are listed newest first, grouped by date, and can be edited or deleted after a confirmation. Entries sync between devices like everything else.

**Source:** user request after v1 planning; not in spec-v1.

**Blocked by:** 02

**Status:** done

- [x] The user can write an entry for today or an earlier day, never a future one, and an empty entry is refused
- [x] Entries are listed newest first, grouped by date, with line breaks kept
- [x] An entry can be edited (its date stays) and deleted after a confirmation
- [x] A day can have several entries; entries written on two devices offline are both kept after sync, a delete wins over an edit, and the later edit wins
- [x] Core tests cover writing, ordering, backfill, validation, edit, delete and the sync cases

---

# 19: Mood on the Journal

**What to build:** On the Journal's day row, next to the date and "Save entry", five faces from good to bad (😄 🙂 😐 🙁 😢) set that day's Mood with one tap; tapping the chosen face again clears it. Beside the entries on wide screens, and above them on narrow ones, a five-week calendar shows each day's Mood with a count per face; tapping a day selects it on the day row. Moods sync like everything else.

**Source:** user request after v1 planning; not in spec-v1.

**Blocked by:** 18

**Status:** done

- [x] A day has at most one Mood; picking again replaces it, picking the same face clears it, and a future day is refused
- [x] The Mood is saved on tap, without writing an entry (since ticket 31: marked on tap, saved with the button)
- [x] The calendar runs Monday to Sunday, ends with this week, and counts each face over those five weeks
- [x] The later Mood for a day wins after sync; Moods of other days are kept
- [x] Core tests cover picking, replacing, clearing, validation, restart and sync

---

# 20: Mood beside each Journal day

**What to build:** Each day heading in the Journal list shows that day's Mood face, so entries and Mood read together.

**Source:** user request (suggestion 3).

**Blocked by:** 19

**Status:** done

- [x] A day heading shows its Mood face, with the Mood's name for screen readers; a day without a Mood shows none

---

# 21: Mood and Habits

**What to build:** On the Heat maps tab, a "Mood and habits" panel that compares, for each active Habit, the average Mood on days it was logged with the average on days it wasn't. Only days with a Mood count, from the Habit's creation on (or from its first Check-in, if that was backfilled earlier). A Habit needs at least 3 such days on each side to be shown. Habits are listed by the biggest lift first.

**Source:** user request (suggestion 4).

**Blocked by:** 19

**Status:** done

- [x] Core gives, per active Habit, the average Mood with and without a Check-in that day and the number of days behind each
- [x] A Habit with fewer than 3 days on either side is left out; with none left, the panel explains what's needed
- [x] Each row shows both averages as a face and a name, and how many days they rest on
- [x] Core tests cover the averages, the day counts, the 3-day minimum and the ordering

---

# 22: Mood heat map

**What to build:** On the Heat maps tab, a daily heat map of Mood over the last 26 weeks, drawn like the other heat maps: a deeper glaze for a better Mood, an empty cell for a day without one. The Journal keeps its five-week calendar.

**Source:** user request (suggestion 5).

**Blocked by:** 12, 19

**Status:** done

- [x] Each day with a Mood is a cell from Awful (palest) to Great (deepest); days without a Mood are empty
- [x] Each cell names its day and Mood; the legend runs from Awful to Great

---

# 23: Journal search

**What to build:** A search box on the Journal that narrows the list to entries whose text contains what was typed, ignoring case.

**Source:** user request (suggestion 6).

**Blocked by:** 18

**Status:** done

- [x] Typing filters entries as you type; clearing the box shows them all again
- [x] No match shows a short message instead of an empty page
- [x] Core tests cover matching, case and an empty search

---

# 24: Accent without a flash on start

**What to build:** The chosen accent is visible from the first frame, instead of Cobalt showing for a moment until the app has read its data.

**Source:** user request (suggestion 7); removes the shortcut noted in ticket 14.

**Blocked by:** 14

**Status:** done

- [x] The page keeps the last applied accent in the WebView's storage and applies it before anything is drawn
- [x] The accent from the op log still wins once loaded, so a change synced from another device shows

---

# 25: An Archived Habit ignores offline edits

**What to build:** If a Habit is archived on one device and then edited on another that hadn't heard about it yet, the edit makes no change after sync: the Habit stays archived, unchanged. Restoring is its own operation, so it is the only way out of the archive.

**Source:** user request (suggestion 8). Refines ADR 0002's latest-write-wins for Habits.

**Blocked by:** 11, 15

**Status:** done

- [x] Restore records its own Op; an edit or Goal change arriving after the archive is ignored
- [x] An edit made before the archive still applies, and a restore after it works as before
- [x] Sync tests cover both devices' views

---

# 26: Deleting for good removes the data

**What to build:** Deleting a Habit still goes through the archive first: Archive hides it, and only "Delete permanently" in the archive removes it. That permanent delete, and deleting a Journal entry, Scorecard entry, Group or Check-in, now removes the deleted data from the local store, keeping only the small tombstone sync needs. The device's sync file drops it on the next sync, and other devices drop their copies when they merge the tombstone.

**Source:** user request (suggestion 9).

**Blocked by:** 11, 15, 18

**Status:** done

- [x] After a delete, no Op holding the deleted data stays in the log; only its tombstone does
- [x] SQLite overwrites deleted rows, so the text isn't left in free pages of the file
- [x] Ops about deleted data merged from another device are removed too
- [x] Core tests cover a permanently deleted Habit, a deleted Journal entry and the sync case
- Shortcut: OneDrive's own version history of the sync file may still hold old copies until it expires

---

# 27: Still-to-do bell

**What to build:** A bell beside the wordmark on wide screens, floating above the tab bar on phones, with a badge counting what is still open today. Tapping it opens a small panel listing those Habits with their progress; tapping one opens its detail on Today, tapping outside closes it. No notifications: this replaces the idea of pushed reminders for now.

**Source:** user request (in place of suggestion 10, reminders).

**Blocked by:** 02

**Status:** done

- [x] Open means an active Build Habit not yet Met in its current Period: daily ones first, then weekly and monthly, in main-list order; Break Habits never appear
- [x] The badge count follows every Check-in and every sync; with nothing open there is no badge and the panel says so
- [x] Core tests cover what is listed and in which order

---

# 28: Check off from the bell

**What to build:** In the Still-to-do panel, a Habit that is a simple checkbox (a Build Habit with a Goal of 1) gets a check button that logs it on the spot. The panel stays open and the Habit leaves the list. Other Habits still open their detail when tapped.

**Source:** user request (suggestion 4).

**Blocked by:** 27

**Status:** done

- [x] A check button appears only for checkbox Habits and logs one Check-in for today
- [x] The list and the badge update at once; the panel stays open

---

# 29: Today's Mood in the bell

**What to build:** While today has no Mood, the Still-to-do panel starts with "How was today?" and the five faces; tapping one sets today's Mood and the item goes away. The badge counts it as one open item.

**Source:** user request (suggestion 5).

**Blocked by:** 19, 27

**Status:** done

- [x] The Mood item shows only while today has no Mood, and counts in the badge
- [x] Tapping a face sets today's Mood

---

# 30: Clear differences in Mood and habits

**What to build:** The Mood and habits panel separates real differences from noise. A Habit whose two averages differ by at least half a Mood step is listed with the difference ("+0.8"); the others are named together under "No clear difference".

**Source:** user request (suggestion 6). Refines ticket 21.

**Blocked by:** 21

**Status:** done

- [x] Core marks a difference of at least 0.5 as clear
- [x] Clear rows show the signed difference; the rest are listed by name in one line
- [x] Core tests cover the threshold

---

# 31: One save for entry and Mood

**What to build:** On the Journal, tapping a face no longer saves at once: it marks the Mood, and "Save entry" saves the text and the Mood together. With no text, the button reads "Save mood" and saves only the Mood. Changing the day shows that day's saved Mood again.

**Source:** user request (suggestion 7). Replaces ticket 19's save-on-tap.

**Blocked by:** 19

**Status:** done

- [x] A tapped face is marked but not saved until the button is pressed; tapping it again unmarks it
- [x] Saving with text writes the entry and the Mood; saving without text writes only the Mood
- [x] Picking another day, in the date field or the calendar, shows that day's saved Mood

---

# 32: Dark mode

**What to build:** An Appearance setting with Light, Dark and Automatic (follows the device). Light stays the default. Dark keeps the Glaze & Grout look with a dark wall, lighter ink and brighter accents so text stays readable. The choice syncs like the accent and is applied before the first frame, like the accent.

**Source:** user request (suggestion 8).

**Blocked by:** 14

**Status:** done

- [x] Settings offers Light, Dark and Automatic; Automatic follows the device and its changes while the app is open
- [x] Every screen stays readable in dark: inputs, toasts, sheets, heat maps and Break Habit outlines included
- [x] The setting syncs and survives a restart; Core tests cover it


---

# 33: Each Op declares what it depends on

**What to build:** Every Op says which ids its data depends on (`DiesWith`) and, if it is a delete, which id it removes (`Tombstone`). Replay and purge use these two answers instead of a hand-kept list per Op type, so a new Op can't be left out of the purge.

**Source:** architecture review, candidate 1.

**Blocked by:** 26

**Status:** done

- [x] One tombstone set replaces the five per-entity sets; Apply only changes state
- [x] Purge and the purge-after-delete trigger come from the Ops' own answers
- [x] `DiesWith` is abstract, so the compiler asks every new Op for it; all existing tests pass unchanged

---

# 34: Screen rules move into Core

**What to build:** Move what the Today screen, the Journal's writing row and the bell decide into Core: a Today list (shown day, tap to log or uncheck, Undo, the glow on reaching Met), a Journal draft (marked Mood, "Save mood" or "Save entry", following a Mood picked elsewhere) and the bell's count. The pages only render these and handle toasts, sheets and focus.

**Source:** architecture review, candidate 2.

**Blocked by:** 27, 31

**Status:** done

- [x] `TodayList`, `JournalDraft` and `Tracker.OpenToday()` live in Core with xUnit tests
- [x] Home, Journal and the bell use them; checked in the Windows app
- [x] "Is a checkbox" is a property of a Habit's Progress, not a UI helper

---

# 35: One owner for language and look

**What to build:** MainLayout applies the language, accent and theme whenever the Tracker changes or a sync merges, so Settings only records the choice. The look is only re-sent to the page when one of the three actually changed.

**Source:** architecture review, candidate 3.

**Blocked by:** 17, 32

**Status:** done

- [x] Settings no longer calls the language or look code itself
- [x] Switching language or theme updates the page and the rail at once; checked in the Windows app

---

# 36: A Habit's history as its own module

**What to build:** Move judging Periods, the Streak and the heat map out of Tracker into a pure module built from one Habit's Goal versions and Check-ins. Tracker keeps the same methods and hands over. The "Monday N weeks ago" window maths used by the heat walls and the Journal calendar becomes one Periods helper.

**Source:** architecture review, candidate 4.

**Blocked by:** 07, 08

**Status:** done

- [x] `HabitHistory` holds Period judging, the Streak and the heat map; the existing Streak and heat map tests pass unchanged
- [x] `Periods.WeeksBack` replaces four copies of the window maths
- [x] The German-text check scans every Core file, not only Tracker.cs

---

# 37: Pause a Habit

**What to build:** From a Habit's detail, pause it, or every Habit, for a range of days (a holiday, an illness). A Period touching a Pause that isn't Met is Paused: it neither adds to nor breaks the Streak, isn't on the bell's list, and is left out of the overall heat maps. A Pause can be removed; one for every Habit also covers Habits added later. Pauses sync like everything else and go when their Habit is deleted.

**Source:** user request (suggestion 5).

**Blocked by:** 07, 26

**Status:** done

- [x] Pause and Pause all habits in the detail, with From and To; current and upcoming Pauses listed with a remove button
- [x] Paused tiles say "Paused today/this week", heat map cells are hatched
- [x] Core tests: Streak skips Paused Periods, Met stays Met, Unpause restores misses, overall heat map and the bell leave them out

---

# 38: Weekly review

**What to build:** A "This week" card at the top of Heat maps: the share of daily and weekly Periods Met so far, the average Mood, the strongest Habit and the one needing attention, each beside last week's figure. A Period counts once it has ended or is Met, so the week in progress isn't marked down for days still to come.

**Source:** user request (suggestion 6).

**Blocked by:** 10, 19

**Status:** done

- [x] `Tracker.Review(day)` with tests; no weakest when everything was Met
- [x] Card on Heat maps, in English and German

---

# 39: Mood by weekday

**What to build:** Under the Mood heat map, the average Mood for each weekday, Monday first, as a face and a number.

**Source:** user request (suggestion 7).

**Blocked by:** 22

**Status:** done

- [x] `Tracker.MoodByWeekday()` with a test; days without any Mood show a dash

---

# 40: Faster screens

**What to build:** Tracker keeps each Habit's history (ticket 36) until the next change or the next day, so a screen update no longer walks every Habit's whole history again for each Streak, heat map and tile.

**Source:** user request (suggestion 11).

**Blocked by:** 36

**Status:** done

- [x] The cache is dropped on every applied Op and at midnight, and rebuilt when a Habit itself changed
- [x] A test moves the date and logs while cached; all earlier tests pass

---

# 41: Drag to reorder

**What to build:** Drag a grip to reorder Habits within their Group on Today, and Groups in the Groups panel. Works with mouse and touch; the grip shows on hover on the PC. The ↑ ↓ buttons stay for the keyboard and screen readers.

**Source:** user request (suggestion 12).

**Blocked by:** 10

**Status:** done

- [x] A line shows where the item will land; dropping moves it
- [x] Habits can't be dragged into another Group (the editor does that)
- [x] Checked on Windows with the mouse

---

# 42: Best streak and totals

**What to build:** In a Habit's details, under the Streak: the longest Streak ever, all-time Check-ins (amount and count), and this calendar month against last.

**Source:** user request (suggestion 8).

**Blocked by:** 36

**Status:** done

- [x] `Tracker.Stats(id)`; the best Streak follows the same forgiving rule as the Streak, with tests
- [x] Three figures in the detail pane, in English and German

---

# 43: Browse past weeks in the review

**What to build:** Arrows on the weekly review card step back through earlier weeks (up to a year) and forward to this week. A past week reads "Week of …" and compares with the week before it.

**Source:** user request (suggestion 9).

**Blocked by:** 38

**Status:** done

- [x] Checked on Windows

---

# 44: Streak milestones

**What to build:** When a log on Today takes a Streak to 7, 30, 100 or 365 Periods, the toast says so ("7 days in a row · Read") instead of the usual "Added …".

**Source:** user request (suggestion 10).

**Blocked by:** 34

**Status:** done

- [x] `TodayList.Milestone` with tests; a log that leaves the Streak unchanged is no milestone
- [x] Also shown for check-offs from the bell (one rule in `Milestones.Log`)

---

# 45: Drag Habits between Groups

**What to build:** Dragging a Habit's grip onto a row of another Group (or the ungrouped Habits) moves it there, at that place. Replaces ticket 41's "within their own Group" limit.

**Source:** user request (suggestion 12).

**Blocked by:** 41

**Status:** done

- [x] `Tracker.MoveHabit(id, group, index)` with a test
- [x] Checked on Windows with the mouse, both directions
- A Group with no Habits isn't on Today, so it can't be dropped into; the editor does that (wanted this way)

---

# 46: German and dark by default, and an Info tab

**What to build:** Until the user picks otherwise, the app is in German and dark mode (the first frame too). A new Info tab in the rail explains each tab, the bell and the main terms (Build and Break, Streak, Pause, milestones).

**Source:** user request.

**Blocked by:** 17, 32

**Status:** done

- [x] Defaults in `Tracker.Reload` and index.html; Settings tests updated
- [x] Info page in English and German, checked on Windows

---

# 47: Design polish (Hallmark audit) and German units

**What to build:** The fixes from the Hallmark audit of 14 Dec 2026, without changing any layout: no middle-dot strings (line breaks and commas instead), labels in normal case instead of small tracked capitals, the glaze pour animated with `transform` instead of `height`, `overflow-x: clip`, long headings that wrap, hard-coded colours lifted into tokens, a pressed state on every button, a clearer disabled state, and icons hidden from screen readers where the button already has a label. Also: the app's default units ("time", "times") show in German ("Mal"), for existing Habits too, and new or drafted Habits start with "Mal".

**Source:** user request (Hallmark audit, then "do the polish and fix the German units too").

**Status:** done

- [x] Checked on Windows in dark mode: Today, the detail pane, Journal, Heat maps
- [x] Mood faces stay emoji, by the user's choice (tried as icons, reverted)
- [x] Off-scale spacing waived on the record in the stamp (the project's own rhythm)

---

# 48: Bad day

**What to build:** A per-day Bad day mark on Today, offered once a daily Build Habit has a Two-minute version. On a Bad day that version is the Goal, the tile shows a thinner glaze and the heat map cell too. Synced as `BadDaySet` (latest write wins).

**Source:** user request (feature ideas, 15 Dec 2026).

**Blocked by:** 02, 06

**Status:** done

- [x] `Tracker.SetBadDay`, `IsBadDay`; `HabitProgress.Eased` with tests; editing on a Bad day adds no Goal version
- [x] Two-minute version in the editor (daily Build only), validated below the Goal
- [ ] Checked by hand on Windows and Android

---

# 49: Implementation intention

**What to build:** The Habit Stack field becomes two: when and where. Detail reads "I will [Habit] [when] [where]." (German: "Ich werde [wann] [wo] [Gewohnheit]."); the list shows when and where under the name. Existing cues become the when.

**Source:** user request (feature ideas, 15 Dec 2026).

**Blocked by:** 06

**Status:** done

- [x] `Habit.Place`, blank fields dropped, with a test
- [ ] Checked by hand on Windows and Android

---

# 50: Kintsugi seams

**What to build:** A Met Period right after a single miss, while a Streak was running, gets a gold seam: on its tile, in the heat map and the mini map. After two misses the next Met Period starts afresh and gets none.

**Source:** user request (feature ideas, 15 Dec 2026).

**Blocked by:** 08, 09

**Status:** done

- [x] `HeatCell.Mended`, `HabitProgress.Mended`, from the same walk as the Streak, with a test
- [ ] Checked by hand on Windows and Android

---

# 51: Kiln firing

**What to build:** The first time Today opens in a new week, last week's daily and weekly tiles appear as a mosaic that goes in matte and comes out glazed, cell by cell, with the week's Met count. Once per device (Preferences); skipped when nothing was judged.

**Source:** user request (feature ideas, 15 Dec 2026).

**Blocked by:** 38

**Status:** done

- [x] `KilnFiring.razor`; reduced motion shows the glazed mosaic without animation
- [ ] Checked by hand on Windows and Android

---

# 52: Haptics and sound

**What to build:** Each log clicks (Android) and plays a synthesised clink; a Goal reached or a milestone buzzes longer and chimes brighter. The bell's check-off too. Sound can be switched off in Settings, per device.

**Source:** user request (feature ideas, 15 Dec 2026).

**Blocked by:** 04, 44

**Status:** removed on 28 Dec 2026 at the user's request: the app makes no sound and doesn't vibrate. `Ui.Feedback`, `habitanClink`, the Sound setting and the VIBRATE permission are gone.

---

# 53: Stretch goal

**What to build:** An optional amount above a Build Habit's Goal, versioned with it. Reaching it turns the tile and heat cell gold; the meta line names the stretch until then.

**Source:** user request (feature ideas, 15 Dec 2026).

**Blocked by:** 06, 09

**Status:** done

- [x] `GoalVersion.Stretch`, `HabitProgress.Stretched`, `HeatCell.Stretched`, with tests
- [ ] Checked by hand on Windows and Android

---

# 54: Timer Habits

**What to build:** An editor switch: a tap starts a timer, the next tap stops it and logs the whole minutes (at least 1) for today. The tile breathes and the meta counts up while it runs; long-press still enters an amount. The running timer survives closing the app but stays on its device.

**Source:** user request (feature ideas, 15 Dec 2026).

**Blocked by:** 04, 06

**Status:** removed on 28 Dec 2026 at the user's request. A Habit that was a timer Habit is an ordinary one now: a tap adds a Step.

---

# 55: Challenges

**What to build:** An optional end date (with a 30-day shortcut). Rows show "Challenge: day 12 of 30". After the end the Habit leaves Today and the bell; a card shows Periods Met of judged with Archive, Keep going (drops the end) and Graduate when eligible. Days after the end are never judged.

**Source:** user request (feature ideas, 15 Dec 2026).

**Blocked by:** 11

**Status:** done

- [x] `Habit.Ends`, `FinishedChallenges`, `ChallengeProgress`, `KeepGoing`, with tests
- [ ] Checked by hand on Windows and Android

---

# 56: Graduation

**What to build:** After 66 days with at least 9 in 10 judged Periods Met over them, the detail offers to graduate the Habit: archived into a Hall of Fame shown above the other Archived Habits, gold. Restore brings it back.

**Source:** user request (feature ideas, 15 Dec 2026).

**Blocked by:** 11, 42

**Status:** done

- [x] `Tracker.CanGraduate`, `Graduate`; `HabitArchived.Graduated`, with tests
- [x] The toast after Archive or Graduate no longer offers Undo, which deleted the last Check-in instead
- [ ] Checked by hand on Windows and Android

---

# 57: Convert a Habit's unit

**What to build:** Today the Unit is only a label: changing it converts nothing, so a Habit moved from 2 l to 2000 ml keeps Check-ins of 0.5, shows the current Period as 0.5 of 2000 and mixes both scales in its totals. When the editor changes an existing Habit's Unit, it asks how many old units one new unit is ("1 l is how many ml?"); left empty, only the label changes, as now. With a factor, every earlier Check-in, every Goal/Limit version, the Step, the two-minute version and the Stretch are multiplied, so Streak, heat map and totals stay as they were.

**How:** a new Op, `HabitRescaled(HabitId, Factor)`. `Tracker.Reload` replays Ops in time order, so applying it multiplies what the Habit holds at that point and everything after is already in the new Unit. No stored Check-in is rewritten.

**Watch out for:**
- A device on an older app version doesn't know the new Op and may fail to sync: every device needs the update before the first conversion.
- A Check-in logged in the old Unit on a device that hasn't yet synced the conversion is read in the new Unit, and has to be corrected by hand.

**Source:** user request (27 Dec 2026).

**Blocked by:** None

**Status:** built, not yet checked on Android or across a sync

- [x] `HabitRescaled` Op and its replay, with tests (history and totals unchanged after a conversion, also after a reload of the log)
- [x] The editor asks for the conversion when the Unit of an existing Habit changes, and converts Goal, Step, two-minute version and Stretch in its fields
- [x] Checked by hand on Windows (demo data)
- [ ] Checked on Android and across a sync of two devices
