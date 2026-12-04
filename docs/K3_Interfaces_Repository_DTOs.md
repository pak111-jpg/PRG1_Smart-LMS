# K3 - Interfaces, Repository, DTOs

> Hinweis: Dieses Dokument verwendet die heutigen, englischen Bezeichner. Während K3 waren
> die Namen deutsch (z. B. `FachService` statt `SubjectService`).

Über dem EF-Core-Code aus K2 liegt neu eine formale Ebene: Die Services kennen vom
Datenzugriff nur noch Interfaces, die DataAccess-Klassen sind Repository-Klassen, und
die UI arbeitet mit DTOs statt mit Entities. Die Funktionalität ist gleich geblieben.

Diagramm und Tabelle hier ersetzen den Stand aus `K1_Schichtenarchitektur.md`.

## Schichten nach K3

```mermaid
flowchart TD
    APP["App.xaml.cs (erzeugt Repositories und Services)"]

    subgraph UI["UI (Ordner UI/, Code-Behind) - kennt nur Services und DTOs"]
        MW["MainWindow"]
        ESW["EditSubjectWindow"]
        EDW["EditDocumentWindow"]
    end

    subgraph Service["Service - kennt nur Repository-Interfaces"]
        STS["StartupService"]
        SUS["SubjectService"]
        DS["DocumentService"]
    end

    subgraph Kontrakt["Interfaces"]
        ISR["IRepository&lt;Subject&gt;"]
        IDR["IRepository&lt;Document&gt;"]
        IDBI["IDbInitializer"]
    end

    subgraph DA["DataAccess"]
        BASE["Repository&lt;T&gt; (generische Basisklasse)"]
        SR["SubjectRepository"]
        DR["DocumentRepository"]
        DBI["DbInitializer"]
        CTX["AppDbContext"]
    end

    DB[("SQLite: schulapp.db")]

    APP --> MW
    MW --> STS
    MW --> SUS
    MW --> DS
    MW --> ESW
    MW --> EDW
    ESW --> SUS
    EDW --> DS

    STS --> IDBI
    STS --> ISR
    STS --> IDR
    SUS --> ISR
    SUS --> IDR
    DS --> IDR
    DS --> ISR

    SR -.erbt.-> BASE
    DR -.erbt.-> BASE
    SR -.implementiert.-> ISR
    DR -.implementiert.-> IDR
    DBI -.implementiert.-> IDBI
    BASE --> CTX
    DBI --> CTX
    CTX --> DB
```

Die Mapper (`SubjectMapper`, `DocumentMapper`) gehören zur Service-Schicht; sie kamen in
K4 dazu und sind hier nicht eingezeichnet. Mit der LB1 kamen die Bearbeiten-Dialoge dazu,
am 04.12.2026 die Basisklasse `Repository<T>`, die Methode `Find` und `IDbInitializer`
(Begründung: [Architekturentscheide.md](Architekturentscheide.md), A4 und A6). Alle
Zugriffe der Services auf die Datenbank laufen über Interfaces.

## B1 - Interface

`DataAccess/IRepository.cs` definiert `GetAll`, `GetById`, `Add`, `Update`, `Delete` und
seit 04.12.2026 `Find(filter)`.

**Passen die Methoden für alle Entitäten?** Ja. Beide Repositories erben von der
generischen Basisklasse `Repository<T>` und setzen damit das Interface um
(`SubjectRepository : Repository<Subject>`, `DocumentRepository : Repository<Document>`).
Was die App darüber hinaus braucht, formuliert der Service als Filter; die Datenbank
führt ihn aus:

| Bedarf                              | Im Service gelöst mit                                                       |
|-------------------------------------|-----------------------------------------------------------------------------|
| Zähler in der Fächerliste           | `SubjectService.GetAll`: beide `GetAll()`, Dokumente über `SubjectId` zuordnen (zwei Abfragen) |
| Regel "Fachname ist eindeutig"      | `SubjectService.NameExists`: `Find(s => s.Name == name && s.Id != exceptId)` |
| Dokumente des gewählten Fachs       | `DocumentService.GetBySubject`: `Find(d => d.SubjectId == subjectId)`, dann `OrderBy` |
| Fristenübersicht mit Fachname       | `DocumentService.GetOpenDueDates`: `Find(d => !d.IsSubmitted && d.DueDate != null)` und `GetAll()` der Fächer |
| Kernprozess "abgeben"               | `DocumentService.SetSubmitted`: `GetById`, Eigenschaft setzen, `Update`     |

`Add` gibt nichts mehr zurück (vorher die neue Id): EF Core trägt die Id in die
übergebene Entität ein, der Service liest sie von dort.

## B2 - DataAccess wird Repository

