# Habitan: details

Die ausführliche Fassung zum kurzen [README](../README.md).

Ein persönlicher Gewohnheitstracker nach *Atomic Habits* (dt. „Die 1%-Methode"), für eine Person auf Android-Handy und Windows-PC.

Habitan verfolgt tägliche, wöchentliche und monatliche Gewohnheiten: solche, die man aufbauen will, und solche, die man ablegen will. Ein Eintrag braucht einen Tipp, ein verpasster Tag wird verziehen, und die beiden Geräte gleichen sich über das eigene OneDrive ab.

## Was die App kann

- **Aufbauen und Ablegen.** Eine Gewohnheit zum Aufbauen erreicht ein Ziel (2 l Wasser); eine zum Ablegen bleibt unter einem Limit (höchstens 2 Kaffee).
- **Zeiträume ohne Fälligkeit.** „3-mal pro Woche" heißt: an drei beliebigen Tagen der Woche.
- **Eintragen mit einem Tipp.** Ein Tipp zählt einen Schritt, langes Drücken nimmt eine beliebige Menge und eine Notiz. Frühere Tage lassen sich nachtragen.
- **Serien nach „Never miss twice".** Ein verfehlter Zeitraum lässt die Serie bestehen, zwei in Folge setzen sie zurück. Einzelne Aussetzer werden nie hervorgehoben.
- **Heatmaps** pro Gewohnheit und insgesamt, für Tage, Wochen und Monate.
- **Scorecard** der bestehenden Verhaltensweisen; aus jedem Eintrag kann eine Gewohnheit werden.
- **Tagebuch und Stimmung** für jeden Tag, mit einem Blick darauf, wie Stimmung und Gewohnheiten zusammenhängen.
- **Pausen, schlechte Tage und Zwei-Minuten-Versionen**, damit ein Urlaub oder ein harter Tag keine Serie kostet.
- **Bonusziele, Challenges und eine Ruhmeshalle** für Gewohnheiten, die zur Routine geworden sind.
- **Deutsch und Englisch**, hell und dunkel, drei Akzentfarben.

Die Fachbegriffe sind in [GLOSSARY.md](../GLOSSARY.md) definiert. Das Glossar und die übrigen Dokumente sind auf Englisch; dort heißen sie Habit, Period, Step, Streak und so weiter.

## Starten

Nötig ist das .NET 11 SDK mit den MAUI-Workloads (`dotnet workload install maui-android maui-windows`).

```powershell
# Windows
dotnet build src/Habitan.App -f net11.0-windows10.0.19041.0 -t:Run

# Android, Handy per USB-Debugging verbunden
dotnet build src/Habitan.App -f net11.0-android -t:Run

# Tests
dotnet test
```

Um die App mit etwa drei Monaten Beispieldaten anzusehen, vor dem Start `HABITAN_DEMO=1` setzen. Die Demo nutzt eine eigene Datenbank und synchronisiert nie, die echten Daten bleiben also unberührt.

```powershell
$env:HABITAN_DEMO = '1'
dotnet build src/Habitan.App -f net11.0-windows10.0.19041.0 -t:Run
```

## OneDrive-Sync

Der Sync ist eingeschaltet: In den Einstellungen meldet man sich mit einem privaten Microsoft-Konto an, und die App gleicht Handy und PC über den eigenen OneDrive-App-Ordner ab. Ohne Anmeldung funktioniert sie vollständig auf einem Gerät.

Die Client-ID der Microsoft-Entra-App-Registrierung steht bei `ClientId` in [src/Habitan.App/OneDriveAccount.cs](../src/Habitan.App/OneDriveAccount.cs). Sie ist eine öffentliche Kennung, kein Geheimnis. Wer die App unter einer eigenen Registrierung betreiben will, folgt Schritt 1 in [docs/spike-01-onedrive.md](spike-01-onedrive.md) und trägt dort seine ID ein.

Anmeldung und Sync laufen auf Android und Windows gegen ein echtes OneDrive. Die Zusammenführung selbst ist zusätzlich durch Tests mit einem Speicher im Arbeitsspeicher abgedeckt.

Alle Geräte brauchen dieselbe App-Version: Eine ältere Version kennt neuere Arten von Änderungen nicht, und ihr Sync schlägt fehl, bis sie aktualisiert ist.

## Aufbau

.NET MAUI Blazor Hybrid: eine native App auf beiden Plattformen, deren Oberfläche aus HTML und CSS in einer WebView besteht ([ADR 0001](adr/0001-maui-blazor-hybrid.md)).

| Ordner | Inhalt |
|---|---|
| [src/Habitan.Core/](../src/Habitan.Core/) | Alle Fachregeln, das SQLite-Operationslog und die Sync-Logik. Keine Abhängigkeit von MAUI oder der Oberfläche. |
| [src/Habitan.App/](../src/Habitan.App/) | Die MAUI-Hülle, die Blazor-Seiten und die OneDrive-Anmeldung. |
| [tests/Habitan.Core.Tests/](../tests/Habitan.Core.Tests/) | xUnit-Tests für Core, über dessen öffentliche Schnittstelle und mit einer gestellten Uhr. |
| [design/](../design/) | Der klickbare HTML-Prototyp. [design/index.html](../design/index.html) im Browser öffnen. |
| [website/](../website/) | Die Website zur App: eine statische Seite ohne Build-Schritt, mit einer 3D-Kachel in WebGL. Lokal ansehen mit `npm start` im Ordner. |
| [spikes/OneDriveSpike/](../spikes/OneDriveSpike/) | Wegwerf-App, die Anmeldung, Lesen und Schreiben bei OneDrive erprobt. |

Jede Änderung wird als Operation gespeichert. Jedes Gerät schreibt seine eigene Operationsdatei in den OneDrive-Ordner der App und liest die der anderen. Zusammenführen ist damit eine Vereinigung, und es gibt nie eine Konfliktabfrage ([ADR 0002](adr/0002-onedrive-sync-append-only-check-ins.md)).

## Weiterlesen

Diese Dokumente sind auf Englisch.

- [docs/spec-v1.md](spec-v1.md): die vollständige Spezifikation
- [docs/tickets-v1.md](tickets-v1.md): die Arbeit, Ticket für Ticket
- [PRODUCT.md](../PRODUCT.md): für wen die App ist, und die Produktprinzipien
- [DESIGN.md](../DESIGN.md): das visuelle Design, „Glaze & Grout"
- [GLOSSARY.md](../GLOSSARY.md): das Vokabular in Code und Dokumenten
