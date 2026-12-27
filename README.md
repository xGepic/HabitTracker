# Habitan

A personal habit tracker in the style of *Atomic Habits*, for one person on an Android phone and a Windows PC.

Habitan tracks daily, weekly and monthly Habits, both ones to build and ones to break. Logging takes one tap, a missed day is forgiven, and the two devices stay in sync through the user's own OneDrive.

## What it does

- **Build and Break Habits.** A Build Habit reaches a Goal (2 L of water); a Break Habit stays within a Limit (at most 2 coffees).
- **Periods without due dates.** "3 times a week" means any three days of the week.
- **One-tap logging.** A tap adds one Step, a long-press takes any amount and a note. Earlier days can be backfilled.
- **Never-miss-twice Streaks.** One unmet Period leaves the Streak intact; two in a row reset it. Single misses are never flagged.
- **Heat maps** per Habit and overall, for days, weeks and months.
- **Scorecard** of existing behaviours, each of which can become a Habit.
- **Journal and Mood** for each day, with a view of how Mood and Habits relate.
- **Pauses, Bad days and two-minute versions**, so a holiday or a hard day doesn't cost a Streak.
- **Stretch goals, Challenges and a Hall of Fame** for Habits that became automatic.
- **English and German**, light and dark, three accent colours.

The words in capitals are defined in [GLOSSARY.md](GLOSSARY.md).

## Run it

You need the .NET 11 SDK with the MAUI workloads (`dotnet workload install maui-android maui-windows`).

```powershell
# Windows
dotnet build src/Habitan.App -f net11.0-windows10.0.19041.0 -t:Run

# Android, with the phone connected over USB debugging
dotnet build src/Habitan.App -f net11.0-android -t:Run

# Tests
dotnet test
```

To look at the app with about three months of sample data, set `HABITAN_DEMO=1` before starting it. The demo uses its own database and never syncs, so real data stays untouched.

```powershell
$env:HABITAN_DEMO = '1'
dotnet build src/Habitan.App -f net11.0-windows10.0.19041.0 -t:Run
```

## OneDrive sync

Sync is off until the app has a client ID from a Microsoft Entra app registration. Until then Settings says so and the app works fully on one device.

To turn it on, follow step 1 of [docs/spike-01-onedrive.md](docs/spike-01-onedrive.md) and put the client ID into `ClientId` in [src/Habitan.App/OneDriveAccount.cs](src/Habitan.App/OneDriveAccount.cs).

Sign-in and sync against a real OneDrive have not been run on real devices yet (tickets 01 and 16 in [docs/tickets-v1.md](docs/tickets-v1.md)). The merge logic itself is covered by tests with an in-memory store.

## How it is built

.NET MAUI Blazor Hybrid: a native app on both platforms whose UI is HTML and CSS in a web view ([ADR 0001](docs/adr/0001-maui-blazor-hybrid.md)).

| Folder | Contents |
|---|---|
| [src/Habitan.Core/](src/Habitan.Core/) | All domain rules, the SQLite operation log and the sync engine. No MAUI or UI dependency. |
| [src/Habitan.App/](src/Habitan.App/) | The MAUI shell, the Blazor screens and the OneDrive sign-in. |
| [tests/Habitan.Core.Tests/](tests/Habitan.Core.Tests/) | xUnit tests for Core, driven through its public interface with a fake clock. |
| [design/](design/) | The clickable HTML prototype. Open [design/index.html](design/index.html) in a browser. |
| [spikes/OneDriveSpike/](spikes/OneDriveSpike/) | Throwaway app that proves OneDrive sign-in, read and write. |

Every change is stored as an operation. Each device writes its own operations file to the app's OneDrive folder and reads the others, so merging is a union and the user never sees a conflict ([ADR 0002](docs/adr/0002-onedrive-sync-append-only-check-ins.md)).

## Further reading

- [docs/spec-v1.md](docs/spec-v1.md): the full specification
- [docs/tickets-v1.md](docs/tickets-v1.md): the work, ticket by ticket
- [PRODUCT.md](PRODUCT.md): who it is for and the product principles
- [DESIGN.md](DESIGN.md): the visual design, "Glaze & Grout"
- [GLOSSARY.md](GLOSSARY.md): the vocabulary used in code and docs
