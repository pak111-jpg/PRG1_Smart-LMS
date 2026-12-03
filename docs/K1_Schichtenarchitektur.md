# K1 - Schichtenarchitektur

> Hinweis: Dieses Dokument verwendet die heutigen, englischen Bezeichner. Während K1 waren
> die Namen deutsch; die Zuordnung steht in [Englische_Bezeichner.md](Englische_Bezeichner.md).
> Wo sich seit K1 etwas geändert hat, ist das im Text vermerkt.

Die App ist in drei Schichten aufgeteilt. Jede Schicht kennt nur die direkt
darunterliegende - nie umgekehrt, und keine Schicht wird übersprungen.

## Schichtendiagramm

```mermaid
flowchart TD
    subgraph UI["UI (Code-Behind)"]
        MW["MainWindow.xaml / MainWindow.xaml.cs"]
        DI["Controls/DocumentInput (UserControl)"]
        SW["StatisticsWindow.xaml / .xaml.cs"]
        ADW["AllDocumentsWindow.xaml / .xaml.cs"]
    end

    subgraph Service["Service (Business-Logik)"]
        STS["StartupService"]
        SUS["SubjectService"]
        DS["DocumentService"]
        STA["StatisticsService"]
    end

    subgraph DA["DataAccess (Datenzugriff)"]
        DBI["DbInitializer"]
        SR["SubjectRepository"]
        DR["DocumentRepository"]
    end

    DB[("SQLite: schulapp.db")]

    MW --> STS
    MW --> SUS
    MW --> DS
    MW --> DI
    MW --> SW
    SW --> STA
    MW --> ADW
    ADW --> DS

    STS --> DBI
    STS --> SR
    STS --> DR
    SUS --> SR
    DS --> DR
    STA --> SR
    STA --> DR

    DBI --> DB
    SR --> DB
    DR --> DB
```

Was sich seit K1 geändert hat:

- Die Klassen der untersten Schicht hiessen in K1 `FachDataAccess` und
  `DokumentDataAccess` und enthielten SQL-Befehle. Seit K2 arbeiten sie mit EF Core, seit
  K3 sind es Repository-Klassen, die die Services nur noch über Interfaces kennen. Das
  genauere Diagramm dazu steht in `K3_Interfaces_Repository_DTOs.md`.
- Die Datenbankdatei hiess in K1 `app.db`, seit K2 `schulapp.db`.
- Die Klassen in `Models/` (`Subject`, `Document`) wurden in K1 von allen Schichten
  verwendet. Seit K3 bekommt die UI stattdessen DTOs aus dem Ordner `Dtos/`.

## Wer ruft wen?

| Serviceklasse     | Service-Methode                                | Ruft auf in DataAccess                                         |
|-------------------|------------------------------------------------|----------------------------------------------------------------|
| StartupService    | Initialize()                                   | DbInitializer.Initialize() (seit LB1 über das Interface `IDbInitializer`), SubjectRepository.GetAll(), SubjectRepository.Add(), DocumentRepository.Add() |
| SubjectService    | GetAll()                                       | SubjectRepository.GetAllWithDocuments()                        |
| SubjectService    | Add(name, teacher)                             | SubjectRepository.NameExists(name), SubjectRepository.Add(subject) |
| SubjectService    | Delete(subjectId)                              | SubjectRepository.Delete(subjectId)                            |
| DocumentService   | GetBySubject(subjectId)                        | DocumentRepository.GetBySubject(subjectId)                     |
| DocumentService   | GetOpenDueDates()                              | DocumentRepository.GetOpenDueDates()                           |
| DocumentService   | Search(searchText, filter, sortOrder)          | DocumentRepository.Search(searchText, filter, sortOrder)       |
| DocumentService   | Add(title, type, filePath, dueDate, subjectId) | DocumentRepository.Add(document)                               |
| DocumentService   | Delete(documentId)                             | DocumentRepository.Delete(documentId)                          |
| DocumentService   | ToggleSubmission(document)                     | DocumentRepository.SetSubmitted(id, isNowSubmitted)            |
| DocumentService   | MarkAsSubmitted(documentId)                    | DocumentRepository.SetSubmitted(id, true)                      |
| DocumentService   | CountOpen(documents)                           | - (rechnet auf der bereits geladenen Liste)                    |
| DocumentService   | CountOverdue(documents)                        | - (rechnet auf der bereits geladenen Liste)                    |
| StatisticsService | GetStatisticsPerSubject()                      | SubjectRepository.GetAllWithDocuments()                        |
| StatisticsService | GetOverallStatistics()                         | DocumentRepository.GetAll()                                    |

Die Aufrufe laufen seit K3 über die Interfaces `ISubjectRepository` und
`IDocumentRepository`; die Tabelle nennt die Klassen, die dahinterstehen.

## Was liegt wo?

- **UI:** Klicks entgegennehmen, Eingaben weiterreichen, Listen und Statuszeile
  aktualisieren, Rückfragen (MessageBox). Kein SQL, kein `using SchulApp.DataAccess`.