- Die Klassen `FachDataAccess` und `DokumentDataAccess` aus K1/K2 wurden zu
  Repository-Klassen (heute `SubjectRepository` und `DocumentRepository`), umbenannt mit
  `git mv`; der Ordner `DataAccess/` bleibt.
- Alle drei Services bekommen ihre Repositories über den Konstruktor als Interface-Typ.
- Erzeugt werden die konkreten Klassen an genau einer Stelle: `App.xaml.cs`
  (`OnStartup`). Dort entstehen auch die Services; das Hauptfenster bekommt sie über
  seinen Konstruktor und reicht sie an die Unterfenster weiter. `StartupUri` in
  `App.xaml` ist dafür entfallen.

## B3 - DTOs

| Entity / Daten       | DTO                    | Braucht es ein DTO?                                                              |
|----------------------|------------------------|----------------------------------------------------------------------------------|
| `Document`           | `DocumentDto`          | Ja: Die Fristenliste zeigt den Fachnamen, der nur über die Navigation Property erreichbar ist. Dazu kommen fertige Anzeigetexte. |
| `Subject`            | `SubjectDto`           | Ja: Die Fächerliste zeigt zwei Zähler, die aus den Dokumenten berechnet werden; die Navigation Property `Documents` bleibt in der Service-Schicht. |
| `Document` (Bearbeiten) | `DocumentEditDto` | Ja: Der Bearbeiten-Dialog braucht Rohwerte (ganzer Dateipfad, Frist als Datum) statt Anzeigetexte. Dasselbe DTO bringt die Änderungen zurück in den Service. |

Das Mapping geschieht manuell mit `ToDto` und `Select`, ohne AutoMapper. In K3 stand es
in den Serviceklassen, seit K4 in `DocumentMapper` und `SubjectMapper`. Die Entities
enthalten nur noch Tabellenspalten, Navigation Properties und fachliche Regeln
(`Document.DueDateAsDate`, `HasDueDate`, `IsOverdueOn`). Alle Anzeigetexte
(`DueDateDisplay`, `RemainingText`, `StatusText`, `Initials`, ...) werden beim Mapping
berechnet und stehen als einfache Eigenschaften im DTO. Die XAML-Bindings zeigen auf
diese DTO-Eigenschaften.

Die UI (`MainWindow`, `EditSubjectWindow`, `EditDocumentWindow`) verwendet nur noch
DTOs; kein Fenster hat ein `using SchulApp.Models`.

Bewusst **nicht** im DTO:

| Feld                 | Warum nicht                                                                 |
|----------------------|-----------------------------------------------------------------------------|
| `Subject.CreatedAt`  | Wird nirgends angezeigt - internes Feld.                                    |
| `Subject.Documents`  | Die UI braucht nur die zwei Zahlen; die Dokumente lädt sie separat als `DocumentDto`. So verlässt keine Entity die Service-Schicht. |
| `Document.SubjectId` | Fremdschlüssel; die UI braucht nur den Fachnamen.                           |
| `Document.FilePath`  | Angezeigt wird nur der Dateiname (`FileDisplay`).                           |
| `Document.DueDate`   | Rohtext im Speicherformat; die UI bekommt `DueDateDisplay` und `RemainingText`. |

## Wer ruft wen?

| Serviceklasse     | Service-Methode                                    | Aufruf in Repository (über Interface)                          |
|-------------------|----------------------------------------------------|----------------------------------------------------------------|
| StartupService    | Initialize()                                       | IDbInitializer.Initialize(), IRepository<Subject>.GetAll(), IRepository<Subject>.Add(subject), IRepository<Document>.Add(document) |
| SubjectService    | GetAll()                                           | IRepository<Subject>.GetAll(), IRepository<Document>.GetAll()  |
| SubjectService    | Add(name, teacher)                                 | IRepository<Subject>.Find(filter) (Name schon vergeben?), IRepository<Subject>.Add(subject) |
| SubjectService    | Update(subjectId, name, teacher)                   | IRepository<Subject>.GetById(subjectId), IRepository<Subject>.Find(filter) (Name schon vergeben?), IRepository<Subject>.Update(subject) |
| SubjectService    | Delete(subjectId)                                  | IRepository<Subject>.Delete(subjectId)                         |
| DocumentService   | GetBySubject(subjectId)                            | IRepository<Document>.Find(filter)                             |
| DocumentService   | GetOpenDueDates()                                  | IRepository<Document>.Find(filter), IRepository<Subject>.GetAll() |
| DocumentService   | Add(title, type, filePath, dueDate, subjectId)     | IRepository<Document>.Add(document)                            |
| DocumentService   | GetForEdit(documentId)                             | IRepository<Document>.GetById(documentId)                      |
| DocumentService   | Update(changes)                                    | IRepository<Document>.GetById(id), IRepository<Document>.Update(document) |
| DocumentService   | Delete(documentId)                                 | IRepository<Document>.Delete(documentId)                       |
| DocumentService   | GetFilePathToOpen(documentId)                      | IRepository<Document>.GetById(documentId)                      |
| DocumentService   | ToggleSubmission(document)                         | IRepository<Document>.GetById(id), IRepository<Document>.Update(document) |
| DocumentService   | MarkAsSubmitted(documentId)                        | IRepository<Document>.GetById(id), IRepository<Document>.Update(document) |
| DocumentService   | CountOpen(documents), CountOverdue(documents)      | - (rechnen auf der bereits geladenen DTO-Liste)                |
| DocumentService   | GetDocumentTypes()                                 | - (liefert die Konstanten aus `DocumentTypes`)                 |

