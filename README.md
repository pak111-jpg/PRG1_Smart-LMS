# SchulApp - Dokumente und Fristen

[![Build, Tests und App-Start](https://github.com/pak111-jpg/PRG1_Smart-LMS/actions/workflows/ci.yml/badge.svg)](https://github.com/pak111-jpg/PRG1_Smart-LMS/actions/workflows/ci.yml)

WPF-Desktop-App aus dem Modul PROG1: Schulunterlagen pro Fach ablegen und
Abgabefristen im Blick behalten.

## Starten

Voraussetzung: .NET 10 SDK (Windows).

```
dotnet run --project SchulApp.csproj
```

Tests ausführen (78 Unit Tests):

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
| Fach | Name und Lehrperson eingeben, "Fach anlegen" | Fächerliste links mit Lehrperson, Anzahl Dokumente und davon offen | Fach wählen, "Bearbeiten" unter der Fächerliste | Fach wählen, "Löschen" unter der Fächerliste. Die Rückfrage nennt die Anzahl Dokumente, die mitgelöscht werden |
| Dokument | Fach wählen, Titel, Typ ("Auftrag" oder "Prüfung"), Frist und Datei eingeben, "Dokument ablegen" | Tabelle mit den Dokumenten des gewählten Fachs; Liste "Offene Fristen" über alle Fächer | "Bearbeiten" in der Zeile des Dokuments | "Löschen" in der Zeile des Dokuments, mit Rückfrage |

Dazu kommen:

- **Abgeben:** "Abgeben" in der Tabelle oder in der Liste "Offene Fristen". Das Dokument
  wird grün und fällt aus den offenen Fristen; "Zurücknehmen" macht es wieder offen.
  Überfällige Dokumente werden rot markiert und oben gezählt.
- **Datei öffnen:** Klick auf den Dateinamen in der Tabelle. Windows öffnet die Datei mit
  dem passenden Programm.

### Fehlerbehandlung und Grenzfälle

Ungültige Eingaben speichern nichts; die App zeigt einen Hinweis, was zu korrigieren ist.
Jeder Fall ist mit einem Unit Test abgesichert.

| Fall | Verhalten der App | Test |
|------|-------------------|------|
| Leerer Fachname oder Titel | Hinweis, nichts gespeichert | `Add_EmptyName_…`, `Add_EmptyTitle_…` |
| Fach gibt es schon, auch in anderer Schreibweise ("mathe", " MATHE ", "FRANZÖSISCH" zu "Französisch") | Hinweis "Das Fach … gibt es bereits." | `Add_SameNameInOtherSpelling_ThrowsAndSavesNothing` (3 Fälle) |
| Fach unter eigenem Namen speichern / unter dem Namen eines anderen Fachs | erlaubt / abgelehnt, alter Name bleibt | `Update_OwnNameInOtherSpelling_IsAllowed`, `Update_NameOfAnotherSubject_ThrowsAndKeepsOldName` |
| Zu lange Eingaben (Fach und Lehrperson 50, Titel 120, Dateipfad 260 Zeichen) | Hinweis mit der Höchstlänge; genau die Höchstlänge ist erlaubt | `Add_NameTooLong_…`, `Add_NameWithMaximumLength_IsAccepted`, `Add_TeacherTooLong_…`, `Add_TitleTooLong_…` |
| Unbekannter oder entfernter Dokumenttyp | Hinweis | `Add_UnknownType_…`, `Add_RemovedType_…` (3 Fälle) |
| Frist ausserhalb 2000-2099 (Tippfehler im Jahr) | Hinweis; die Grenzen selbst sind erlaubt | `Add_DueDateOutsidePlausibleRange_…` (2 Fälle), `Add_DueDateOnRangeLimits_IsAccepted` |
| Ungültiges Datum im Feld "Frist" getippt ("31.02.2026") | Hinweis, statt das Datum still zu verwerfen | von Hand (Ereignis `DateValidationError` des DatePickers) |
| Regelverstoss beim Bearbeiten | alte Werte bleiben, der Dialog bleibt mit den Eingaben offen | `Update_EmptyTitle_ThrowsAndKeepsOldValues` |
| Dokument oder Fach wurde inzwischen gelöscht (Abgeben, Bearbeiten) | Hinweis "… gibt es nicht mehr.", Ansicht wird neu geladen | `ToggleSubmission_DeletedDocument_…`, `Update_NonExisting…`, `GetForEdit_NonExistingDocument_…` |
| Datei öffnen ohne verknüpfte Datei / Datei wurde verschoben oder gelöscht | Hinweis mit dem Pfad | `GetFilePathToOpen_NoFileLinked_…`, `GetFilePathToOpen_FileWasDeleted_…` |
| `appsettings.json` enthält kein gültiges JSON | Fehlermeldung beim Start statt Absturz | `DatabaseSettingsTests` (6 Fälle) |
| Fehler der Datenbank / Fehler, den kein Fenster abfängt | Fehlermeldung mit Ursache, die App läuft weiter | `try`/`catch` in jedem Fenster, `App.DispatcherUnhandledException` |

## Vertiefung V-C: Build, Tests und App-Start mit GitHub Actions

Freiwillige Vertiefung aus dem Modulleitfaden (V-C, Deployment & DevOps). Sie trägt bei
zum Kriterium **Codequalität + Testing** ("Tests laufen grün" ist bei jedem Stand
nachgewiesen) und zur **Funktionalität** ("App startet fehlerfrei").

- **Was:** `.github/workflows/ci.yml` läuft bei jedem Push und Pull Request auf einem
  Windows-Rechner von GitHub. Der Ablauf:
  1. App und Tests bauen.
  2. Alle Unit Tests ausführen und die Zeilenabdeckung messen.
  3. Die App veröffentlichen (`dotnet publish`) und als Download "SchulApp-win-x64"
     bereitstellen.
  4. Die veröffentlichte App mit leerer Datenbank starten.
- **Warum:** Ohne CI hiess "Tests laufen grün" nur "lief bei einem von uns". Jetzt ist
  jeder Stand auf `main` und in jedem Pull Request nachweislich gebaut, getestet und
  gestartet; vor dem Mergen eines Pull Requests ist sichtbar, ob der Lauf grün ist.
- **Wie es funktioniert:** Beim App-Start liest die CI das Fenster über UI Automation
  (die Windows-Schnittstelle für Bildschirmleser). Sie verlangt zweierlei. Erstens zeigt
  die Statuszeile "Bereit.", und das tut die App nur, wenn Migration und Laden der Listen
  ohne Fehler durchliefen. Zweitens stehen die Beispiel-Fächer des ersten Starts in der
  Liste. Ergebnis, Testzahl und Abdeckung stehen in der Zusammenfassung jedes Laufs unter
  [Actions](https://github.com/pak111-jpg/PRG1_Smart-LMS/actions/workflows/ci.yml).

## Aufbau

```
SchulApp.sln
├── SchulApp.csproj          WPF-App
│   ├── App.xaml(.cs)        Start: erzeugt Repositories, DbInitializer und Services
│   ├── UI/                  Fenster (Code-Behind), kennen nur Services und DTOs;
│   │                        Edit*Window = Bearbeiten-Dialoge
│   ├── Services/            Regeln, Abläufe, Mapping Entity -> DTO
│   ├── Dtos/                Datenobjekte für die UI
│   ├── DataAccess/          IRepository<T>, generische Basisklasse Repository<T>,
│   │                        Repositories, IDbInitializer, AppDbContext
│   ├── Models/              Entities Subject und Document
│   └── Migrations/          EF-Core-Migrations
├── SchulApp.Tests/          xUnit-Tests
│   └── Fakes/               InMemoryRepository<T> und FakeDbInitializer für die Service-Tests
├── .github/workflows/       CI: Build, Tests und App-Start auf Windows (Vertiefung V-C)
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
