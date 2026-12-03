# K3 - Interfaces, Repository, DTOs

> Hinweis: Dieses Dokument verwendet die heutigen, englischen Bezeichner. Während K3 waren
> die Namen deutsch (z. B. `FachService` statt `SubjectService`); die Zuordnung steht in
> [Englische_Bezeichner.md](Englische_Bezeichner.md).

Über dem EF-Core-Code aus K2 liegt neu eine formale Ebene: Die Services kennen vom
Datenzugriff nur noch Interfaces, die DataAccess-Klassen sind Repository-Klassen, und
die UI arbeitet mit DTOs statt mit Entities. Die Funktionalität ist gleich geblieben.

Diagramm und Tabelle hier ersetzen den Stand aus `K1_Schichtenarchitektur.md`.

## Schichten nach K3

```mermaid
flowchart TD
    APP["App.xaml.cs (erzeugt Context-Factory, Repositories und Services)"]

    subgraph UI["UI (Code-Behind) - kennt nur Services und DTOs"]
        MW["MainWindow"]
        DI["Controls/DocumentInput"]
        SW["StatisticsWindow"]
        ADW["AllDocumentsWindow"]
        ESW["EditSubjectWindow"]
        EDW["EditDocumentWindow"]
    end

    subgraph Service["Service - kennt nur Repository-Interfaces"]
        STS["StartupService"]
        SUS["SubjectService"]
        DS["DocumentService"]
        STA["StatisticsService"]
    end

    subgraph Kontrakt["Interfaces"]
        ISR["ISubjectRepository : IRepository&lt;Subject&gt;"]
        IDR["IDocumentRepository : IRepository&lt;Document&gt;"]
        IDBI["IDbInitializer"]
    end

    subgraph DA["DataAccess"]
        SR["SubjectRepository : Repository&lt;Subject&gt;"]
        DR["DocumentRepository : Repository&lt;Document&gt;"]
        DBI["DbInitializer"]
        FAC["AppDbContextFactory : IDbContextFactory"]
        CTX["AppDbContext"]
    end

    DB[("SQLite: schulapp.db")]

    APP --> MW
    MW --> DI
    MW --> SW
    MW --> ADW
    MW --> STS
    MW --> SUS
    MW --> DS
    SW --> STA
    ADW --> DS
    MW --> ESW
    MW --> EDW
    ESW --> SUS
    EDW --> DS
    EDW --> DI

    STS --> IDBI
    STS --> ISR
    STS --> IDR
    SUS --> ISR
    DS --> IDR
    STA --> ISR
    STA --> IDR

    SR -.implementiert.-> ISR
    DR -.implementiert.-> IDR
    DBI -.implementiert.-> IDBI
    SR --> FAC
    DR --> FAC
    DBI --> FAC
    FAC --> CTX
    CTX --> DB
```

Die Mapper (`SubjectMapper`, `DocumentMapper`) gehören zur Service-Schicht; sie kamen in
K4 dazu und sind hier nicht eingezeichnet. Mit der LB1 kamen die Bearbeiten-Dialoge, das
Interface `IDbInitializer` und die `AppDbContextFactory` dazu (Begründung in
[Architekturentscheide.md](Architekturentscheide.md), A6).

## B1 - Interface

`DataAccess/IRepository.cs` definiert `GetAll`, `GetById`, `Add`, `Update`, `Delete`.

**Passen die fünf Methoden für alle Entitäten?** Als Grundlage ja, aber sie reichen
nicht. Deshalb gibt es pro Entität ein abgeleitetes Interface mit den Zusätzen:

| Interface             | Zusätzliche Methoden                                  | Wozu                                               |
|-----------------------|-------------------------------------------------------|----------------------------------------------------|
| `ISubjectRepository`  | `GetAllWithDocuments()`                               | Fächerliste und Auswertung brauchen die Dokumente dazu |
|                       | `NameExists(name, exceptId)`                          | Regel "Fachname ist eindeutig"                     |
| `IDocumentRepository` | `GetBySubject(subjectId)`                             | Dokumente des gewählten Fachs                      |
|                       | `GetOpenDueDates()`                                   | Fristenübersicht                                   |
|                       | `Search(searchText, filter, sortOrder)`               | Fenster "Alle Dokumente"                           |
|                       | `SetSubmitted(id, isSubmitted)`                       | Kernprozess, ändert genau eine Spalte              |

