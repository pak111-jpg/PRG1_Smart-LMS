# SchulApp - Dokumente und Fristen

WPF-Desktop-App aus dem Modul PROG1: Schulunterlagen pro Fach ablegen und
Abgabefristen im Blick behalten.

## Starten

Voraussetzung: .NET 10 SDK (Windows).

```
dotnet run --project SchulApp.csproj
```

Tests ausführen (40 Unit Tests):

```
dotnet test
```

Die SQLite-Datenbank `schulapp.db` entsteht beim ersten Start neben der App und wird
über die EF-Core-Migration `InitialCreate` angelegt. Eine `schulapp.db` aus einem
älteren Stand muss vorher gelöscht werden. Wer eine andere Datenbankdatei verwenden will,
kopiert `appsettings.Example.json` nach `appsettings.json` und passt den Wert an.
`appsettings.json` wird nicht versioniert.

## Funktionen

Zwei Entitäten mit 1:N-Beziehung: Ein Fach hat mehrere Dokumente. Beim ersten Start mit
leerer Datenbank legt die App einige Beispieldaten an.

| Entität | Create | Read | Update | Delete |
|---------|--------|------|--------|--------|
| Fach | Name und Lehrperson eingeben, "Fach anlegen" | Fächerliste links mit Lehrperson, Anzahl Dokumente und davon offen; Button "Auswertung" mit dem Abgabestand pro Fach | Fach wählen, "Bearbeiten" unter der Fächerliste | Fach wählen, "Löschen" unter der Fächerliste. Die Rückfrage nennt die Anzahl Dokumente, die mitgelöscht werden |
| Dokument | Fach wählen, Titel, Typ ("Auftrag" oder "Prüfung"), Frist und Datei eingeben, "Dokument ablegen" | Tabelle mit den Dokumenten des gewählten Fachs; Liste "Offene Fristen" über alle Fächer; Button "Alle Dokumente" mit Suche, Filter und Sortierung | "Bearbeiten" in der Zeile des Dokuments | "Löschen" in der Zeile des Dokuments, mit Rückfrage |

Dazu kommen:

- **Abgeben:** "Abgeben" in der Tabelle oder in der Liste "Offene Fristen". Das Dokument
  wird grün und fällt aus den offenen Fristen; "Zurücknehmen" macht es wieder offen.
  Überfällige Dokumente werden rot markiert und oben gezählt.
- **Datei öffnen:** Klick auf den Dateinamen in der Tabelle. Windows öffnet die Datei mit
  dem passenden Programm.

Ungültige Eingaben (leerer oder zu langer Name oder Titel, Fach gibt es schon, Frist
ausserhalb 2000-2099) speichern nichts; die App zeigt einen Hinweis, was zu korrigieren
ist.

## Aufbau

```
SchulApp.sln
├── SchulApp.csproj          WPF-App
│   ├── App.xaml(.cs)        Start: erzeugt Repositories und Services
│   ├── UI/                  Fenster (Code-Behind), kennen nur Services und DTOs;
│   │                        Edit*Window = Bearbeiten-Dialoge
│   ├── Services/            Regeln, Abläufe, Mapping Entity -> DTO
│   ├── Dtos/                Datenobjekte für die UI
│   ├── DataAccess/          Interfaces, Repositories, AppDbContext
│   ├── Models/              Entities Subject und Document
│   └── Migrations/          EF-Core-Migrations
├── SchulApp.Tests/          xUnit-Tests
└── docs/                    Dokumentation und KI-Protokoll pro K-Schritt
```

## Dokumentation

- [Architekturentscheide](docs/Architekturentscheide.md)
- [K0 - KI-Protokoll](docs/K0_KI_Protokoll.md)
- [K1 - Schichtenarchitektur](docs/K1_Schichtenarchitektur.md)
- [K2 - EF Core](docs/K2_EFCore.md)
- [K3 - Interfaces, Repository, DTOs](docs/K3_Interfaces_Repository_DTOs.md)
- [K4 - Clean Code und Unit Testing](docs/K4_CleanCode_UnitTesting.md)
- [K5 - Git und Kollaboration](docs/K5_Git_Kollaboration.md)
