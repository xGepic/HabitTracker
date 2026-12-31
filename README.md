# Habitan

A personal habit tracker after *Atomic Habits*, for one person on an Android phone and a Windows PC. An entry takes one tap, a missed day is forgiven, and the two devices sync through your own OneDrive.

## What it does

- **Build and break**: a habit to build reaches a goal (2 l of water); one to break stays under a limit (at most 2 coffees).
- **Daily, weekly and monthly** habits. "3 times a week" means on any three days of the week.
- **Streaks after "never miss twice"**: one missed period keeps the streak, two in a row reset it.
- **A Today page with what is still open, heatmaps, a journal and mood** for each day, and how mood and habits go together.
- **Pauses, bad days and two-minute versions**, so a holiday or a hard day costs no streak.
- **German and English**, light and dark.

## Built with

C# on .NET 11 with .NET MAUI Blazor Hybrid, SQLite, and OneDrive for the sync.

## Run it

Needs the .NET 11 SDK with the MAUI workloads (`dotnet workload install maui-android maui-windows`).

```powershell
dotnet build src/Habitan.App -f net11.0-windows10.0.19041.0 -t:Run   # Windows
dotnet build src/Habitan.App -f net11.0-android -t:Run               # Android, phone connected with USB debugging
```

Setting `HABITAN_DEMO=1` before the start shows the app with about three months of sample data, in a database of its own.

## Tests

```powershell
dotnet test
```

Runs the xUnit tests of the core, through its public interface and with a controllable clock.

## Project layout

| Folder | Contents |
|---|---|
| [src/Habitan.Core/](src/Habitan.Core/) | All rules, the SQLite operation log and the sync logic, without MAUI or UI |
| [src/Habitan.App/](src/Habitan.App/) | The MAUI shell, the Blazor pages and the OneDrive sign-in |
| [tests/Habitan.Core.Tests/](tests/Habitan.Core.Tests/) | The tests |
| [design/](design/) | The clickable HTML prototype |
| [website/](website/) | The product page: static, with a 3D tile. `npm start` in the folder shows it |
| [docs/](docs/) | Spec, decisions and tickets |

## More

- [Details](docs/details.md), in German: every feature, the OneDrive sync, and the layout at length
- [Spec](docs/spec-v1.md), [decisions](docs/adr/) and [glossary](GLOSSARY.md)
- [Product](PRODUCT.md) and [design](DESIGN.md)
