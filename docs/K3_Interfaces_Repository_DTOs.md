# K3 - Interfaces, Repository, DTOs

Die Services kennen vom Datenzugriff nur noch Interfaces, die DataAccess-Klassen sind
Repository-Klassen, und die UI arbeitet mit DTOs statt mit Entities. Die Bezeichner sind
die heutigen, englischen.

## Wer ruft wen?

Die Übersichtstabelle (welche Service-Methode welche Repository-Methode aufruft) steht in
`K1_Schichtenarchitektur.md`; seit K3 laufen alle diese Aufrufe über die Interfaces
`ISubjectRepository` und `IDocumentRepository`.

## B1 - Interface

`DataAccess/IRepository.cs` definiert `GetAll`, `GetById`, `Add`, `Update`, `Delete`.

**Passen die fünf Methoden für alle Entitäten?** Als Grundlage ja, aber sie reichen
nicht. Pro Entität gibt es ein abgeleitetes Interface mit den Zusätzen:

| Interface | Zusätzliche Methoden | Wozu |
|-----------|----------------------|------|
| `ISubjectRepository` | `GetAllWithDocuments()` | Fächerliste und Auswertung brauchen die Dokumente dazu |
| | `NameExists(name, exceptId)` | Regel "Fachname ist eindeutig" |
| `IDocumentRepository` | `GetBySubject(subjectId)` | Dokumente des gewählten Fachs |
| | `GetOpenDueDates()` | Fristenübersicht |
| | `Search(searchText, filter, sortOrder)` | Fenster "Alle Dokumente" |
| | `SetSubmitted(id, isSubmitted)` | Kernprozess, ändert genau eine Spalte |

## B2 - DataAccess wird Repository

- Alle vier Services bekommen ihre Repositories über den Konstruktor als Interface-Typ.
- Die konkreten Klassen werden an genau einer Stelle erzeugt: `App.xaml.cs`
  (`OnStartup`). Dort entstehen auch die Services; das Hauptfenster bekommt sie über
  seinen Konstruktor und reicht sie an die Unterfenster weiter.

## B3 - DTOs

| Entity / Daten | DTO | Braucht es ein DTO? |
|----------------|-----|---------------------|
| `Document` | `DocumentDto` | Ja: Fristenliste und "Alle Dokumente" zeigen den Fachnamen, der nur über die Navigation Property erreichbar ist; dazu fertige Anzeigetexte. |
| `Subject` | `SubjectDto` | Ja (Challenge): enthält zwei aus den Dokumenten berechnete Kennzahlen. |
| `Document` (Bearbeiten) | `DocumentEditDto` | Ja: Der Dialog braucht Rohwerte (ganzer Dateipfad, Frist als Datum) und bringt die Änderungen zurück in den Service. |
| Auswertung | `SubjectStatisticsDto` | Reines Ergebnisobjekt von `StatisticsService`. |

Das Mapping geschieht manuell in `DocumentMapper` und `SubjectMapper`, ohne AutoMapper.
Die Entities enthalten nur Tabellenspalten, Navigation Properties und fachliche Regeln
(`IsOverdueOn`). Alle Anzeigetexte (`DueDateDisplay`, `RemainingText`, `StatusText`,
`Initials`) werden beim Mapping berechnet; die XAML-Bindings zeigen auf diese
DTO-Eigenschaften.

## B4 - Kontrolle

- `new SubjectRepository` / `new DocumentRepository`: nur in `App.xaml.cs`.
- In `Services/` kommen nur `ISubjectRepository` und `IDocumentRepository` vor, nie die
  konkreten Klassen.
- Kein Fenster hat ein `using SchulApp.DataAccess`; keine Entity verlässt die
  Service-Schicht.

## Vertiefung: Generische Basisklasse

`DataAccess/Repository.cs` setzt die fünf Standardmethoden einmal mit `context.Set<T>()`
um; `SubjectRepository` und `DocumentRepository` erben davon.

