# SchulApp - Dokumente und Fristen

WPF-Desktop-App aus dem Modul PROG1: Schulunterlagen pro Fach ablegen und
Abgabefristen im Blick behalten. Dieselbe App wurde von K0 bis K5 Schritt für Schritt
umgebaut.

## Starten

Voraussetzung: .NET 10 SDK (Windows).

```
dotnet run --project SchulApp.csproj
dotnet test
```

Die SQLite-Datenbank `schulapp.db` entsteht beim ersten Start neben der App (EF-Core-Migration
`InitialCreate`) und wird mit Beispieldaten gefüllt. Eine `schulapp.db` aus einem älteren
Stand muss vorher gelöscht werden.

## Funktionen

Zwei Entitäten mit 1:N-Beziehung: Ein Fach hat mehrere Dokumente.

| Entität | Create | Read | Update | Delete |
|---------|--------|------|--------|--------|
| Fach | Name und Lehrperson eingeben, "Fach anlegen" | Fächerliste mit Anzahl Dokumente und davon offen; "Auswertung" mit dem Abgabestand pro Fach | "Bearbeiten" unter der Fächerliste | "Löschen" unter der Fächerliste; die Dokumente werden mitgelöscht |
| Dokument | Titel, Typ, Frist und Datei eingeben, "Dokument ablegen" | Tabelle pro Fach; Liste "Offene Fristen"; "Alle Dokumente" mit Suche, Filter und Sortierung | "Bearbeiten" in der Zeile | "Löschen" in der Zeile |

- **Kernprozess:** "Abgeben" markiert ein Dokument als abgegeben (grün, fällt aus den
  offenen Fristen), "Zurücknehmen" macht es wieder offen. Überfällige Dokumente sind rot.
- **Datei öffnen:** Klick auf den Dateinamen in der Tabelle.
- **Validierung:** Ungültige Eingaben (leerer oder zu langer Name oder Titel, doppeltes
  Fach, Frist ausserhalb 2000-2099) speichern nichts; die App zeigt einen Hinweis.

## Aufbau

```
SchulApp.csproj
├── App.xaml(.cs)     Start: erzeugt Repositories und Services
├── UI/               Fenster (Code-Behind) und UserControl, kennen nur Services und DTOs
├── Services/         Regeln, Abläufe, Mapping Entity -> DTO
├── Dtos/             Datenobjekte für die UI
├── DataAccess/       Repository-Interfaces, Repositories, AppDbContext
├── Models/           Entities Subject und Document
└── Migrations/       EF-Core-Migration
SchulApp.Tests/       83 xUnit-Tests mit Fake-Repositories
docs/                 Dokumentation und KI-Protokoll pro K-Schritt
```

## Dokumentation

| Dokument | Kriterium LB1 |
|----------|---------------|
| [K0 - KI-Protokoll und WPF](docs/K0_KI_Protokoll.md) | Funktionalität, KI-Protokoll + Reflexion |
| [K1 - Schichtenarchitektur](docs/K1_Schichtenarchitektur.md) | Schichtenarchitektur |
| [K2 - EF Core](docs/K2_EFCore.md) | ORM + Repository + DTOs |
| [K3 - Interfaces, Repository, DTOs](docs/K3_Interfaces_Repository_DTOs.md) | ORM + Repository + DTOs |
| [K4 - Clean Code und Unit Testing](docs/K4_CleanCode_UnitTesting.md) | Codequalität + Testing |
| [K5 - Git und Kollaboration](docs/K5_Git_Kollaboration.md) | KI-Protokoll + Reflexion |

Das KI-Protokoll beginnt in K0 und wird in jedem Dokument im Abschnitt "Reflexion &
KI-Protokoll" fortgesetzt.

## Vertiefungen und ihr Beitrag zu den LB1-Kriterien

| Vertiefung | Wo im Code | Kriterium LB1 | Erklärt in |
|------------|-----------|---------------|------------|
| Menu, ProgressBar, UserControl `DocumentInput` | `UI/MainWindow.xaml`, `UI/Controls/` | Funktionalität | [K0](docs/K0_KI_Protokoll.md) |
| Zweite Serviceklasse `StatisticsService` mit Fenster "Abgabestand pro Fach" | `Services/StatisticsService.cs`, `UI/StatisticsWindow.xaml` | Schichtenarchitektur | [K1](docs/K1_Schichtenarchitektur.md) |
| `Include()` statt N+1; Fenster "Alle Dokumente" mit Suche, Filter und Sortierung in der Datenbank | `DataAccess/DocumentRepository.cs`, `UI/AllDocumentsWindow.xaml` | ORM + Repository + DTOs | [K2](docs/K2_EFCore.md) |
| Generische Basisklasse `Repository<T>`; DTO mit berechneten Kennzahlen | `DataAccess/Repository.cs`, `Dtos/SubjectDto.cs` | ORM + Repository + DTOs | [K3](docs/K3_Interfaces_Repository_DTOs.md) |
| Fake-Repositories, Tests ohne Datenbank, Coverage-Messung | `SchulApp.Tests/Fakes/` | Codequalität + Testing | [K4](docs/K4_CleanCode_UnitTesting.md) |
| README mit Lernweg, Tags pro K-Schritt | dieses README, `v1.0-k0` bis `v1.0-k5` | KI-Protokoll + Reflexion | [K5](docs/K5_Git_Kollaboration.md) |

## Lernweg K0-K5

| Schritt | Thema | Branch | Pull Request | Wichtigste Commits | Tag |
|---------|-------|--------|--------------|--------------------|-----|
| K0 | App mit KI erstellen: Code-Behind, ADO.NET, SQLite | - (Upload auf `main`) | - | `a2d888d` | - |
| K1 | Schichten UI / Service / DataAccess | `feature/k1-schichten` | [#1](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/1) | `cdd6866`, `b813b46`, `ab230d1`, `6df3c9f` | - |
| K2 | EF Core, Migrations, LINQ | `feature/k2-efcore` | [#2](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/2) | `43e2fd2`, `421b932`, `4f4a37f`, `9e738ee` | - |
| K0-Z | Menu, ProgressBar, UserControl, KI-Protokoll | `feature/k0-wpf-vertiefung` | [#3](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/3) | `d57ddc2` | `v1.0-k0` |
| K1 | Challenge: zweite Serviceklasse | `feature/k1-schichten-abschluss` | [#4](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/4) | `f07d080` | `v1.0-k1` |
| K2 | Challenge: DataGrid mit Suche, Filter, Sortierung | `feature/k2-efcore-abschluss` | [#5](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/5) | `3565425` | `v1.0-k2` |
| K3 | Interfaces, Repository-Pattern, DTOs | `feature/k3-interfaces-repository` | [#6](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/6) | `699a71f`, `504f44b` | `v1.0-k3` |
| K4 | Clean Code, xUnit-Tests | `feature/k4-cleancode-testing` | [#7](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/7) | `c8a0a80`, `1112595` | `v1.0-k4` |
| K5 | Git-Workflow, Merge-Konflikt | `feature/k5-git-workflow`, `feature/k5-konflikt-a` | [#8](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/8), [#9](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/9) | `62bf24c` | `v1.0-k5` |
| LB1 | Englische Bezeichner, Bearbeiten, Validierung, Datei öffnen, mehr Tests | siehe [K5](docs/K5_Git_Kollaboration.md) | #10 bis #20 | - | - |