`Add` gibt nichts mehr zurück (vorher die neue Id): EF Core trägt die Id in die
übergebene Entität ein, der Service liest sie von dort.

## B2 - DataAccess wird Repository

- Die Klassen `FachDataAccess` und `DokumentDataAccess` aus K1/K2 wurden zu
  Repository-Klassen (heute `SubjectRepository` und `DocumentRepository`), umbenannt mit
  `git mv`; der Ordner `DataAccess/` bleibt.
- Alle vier Services bekommen ihre Repositories über den Konstruktor als Interface-Typ.
- Erzeugt werden die konkreten Klassen an genau einer Stelle: `App.xaml.cs`
  (`OnStartup`). Dort entstehen auch die Services; das Hauptfenster bekommt sie über
  seinen Konstruktor und reicht sie an die Unterfenster weiter. `StartupUri` in
  `App.xaml` ist dafür entfallen.

## B3 - DTOs

| Entity / Daten       | DTO                    | Braucht es ein DTO?                                                              |
|----------------------|------------------------|----------------------------------------------------------------------------------|
| `Document`           | `DocumentDto`          | Ja: Die Fristenliste und "Alle Dokumente" zeigen den Fachnamen, der nur über die Navigation Property erreichbar ist. Dazu kommen fertige Anzeigetexte. |
| `Subject`            | `SubjectDto`           | Ja (Challenge): enthält zwei aus den Dokumenten berechnete Kennzahlen.           |
| Auswertung           | `SubjectStatisticsDto` | War schon ein reines Datenobjekt im Ordner `Models/`, jetzt bei den DTOs.        |
| `Document` (Bearbeiten, seit LB1) | `DocumentEditDto` | Ja: Der Bearbeiten-Dialog braucht Rohwerte (ganzer Dateipfad, Frist als Datum) statt Anzeigetexte. Dasselbe DTO bringt die Änderungen zurück in den Service. |

Das Mapping geschieht manuell mit `ToDto` und `Select`, ohne AutoMapper. In K3 stand es
in den Serviceklassen, seit K4 in `DocumentMapper` und `SubjectMapper`. Die Entities
enthalten nur noch Tabellenspalten, Navigation Properties und fachliche Regeln
(`Document.DueDateAsDate`, `HasDueDate`, `IsOverdueOn`). Alle Anzeigetexte
(`DueDateDisplay`, `RemainingText`, `StatusText`, `Initials`, ...) werden beim Mapping
berechnet und stehen als einfache Eigenschaften im DTO. Die XAML-Bindings zeigen auf
diese DTO-Eigenschaften.

Die UI (`MainWindow`, `StatisticsWindow`, `AllDocumentsWindow` und seit LB1
`EditSubjectWindow`, `EditDocumentWindow`) verwendet nur noch DTOs. `SchulApp.Models` braucht einzig `AllDocumentsWindow` noch - für die Enums
`DocumentFilter` und `DocumentSortOrder`.

## Wer ruft wen?

