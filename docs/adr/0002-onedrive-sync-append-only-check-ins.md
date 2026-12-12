# Sync through the user's OneDrive, with add-or-delete-only Check-ins

There is one user with two or more devices, each keeping its own local copy and often offline. We sync through the user's own OneDrive, with no server of our own to host, pay for or maintain. To make merging trivial, Check-ins are never edited in place: they are only added or deleted, each with a unique id. Merging two devices is then the union of their additions minus the union of their deletions, so a delete always wins and the user never sees a conflict prompt.

## Considered Options

- **Own ASP.NET Core server (Azure or home)**: full control, but an always-on service to run for a single user.
- **WebDAV (as in Table Habit)**: Table Habit users report it as fiddly to set up and buggy.

## Consequences

- "Correcting" a Check-in means deleting it and adding a new one.
- Habits, Groups and Scorecard entries are edited in place. For those, the most recent edit wins.
- A Habit's Goal or Limit must be stored with the date it took effect, so past Periods are still judged by the Goal in force at the time.
- The app depends on a Microsoft account and on OneDrive access from MAUI on both Android and Windows. This should be proven with a spike before building on it.