- **Service:** Regeln (Name/Titel nicht leer, Fachname eindeutig, Standardtyp
  "Auftrag"), Speicherformat der Frist, Abgabe-Workflow, Ablauf beim Programmstart.
  Regelverletzungen werden als `ValidationException` gemeldet, die UI zeigt sie
  als Hinweis.
- **DataAccess:** sämtliche Datenbankzugriffe und die Verbindung zur SQLite-Datenbank
  (in K1 als SQL-Befehle, seit K2 über EF Core und LINQ).

## Kontrolle (B4)

Suche nach `Sqlite` in `MainWindow.xaml.cs` und im Ordner `Services/`: keine Treffer.
Dasselbe gilt für `StatisticsWindow.xaml.cs`, `AllDocumentsWindow.xaml.cs` und
`Controls/DocumentInput.xaml.cs`.

## Challenge: Zweite Serviceklasse

`StatisticsService` ist eine eigenständige Serviceklasse für die Auswertung des
Abgabestands. Sie ändert nichts an den Daten, sondern rechnet nur:

- `GetStatisticsPerSubject()` liefert pro Fach die Anzahl Dokumente, abgegebene,
  offene und überfällige Dokumente sowie den Fortschritt in Prozent.
- `GetOverallStatistics()` liefert dieselben Kennzahlen über alle Fächer.

Verwendet wird sie im Fenster **Auswertung > Abgabestand pro Fach…**
(`StatisticsWindow`): eine Tabelle mit einer Zeile pro Fach inkl.
Fortschrittsbalken und einer Summenzeile. Es gelten dieselben Regeln wie für die
anderen Services: Das Fenster kennt nur `StatisticsService`, der Service spricht
nur über die Repositories mit der Datenbank.

## Vertiefung C: Mehrere Projekte in einer Solution

Nicht umgesetzt (freiwillig). Service- und DataAccess-Schicht liegen weiterhin
als Ordner im WPF-Projekt. Seit K4 gibt es eine Solution mit zwei Projekten, das zweite
ist aber das Testprojekt `SchulApp.Tests`, kein Backend-Projekt.

## Reflexion & KI-Protokoll (K1)

Fortsetzung des Protokolls aus `K0_KI_Protokoll.md`.