| Serviceklasse     | Service-Methode                                    | Aufruf in Repository (über Interface)                          |
|-------------------|----------------------------------------------------|----------------------------------------------------------------|
| StartupService    | Initialize()                                       | IDbInitializer.Initialize(), ISubjectRepository.GetAll(), ISubjectRepository.Add(subject), IDocumentRepository.Add(document) |
| SubjectService    | GetAll()                                           | ISubjectRepository.GetAllWithDocuments()                       |
| SubjectService    | Add(name, teacher)                                 | ISubjectRepository.NameExists(name), ISubjectRepository.Add(subject) |
| SubjectService    | Update(subjectId, name, teacher) (seit LB1)        | ISubjectRepository.GetById(subjectId), ISubjectRepository.NameExists(name, subjectId), ISubjectRepository.Update(subject) |
| SubjectService    | Delete(subjectId)                                  | ISubjectRepository.Delete(subjectId)                           |
| DocumentService   | GetBySubject(subjectId)                            | IDocumentRepository.GetBySubject(subjectId)                    |
| DocumentService   | GetOpenDueDates()                                  | IDocumentRepository.GetOpenDueDates()                          |
| DocumentService   | Search(searchText, filter, sortOrder)              | IDocumentRepository.Search(searchText, filter, sortOrder)      |
| DocumentService   | Add(title, type, filePath, dueDate, subjectId)     | IDocumentRepository.Add(document)                              |
| DocumentService   | GetForEdit(documentId) (seit LB1)                  | IDocumentRepository.GetById(documentId)                        |
| DocumentService   | Update(changes) (seit LB1)                         | IDocumentRepository.GetById(id), IDocumentRepository.Update(document) |
| DocumentService   | Delete(documentId)                                 | IDocumentRepository.Delete(documentId)                         |
| DocumentService   | ToggleSubmission(document)                         | IDocumentRepository.SetSubmitted(id, isNowSubmitted)           |
| DocumentService   | MarkAsSubmitted(documentId)                        | IDocumentRepository.SetSubmitted(id, true)                     |
| DocumentService   | CountOpen(documents), CountOverdue(documents)      | - (rechnen auf der bereits geladenen DTO-Liste)                |
| DocumentService   | GetDocumentTypes()                                 | - (liefert die Konstanten aus `DocumentTypes`)                 |
| StatisticsService | GetStatisticsPerSubject()                          | ISubjectRepository.GetAllWithDocuments()                       |
| StatisticsService | GetOverallStatistics()                             | IDocumentRepository.GetAll()                                   |

## B4 - Kontrolle

- Suche nach `new SubjectRepository` / `new DocumentRepository`: nur in `App.xaml.cs`.
- In `Services/` kommen nur die Typen `ISubjectRepository` und `IDocumentRepository` vor,
  nie die konkreten Klassen.
- Kein Fenster hat ein `using SchulApp.DataAccess`.

## Vertiefung: Generische Basisklasse

`DataAccess/Repository.cs` setzt die fünf Standardmethoden einmal mit
`context.Set<T>()` um. `SubjectRepository` und `DocumentRepository` erben davon.

- Aus der Basisklasse übernommen: `GetById` und `Delete` (beide Repositories), `GetAll`
  (Dokumente).
- Überschrieben: `GetAll` bei Fächern (alphabetisch), `Add`/`Update` in beiden - dort
  werden nur noch die Texte bereinigt (`Normalize`), gespeichert wird über `base.Add` /
  `base.Update`.
- Eingespart: Die beiden Klassen sind in K3 zusammen von 279 auf 204 Zeilen geschrumpft,
  die Basisklasse hat 51 Zeilen. Wichtiger als die Zeilenzahl: Speichern, Ändern und
  Löschen stehen nur noch einmal im Code, und eine dritte Entität bekäme alle fünf
  Methoden mit einer einzigen Zeile Klassendeklaration.

## Challenge: Zweites DTO mit komplexerem Mapping

`SubjectDto` wird in `SubjectMapper.ToDto` aus einem `Subject` samt seiner Navigation
Property `Documents` gebildet. Das Mapping enthält zwei Berechnungen:

- `DocumentCount` = Anzahl Dokumente des Fachs,
- `OpenCount` = Anzahl Dokumente mit `IsSubmitted == false`.

Sichtbar in der Fächerliste: "M. Keller · 3 Dokumente · 2 offen". Der Zusatz "offen"
kam in K3 dazu und erscheint nur, wenn etwas offen ist.

Bewusst **nicht** im DTO:

| Feld                 | Warum nicht                                                                 |
|----------------------|-----------------------------------------------------------------------------|
| `Subject.CreatedAt`  | Wird nirgends angezeigt - internes Feld.                                    |
| `Subject.Documents`  | Die UI braucht nur die zwei Zahlen; die Dokumente lädt sie separat als `DocumentDto`. So verlässt keine Entity die Service-Schicht. |
| `Document.SubjectId` | Fremdschlüssel; die UI braucht nur den Fachnamen.                           |
| `Document.FilePath`  | Angezeigt wird nur der Dateiname (`FileDisplay`).                           |
| `Document.DueDate`   | Rohtext im Speicherformat; die UI bekommt `DueDateDisplay` und `RemainingText`. |