- Übernommen: `GetById` und `Delete` (beide), `GetAll` (Dokumente).
- Überschrieben: `GetAll` bei Fächern (alphabetisch), `Add`/`Update` in beiden - dort
  werden nur die Texte bereinigt, gespeichert wird über `base.Add` / `base.Update`.
- Eingespart: Die beiden Repository-Klassen schrumpften zusammen von 279 auf 204 Zeilen
  (Basisklasse damals 51 Zeilen). Speichern, Ändern und Löschen stehen nur einmal im Code.

## Challenge: Zweites DTO mit komplexerem Mapping

`SubjectMapper.ToDto` bildet `SubjectDto` aus einem `Subject` samt Navigation Property
`Documents` und berechnet `DocumentCount` und `OpenCount`. Sichtbar in der Fächerliste:
"M. Keller · 3 Dokumente · 2 offen".

Bewusst nicht im DTO: `Subject.CreatedAt` (wird nicht angezeigt), `Subject.Documents`
(die UI braucht nur die zwei Zahlen), `Document.SubjectId` (die UI braucht den
Fachnamen) und `Document.DueDate` als Rohtext (die UI bekommt `DueDateDisplay`).

## Reflexion & KI-Protokoll (K3)

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| K3-1 | Interfaces und Repository (B1, B2) | "Weiter mit K3" - K3-Unterlagen als Vorgabe, bestehender Code als Kontext. | `IRepository<T>`, abgeleitete Interfaces, Konstruktor-Injection in allen Services, Verdrahtung in `App.xaml.cs`. | Gut: Die konkreten Klassen werden an genau einer Stelle erzeugt. Nachteil: Die Commits für Interfaces, Services und UI kompilieren nicht einzeln - darauf hat die KI hingewiesen. | Konstruktor-Injection braucht kein Framework: Es reicht, die Objekte beim Start von Hand zu erzeugen und zu übergeben. |
| K3-2 | DTOs und Mapping (B3) | Teil von K3-1. | Drei DTOs, manuelles Mapping, Fenster auf DTOs umgestellt. | Gut: Die DTOs haben dieselben Eigenschaftsnamen wie vorher die Entities, die XAML-Bindings blieben gleich. Korrigiert in K4: Das Mapping stand zuerst in den Serviceklassen und kam wegen Single Responsibility in eigene Mapper-Klassen. | Ein DTO lohnt sich, sobald die UI etwas anderes braucht, als die Tabelle hergibt. |
| K3-3 | Basisklasse und zweites DTO (Vertiefung, Challenge) | Teil von K3-1. | `Repository<T>` mit `context.Set<T>()`; DTO für Fächer mit berechneten Kennzahlen. | Gut: Löschen und Laden per Id stehen nur einmal im Code. Nebenwirkung: `Add` gibt keine Id mehr zurück, der Service liest sie aus der Entität. | `context.Set<T>()` liefert die Tabelle zu einem beliebigen Entity-Typ. |

- **Welche Prompts habt ihr verwendet?** Einen: "Weiter mit K3", mit den K3-Unterlagen
  als PDF.
- **Was hat die KI beim Mapping gut gemacht - wo musstet ihr korrigieren?** Gut: Das
  Mapping ist von Hand geschrieben, und zu jedem DTO ist begründet, welche Felder fehlen.
  Korrigiert wurde der Ort (seit K4 in den Mapper-Klassen).
- **Wo wollte die KI zu schnell AutoMapper einführen?** Das ist nicht vorgekommen; die
  Unterlagen mit dem Verbot lagen ihr als Vorgabe vor.
- **Bei welcher Entity hat sich ein DTO klar gelohnt - bei welcher nicht?** Klar gelohnt
  bei `Document`: Die Listen brauchen den Fachnamen, und die Anzeigetexte fallen aus der
  Entity weg. Bei `Subject` ist der Nutzen kleiner (zwei Zähler und die Initialen). Ohne
  es hätte die UI aber weiter eine Entity bekommen.