## B4 - Kontrolle

- Suche nach `new SubjectRepository` / `new DocumentRepository` / `new DbInitializer`: nur
  in `App.xaml.cs`.
- In `Services/` kommen nur die Typen `IRepository<Subject>`, `IRepository<Document>` und
  `IDbInitializer` vor, nie die konkreten Klassen.
- Kein Fenster hat ein `using SchulApp.DataAccess`.

## Reflexion & KI-Protokoll (K3)

Fortsetzung des Protokolls aus K0-K2.

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| K3-1 | Interfaces und Repository (B1, B2) | "Weiter mit K3" - K3-Unterlagen als Vorgabe, bestehender Code als Kontext. | `IRepository<T>`, Umbenennung der DataAccess-Klassen, Konstruktor-Injection in allen Services, Verdrahtung in `App.xaml.cs`. | Gut: Die konkreten Repository-Klassen werden an genau einer Stelle erzeugt (`App.xaml.cs`). Nachteil: Die Commits für Interfaces, Services und UI kompilieren nicht einzeln, erst zusammen - darauf hat die KI hingewiesen. | Konstruktor-Injection braucht kein Framework: Es reicht, die Objekte beim Start von Hand zu erzeugen und zu übergeben. |
| K3-2 | DTOs und Mapping (B3) | Teil von K3-1. | DTOs (heute `DocumentDto` und `SubjectDto`); manuelles Mapping in den Services; Anzeige-Eigenschaften aus den Entities entfernt; Fenster auf DTOs umgestellt. | Gut: Die DTOs verwenden dieselben Eigenschaftsnamen wie vorher die Entities, die XAML-Bindings mussten deshalb nicht geändert werden. Korrigiert in K4: Das Mapping stand zuerst in den Serviceklassen und wurde wegen Single Responsibility in eigene Mapper-Klassen verschoben. | Ein DTO lohnt sich, sobald die UI etwas anderes braucht als die Tabelle hergibt - hier den Fachnamen und fertige Texte. |
| K3-3 | DTO für Fächer (B3) | Teil von K3-1. | DTO für Fächer mit berechneten Kennzahlen. | Gut: Die UI bekommt nur die zwei Zahlen, die Dokumente selbst bleiben in der Service-Schicht. Nebenwirkung des Umbaus: `Add` gibt keine Id mehr zurück, der Service liest sie aus der Entität. | Ein DTO kann berechnete Werte tragen; so verlässt keine Entity die Service-Schicht. |

Fragen aus Kapitel 7 - bitte aus eigener Erfahrung beantworten:

- **Welche Prompts habt ihr verwendet, um Interfaces und Repository-Pattern einzuführen?** Ein einziger: "Weiter mit K3", mit den K3-Unterlagen als PDF und dem bestehenden Code als Kontext. Die drei Einstiegs-Prompts aus den Unterlagen haben wir nicht einzeln verwendet.
- **Was hat die KI beim Mapping Entity/DTO gut gemacht - wo musstet ihr korrigieren?** Gut: Das Mapping ist von Hand geschrieben, und zu jedem DTO steht begründet, welche Felder fehlen. Korrigiert wurde der Ort: In K3 lag das Mapping in den Services, seit K4 in `DocumentMapper` und `SubjectMapper`.
- **Wo wollte die KI zu schnell AutoMapper oder ähnliche Bibliotheken einführen - und wie habt ihr sie zurückgeholt?** Das ist nicht vorgekommen. Die KI hat kein AutoMapper vorgeschlagen; die Unterlagen mit dem Verbot lagen ihr als Vorgabe vor.
- **Bei welcher Entity hat sich ein DTO klar gelohnt - bei welcher nicht? Warum?** Klar gelohnt hat es sich bei `Document`: Die Fristenliste braucht den Fachnamen, und sechs Anzeigetexte fallen aus der Entity weg. Bei `Subject` ist der Nutzen kleiner - das DTO trägt im Wesentlichen zwei Zähler und die Initialen. Ohne es hätte die UI aber weiter eine Entity bekommen, und die Regel "keine Entity verlässt die Service-Schicht" wäre nicht durchgehend gewesen.