Abwägung gegenüber K2: Vorher zählte die Datenbank die Dokumente pro Fach (mit
`Select` und `Count` in der Abfrage), jetzt werden die Dokumente mit `Include()` geladen
und im Mapping gezählt. Das ist bei den Datenmengen dieser App unproblematisch und
bleibt eine einzige Abfrage.

## Reflexion & KI-Protokoll (K3)

Fortsetzung des Protokolls aus K0-K2.

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| K3-1 | Interfaces und Repository (B1, B2) | "Weiter mit K3" - K3-Unterlagen als Vorgabe, bestehender Code als Kontext. | `IRepository<T>`, abgeleitete Interfaces pro Entität, Umbenennung der DataAccess-Klassen, Konstruktor-Injection in allen Services, Verdrahtung in `App.xaml.cs`. | Gut: Die konkreten Repository-Klassen werden an genau einer Stelle erzeugt (`App.xaml.cs`). Nachteil: Die Commits für Interfaces, Services und UI kompilieren nicht einzeln, erst zusammen - darauf hat die KI hingewiesen. | Konstruktor-Injection braucht kein Framework: Es reicht, die Objekte beim Start von Hand zu erzeugen und zu übergeben. |
| K3-2 | DTOs und Mapping (B3) | Teil von K3-1. | Drei DTOs (heute `DocumentDto`, `SubjectDto`, `SubjectStatisticsDto`); manuelles Mapping in den Services; Anzeige-Eigenschaften aus den Entities entfernt; Fenster auf DTOs umgestellt. | Gut: Die DTOs verwenden dieselben Eigenschaftsnamen wie vorher die Entities, die XAML-Bindings mussten deshalb nicht geändert werden. Korrigiert in K4: Das Mapping stand zuerst in den Serviceklassen und wurde wegen Single Responsibility in eigene Mapper-Klassen verschoben. | Ein DTO lohnt sich, sobald die UI etwas anderes braucht als die Tabelle hergibt - hier den Fachnamen und fertige Texte. |
| K3-3 | Generische Basisklasse und zweites DTO (Vertiefung, Challenge) | Teil von K3-1. | `Repository<T>` mit `context.Set<T>()`; DTO für Fächer mit berechneten Kennzahlen. | Gut: Löschen und Laden per Id stehen nur noch einmal im Code. Nebenwirkung: `Add` gibt keine Id mehr zurück, der Service liest sie aus der Entität. | `context.Set<T>()` liefert die Tabelle zu einem beliebigen Entity-Typ; damit lassen sich die Standardmethoden einmal für alle schreiben. |

Fragen aus Kapitel 7 - bitte aus eigener Erfahrung beantworten:

- **Welche Prompts habt ihr verwendet, um Interfaces und Repository-Pattern einzuführen?** Ein einziger: "Weiter mit K3", mit den K3-Unterlagen als PDF und dem bestehenden Code als Kontext. Die drei Einstiegs-Prompts aus den Unterlagen haben wir nicht einzeln verwendet.
- **Was hat die KI beim Mapping Entity/DTO gut gemacht - wo musstet ihr korrigieren?** Gut: Das Mapping ist von Hand geschrieben, und zu jedem DTO steht begründet, welche Felder fehlen. Korrigiert wurde der Ort: In K3 lag das Mapping in den Services, seit K4 in `DocumentMapper` und `SubjectMapper`.
- **Wo wollte die KI zu schnell AutoMapper oder ähnliche Bibliotheken einführen - und wie habt ihr sie zurückgeholt?** Das ist nicht vorgekommen. Die KI hat kein AutoMapper vorgeschlagen; die Unterlagen mit dem Verbot lagen ihr als Vorgabe vor.
- **Bei welcher Entity hat sich ein DTO klar gelohnt - bei welcher nicht? Warum?** Klar gelohnt hat es sich bei `Document`: Fristenliste und Gesamtübersicht brauchen den Fachnamen, und sechs Anzeigetexte fallen aus der Entity weg. Bei `Subject` ist der Nutzen kleiner - das DTO trägt im Wesentlichen zwei Zähler und die Initialen. Ohne es hätte die UI aber weiter eine Entity bekommen, und die Regel "keine Entity verlässt die Service-Schicht" wäre nicht durchgehend gewesen.
