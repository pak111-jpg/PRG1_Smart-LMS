# SchulApp - Dokumente und Fristen

[![Build und Tests](https://github.com/pak111-jpg/PRG1_Smart-LMS/actions/workflows/ci.yml/badge.svg)](https://github.com/pak111-jpg/PRG1_Smart-LMS/actions/workflows/ci.yml)

WPF-Desktop-App aus dem Modul PROG1: Schulunterlagen pro Fach ablegen und
Abgabefristen im Blick behalten. Dieselbe App wurde von K0 bis K5 Schritt für Schritt
umgebaut - dieses README fasst den Lernweg anhand der Branches und Pull Requests
zusammen.

**Für die Bewertung LB1:** [docs/LB1_Uebersicht.md](docs/LB1_Uebersicht.md) ordnet die App
den fünf Kriterien zu und zeigt, wo der Nachweis jeweils steht.

## Starten

Voraussetzung: .NET 10 SDK (Windows).

```
dotnet run --project SchulApp.csproj
```

Tests ausführen (109 Tests: Unit-, Integrations- und UI-Tests):

```
dotnet test
```

Bei jedem Push baut GitHub Actions die App auf Windows und führt alle Tests aus
(`.github/workflows/ci.yml`); die Zusammenfassung jedes Laufs zeigt auch die Zeilenabdeckung.

Die SQLite-Datenbank `schulapp.db` entsteht beim ersten Start neben der App und wird
über EF-Core-Migrations angelegt. Wer eine andere Datenbankdatei verwenden will,
kopiert `appsettings.Example.json` nach `appsettings.json` und passt den Wert an.
`appsettings.json` wird nicht versioniert.

## Lernweg K0-K5

| Schritt | Thema | Branch | Pull Request | Tag |
|---------|-------|--------|--------------|-----|
| K0 | App mit KI erstellen: Code-Behind, ADO.NET, SQLite | - (erster Upload auf `main`) | - | - |
| K1 | Schichten: UI / Service / DataAccess | `feature/k1-schichten` | [#1](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/1) | - |
| K2 | ADO.NET wird EF Core, Migrations, LINQ | `feature/k2-efcore` | [#2](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/2) | - |
| K0-Z | WPF-Vertiefung: Menu, ProgressBar, UserControl, KI-Protokoll | `feature/k0-wpf-vertiefung` | [#3](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/3) | `v1.0-k0` |
| K1 | Challenge: zweite Serviceklasse (Auswertung) | `feature/k1-schichten-abschluss` | [#4](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/4) | `v1.0-k1` |
| K2 | Challenge: DataGrid mit Suche, Filter, Sortierung | `feature/k2-efcore-abschluss` | [#5](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/5) | `v1.0-k2` |
| K3 | Interfaces, Repository-Pattern, DTOs | `feature/k3-interfaces-repository` | [#6](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/6) | `v1.0-k3` |
| K4 | Clean Code, xUnit-Tests mit Fake-Repositories | `feature/k4-cleancode-testing` | [#7](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/7) | `v1.0-k4` |
| K5 | Git-Workflow: README, .gitignore, Einstellungsdatei, Tags | `feature/k5-git-workflow` | [#8](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/8) | `v1.0-k5` |
| K5 | Merge-Konflikt provoziert und gelöst | `feature/k5-konflikt-a`, `feature/k5-konflikt-b` | [#9](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/9) | - |
| danach | Code auf englische Bezeichner umgestellt, Schema-Migration | `refactor/english-naming` | [#10](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/10), zurückgenommen mit [#12](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/12) | - |
| danach | Englische Bezeichner erneut eingebracht, mit Review | `refactor/english-naming-v2` | [#13](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/13) | - |
| LB1 | Überarbeitung nach dem Kriterienraster: Bearbeiten, Validierung, Context-Factory, Integrations- und UI-Tests, CI | `feature/lb1-feedback`, erneut eingebracht über `feature/lb1-abgabe` | [#11](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/11) (geschlossen), [#14](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/14) | - |

Die Basis von K1 und K2 entstand im September/Oktober; die Vertiefungen und Challenges
dazu wurden später in eigenen Branches (`...-abschluss`) nachgezogen. Deshalb erscheinen
K1 und K2 zweimal.

### Wichtigste Commits pro Schritt

Die Klassennamen stehen hier so, wie sie in den damaligen Commits heissen (deutsch).
Die heutigen englischen Namen: [docs/Englische_Bezeichner.md](docs/Englische_Bezeichner.md).

- **K1:** `cdd6866` Models und DataAccess in Ordner verschoben, `b813b46` FachService,
  `ab230d1` DokumentService, `6df3c9f` StartService - das Code-Behind kennt nur noch die
  Service-Schicht.
- **K2:** `43e2fd2` EF-Core-Pakete und AppDbContext, `421b932` Schema über Migrations,
  `4f4a37f` / `c2d1ae7` DataAccess auf LINQ umgestellt, `9e738ee` letzter ADO.NET-Code
  entfernt.
- **K0-Z:** `d57ddc2` Menu, ProgressBar und UserControl `DokumentEingabe`.
- **K1 (Challenge):** `f07d080` AuswertungService und Fenster "Abgabestand pro Fach".
- **K2 (Challenge):** `3565425` Fenster "Alle Dokumente" mit Suche, Filter und Sortierung.
- **K3:** `699a71f` Services erhalten Repository-Interfaces und bilden auf DTOs ab,
  `504f44b` Fenster arbeiten mit DTOs, Verdrahtung in `App.xaml.cs`.
- **K4:** `c8a0a80` Clean-Code-Überarbeitung und Mapper-Klassen, `1112595`
  xUnit-Testprojekt mit Fake-Repositories.

## Aufbau

```
SchulApp.sln
├── SchulApp.csproj          WPF-App
│   ├── App.xaml(.cs)        Start: erzeugt Context-Factory, Repositories und Services
│   ├── *Window.xaml(.cs)    UI (Code-Behind), kennt nur Services und DTOs;
│   │                        Edit*Window = Bearbeiten-Dialoge
│   ├── Controls/            UserControl DocumentInput (Anlegen und Bearbeiten)
│   ├── Services/            Regeln, Abläufe, Mapping Entity -> DTO
│   ├── Dtos/                Datenobjekte für die UI
│   ├── DataAccess/          Interfaces, Repositories, AppDbContext und Factory
│   ├── Models/              Entities Subject und Document
│   └── Migrations/          EF-Core-Migrations
├── SchulApp.Tests/          xUnit-Tests
│   ├── Fakes/               Fake-Repositories für die Service-Tests
│   ├── Integration/         Repositories und Migrations gegen SQLite im Arbeitsspeicher
│   └── Ui/                  öffnet die echten Fenster (Smoke-Tests)
├── .github/workflows/       CI: Build und Tests auf Windows
└── docs/                    Dokumentation und KI-Protokoll pro K-Schritt
```

## Dokumentation

- [LB1 - Übersicht für die Bewertung](docs/LB1_Uebersicht.md) mit KI-Protokoll und Reflexion der LB1
- [Architekturentscheide](docs/Architekturentscheide.md)
- [K0 - KI-Protokoll und WPF-Vertiefung](docs/K0_KI_Protokoll.md)
- [K1 - Schichtenarchitektur](docs/K1_Schichtenarchitektur.md)
- [K2 - EF Core](docs/K2_EFCore.md)
- [K3 - Interfaces, Repository, DTOs](docs/K3_Interfaces_Repository_DTOs.md)
- [K4 - Clean Code und Unit Testing](docs/K4_CleanCode_UnitTesting.md)
- [K5 - Git und Kollaboration](docs/K5_Git_Kollaboration.md)
- [Umstellung auf englische Bezeichner](docs/Englische_Bezeichner.md) - Zuordnung alte und neue Namen

## Arbeitsweise im Repository

- Code und Kommentare sind englisch; Texte in der Oberfläche und die Dokumentation deutsch.
- `main` ist immer lauffähig; gearbeitet wird auf `feature/kN-thema`.
- Commit-Messages nach Conventional Commits (`feat:`, `refactor:`, `test:`, `docs:`).
- Jeder Branch kommt über einen Pull Request mit Review nach `main`.
- Jeder Push wird von GitHub Actions auf Windows gebaut und getestet.