Die Prompts vom 18.09.2026 wurden damals nicht protokolliert. Die mit "Sinngemäss:" markierten
Einträge sind aus Commits, Pull Request und Sitzungsnotizen rekonstruiert, nicht wörtlich.

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| K1-1 | Analyse und Struktur (18.09.2026) | Sinngemäss: Die K1-Aufgabenstellung als PDF übergeben mit dem Auftrag, die K0-App nach diesen Vorgaben in Schichten umzubauen. Vorgaben dabei: eigener Branch, ein Commit pro Schritt, kein Vorgriff auf spätere Kapitel (noch kein EF Core, keine Interfaces). Umgesetzt mit Claude Code (so in der Beschreibung von Pull Request [#1](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/1) vermerkt). | Commit `cdd6866`: Ordner `Models/`, `DataAccess/` und `Services/`; die Klassen `FachRepository` und `DokumentRepository` aus K0 heissen neu `FachDataAccess` und `DokumentDataAccess`. | Laut PR-Beschreibung wurde die Umbenennung bewusst gemacht: "Repository kommt erst in K3". Weitere Korrekturen aus dieser Sitzung sind nicht dokumentiert. | Aus der PR-Beschreibung ablesbar: Ein Klassenname soll sagen, was die Klasse heute ist. `FachRepository` war in K0/K1 noch kein Repository im Sinn des Patterns. |
| K1-2 | Umbau in Services (18.09.2026) | Sinngemäss: Teil von K1-1: die Logik aus dem Code-Behind in Serviceklassen verschieben, sodass das Fenster nur noch Services aufruft. Umgesetzt mit Claude Code (so in der Beschreibung von Pull Request [#1](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/1) vermerkt). | Commits `b813b46`, `ab230d1`, `6df3c9f`: eine Serviceklasse für Fächer (Regeln "Name nicht leer" und "Name eindeutig"), eine für Dokumente (Titel-Regel, Standardtyp, Frist-Format, Abgabe-Workflow, Zähler) und eine für den Programmstart; dazu eine eigene Exception für Regelverletzungen. | Laut PR-Beschreibung ein Commit pro Schritt, gebaut auf Windows mit Visual Studio und .NET 10 SDK und von Hand durchgeklickt: Start mit Beispieldaten, Fach und Dokument anlegen inklusive Validierung, Abgabe umschalten, Löschen. Weitere Korrekturen aus dieser Sitzung sind nicht dokumentiert. | Aus den Commits ablesbar: Ein Commit pro Serviceklasse macht den Umbau Schritt für Schritt nachvollziehbar und einzeln prüfbar. |
| K1-3 | Kontrolle und Pull Request (18. bis 21.09.2026) | Sinngemäss: Teil von K1-1: die Kontrolle aus Aufgabe B4 durchführen, Schichtendiagramm und Aufruftabelle schreiben, Pull Request für das Review stellen. Umgesetzt mit Claude Code (so in der Beschreibung von Pull Request [#1](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/1) vermerkt). | Commit `4cdaaa1`: Schichtendiagramm und Aufruftabelle. Pull Request [#1](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/1) mit den Abschnitten Was, Kontrolle (B4), Test und "Bitte gegenlesen". | Kontrolle laut PR: Code-Behind und `Services/` enthalten kein `Sqlite`, kein `DbInitializer` und kein `using SchulApp.DataAccess` mehr. Der Pull Request wurde von einem Teammitglied erstellt und drei Tage später von einem anderen gemergt; schriftliche Review-Kommentare gibt es nicht. Weitere Korrekturen aus dieser Sitzung sind nicht dokumentiert. | Im PR festgehalten: Nach einem frischen Clone einmal `dotnet restore` ausführen, sonst bricht der Build mit NETSDK1004 ab. |
| K1-4 | K1 abschliessen (Claude Code) | "K0 ist ready, kannst weitermachen" - Abgleich des Projekts mit den K1-Aufgaben. | Befund: B1-B4, Schichtendiagramm und Aufruftabelle waren vorhanden; offen waren die Challenge (zweite Serviceklasse) und das KI-Protokoll. | Gut: Vorhandenes wurde nicht neu gemacht. Bewusst weggelassen: Vertiefung C (eigenes Backend-Projekt), weil sie freiwillig ist und die ganze Projektstruktur umbaut. | Die Unterlagen unterscheiden Basis, Vertiefung und Challenge; nur die Basis ist Pflicht. |
| K1-5 | Zweite Serviceklasse (Challenge) | Teil von K1-4: eigenständige Serviceklasse für eine Auswertung, Zugriff nur über DataAccess. | Die Serviceklasse für die Auswertung (heute `StatisticsService`), ein Datenobjekt für die Kennzahlen (heute `SubjectStatisticsDto`), eine Methode, die alle Dokumente liefert, und das Fenster (heute `StatisticsWindow`) mit Menüeintrag. | Gut: Die neue Klasse hält die K1-Regeln ein - keine Interfaces, Zugriff nur über die DataAccess-Schicht. Korrigiert werden musste nichts. | Eine Serviceklasse, die nur liest und rechnet, braucht keine eigene Tabelle und keine eigene DataAccess-Klasse; sie verwendet die bestehenden. |

Fragen aus Kapitel 7 - bitte aus eigener Erfahrung beantworten:

- **Welche Prompts habt ihr verwendet, um den Umbau zu planen?** Der Wortlaut vom 18.09.2026 wurde nicht protokolliert (Claude Code, siehe Pull Request [#1](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/1)). Sinngemäss: Wir haben die K1-Aufgabenstellung als PDF übergeben und den Umbau nach diesen Vorgaben verlangt, mit eigenem Branch, einem Commit pro Schritt und ohne Vorgriff auf K2 und K3. Für den Abschluss am 13.11.2026 war der Prompt "K0 ist ready, kannst weitermachen", zusammen mit den K1-Unterlagen als PDF.
- **Was hat die KI beim Aufteilen der Schichten gut gemacht - wo musstet ihr korrigieren?** Gut: Der Umbau erfolgte in kleinen Commits (Ordner, dann eine Serviceklasse nach der anderen), Regelverletzungen laufen über eine eigene Exception statt über Rückgabewerte, und die PR-Beschreibung hält Kontrolle und Test fest. Korrekturen während des Umbaus sind nicht dokumentiert.
- **Wo wollte die KI zu schnell zu Interfaces, Repository oder EF Core springen - und wie habt ihr sie zurückgeholt?** Der Vorgriff steckte schon im K0-Code: Der Starter-Prompt aus den Unterlagen verlangt "Repository-Klassen", die Klassen hiessen deshalb `FachRepository` und `DokumentRepository`, obwohl es noch kein Repository-Pattern gab. In K1 wurden sie in DataAccess umbenannt, mit der Begründung im Pull Request: "Repository kommt erst in K3". Interfaces oder EF Core kamen in K1 nicht dazu. Auffällig ist aber, dass K2 am selben Tag committet wurde wie K1; getrennt sind die beiden Schritte nur durch ihre Branches und Pull Requests.
- **Was ist an eurer App jetzt einfacher als vorher - und was ist (noch) komplizierter geworden?** Einfacher: Eine Regel wie "Fachname ist eindeutig" steht an genau einer Stelle im Service, und Datenbankcode gibt es nur noch in einem Ordner. Komplizierter: Für einen einzigen Klick muss man jetzt drei Klassen lesen statt eine Methode, und es gibt deutlich mehr Dateien.
