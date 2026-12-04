# K1 - Schichtenarchitektur

Die App ist in drei Schichten aufgeteilt. Jede Schicht kennt nur die direkt
darunterliegende; keine wird übersprungen. Die Bezeichner sind die heutigen, englischen
(in K1 z. B. `FachService` statt `SubjectService`).

## Schichtendiagramm

```mermaid
flowchart TD
    subgraph UI["UI (Ordner UI/, Code-Behind)"]
        MW["MainWindow"]
        DI["Controls/DocumentInput (UserControl)"]
        SW["StatisticsWindow"]
        ADW["AllDocumentsWindow"]
        EW["EditSubjectWindow, EditDocumentWindow"]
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
    SW --> STA
    ADW --> DS
    EW --> SUS
    EW --> DS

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

Seit K3 kennen die Services die Repositories nur über Interfaces, und die UI bekommt
DTOs statt Entities (siehe `K3_Interfaces_Repository_DTOs.md`).

## Wer ruft wen?

| Serviceklasse | Service-Methode | Ruft auf im Repository |
|---------------|-----------------|------------------------|
| StartupService | Initialize() | DbInitializer.Initialize(), SubjectRepository.GetAll(), Add() beider Repositories |
| SubjectService | GetAll() | GetAllWithDocuments() |
| SubjectService | Add(name, teacher) | NameExists(name), Add(subject) |
| SubjectService | Update(subjectId, name, teacher) | GetById(subjectId), NameExists(name, subjectId), Update(subject) |
| SubjectService | Delete(subjectId) | Delete(subjectId) |
| DocumentService | GetBySubject(subjectId) | GetBySubject(subjectId) |
| DocumentService | GetOpenDueDates() | GetOpenDueDates() |
| DocumentService | Search(searchText, filter, sortOrder) | Search(searchText, filter, sortOrder) |
| DocumentService | Add(title, type, filePath, dueDate, subjectId) | Add(document) |
| DocumentService | GetForEdit(documentId), GetFilePathToOpen(documentId) | GetById(documentId) |
| DocumentService | Update(changes) | GetById(id), Update(document) |
| DocumentService | Delete(documentId) | Delete(documentId) |
| DocumentService | ToggleSubmission(document), MarkAsSubmitted(documentId) | SetSubmitted(id, isSubmitted) |
| DocumentService | CountOpen(documents), CountOverdue(documents) | - (rechnen auf der geladenen Liste) |
| StatisticsService | GetStatisticsPerSubject() | SubjectRepository.GetAllWithDocuments() |
| StatisticsService | GetOverallStatistics() | DocumentRepository.GetAll() |

## Kontrolle (B4)

Suche nach `Sqlite`, `AppDbContext` und `using SchulApp.DataAccess` im Ordner `UI/`:
keine Treffer. In `Services/` kommt kein SQL vor.

## Challenge: Zweite Serviceklasse

`StatisticsService` ist eine eigenständige Serviceklasse für die Auswertung des
Abgabestands. Sie ändert keine Daten, sondern rechnet nur: pro Fach und über alle Fächer
die Anzahl Dokumente, abgegebene, offene und überfällige sowie den Fortschritt in
Prozent. Angezeigt wird das im Fenster **Auswertung > Abgabestand pro Fach**
(`StatisticsWindow`). Das Fenster kennt nur den Service, der Service nur die
Repositories.

## Reflexion & KI-Protokoll (K1)

Der Prompt vom 18.09.2026 wurde nicht protokolliert; K1-1 ist aus Commits und Pull
Request rekonstruiert.

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| K1-1 | Umbau in Schichten (18.09.2026, Claude Code) | Sinngemäss: K1-Aufgabenstellung als PDF übergeben; Umbau der K0-App in Schichten, eigener Branch, ein Commit pro Schritt, kein Vorgriff auf K2/K3. | Ordner `Models/`, `DataAccess/`, `Services/`; je eine Serviceklasse für Fächer, Dokumente und Programmstart; eigene Exception für Regelverletzungen; Diagramm und Aufruftabelle (Pull Request [#1](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/1)). | Gut: kleine Commits, Kontrolle und Test in der PR-Beschreibung. Bewusst umbenannt: `FachRepository` zu `FachDataAccess` ("Repository kommt erst in K3"). Korrekturen während des Umbaus sind nicht dokumentiert. | Ein Klassenname soll sagen, was die Klasse heute ist. Ein Commit pro Serviceklasse macht den Umbau einzeln prüfbar. |
| K1-2 | K1 abschliessen (Claude Code) | "K0 ist ready, kannst weitermachen" | Befund: B1-B4, Diagramm und Aufruftabelle vorhanden; offen waren Challenge und KI-Protokoll. | Gut: Vorhandenes wurde nicht neu gemacht. | Die Unterlagen unterscheiden Basis, Vertiefung und Challenge. |
| K1-3 | Zweite Serviceklasse (Challenge) | Teil von K1-2: eigenständige Serviceklasse für eine Auswertung, Zugriff nur über DataAccess. | `StatisticsService`, ein Datenobjekt für die Kennzahlen und das Fenster mit Menüeintrag. | Gut: Die Klasse hält die K1-Regeln ein. Korrigiert werden musste nichts. | Eine Serviceklasse, die nur liest und rechnet, braucht keine eigene Tabelle und keine eigene DataAccess-Klasse. |

- **Welche Prompts habt ihr verwendet, um den Umbau zu planen?** Siehe K1-1 und K1-2,
  jeweils mit den K1-Unterlagen als PDF.
- **Was hat die KI beim Aufteilen gut gemacht - wo musstet ihr korrigieren?** Gut: Umbau
  in kleinen Commits, Regelverletzungen über eine eigene Exception statt über
  Rückgabewerte. Korrekturen sind nicht dokumentiert.
- **Wo wollte die KI zu schnell zu Interfaces, Repository oder EF Core springen?** Der
  Vorgriff steckte schon im K0-Code: Der Starter-Prompt verlangt "Repository-Klassen",
  obwohl es noch kein Repository-Pattern gab. In K1 wurden sie in DataAccess umbenannt.
  Interfaces oder EF Core kamen in K1 nicht dazu.
- **Was ist jetzt einfacher - und was komplizierter?** Einfacher: Eine Regel wie
  "Fachname ist eindeutig" steht an genau einer Stelle, Datenbankcode nur in einem
  Ordner. Komplizierter: Für einen Klick muss man drei Klassen lesen statt eine Methode.
