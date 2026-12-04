# K2 - ORM / Entity Framework Core

Der Datenzugriff läuft über EF Core statt über ADO.NET. Umgebaut wurde in K2 nur die
DataAccess-Schicht; die Methodensignaturen blieben gleich, Services und UI wurden nicht
angefasst. Die Bezeichner sind die heutigen, englischen.

## Schema-Vergleich (B2)

Die in K2 generierte Migration `InitialDbCreation` entsprach dem Schema aus K0/K1:
gleiche Tabellen und Spalten, Fremdschlüssel mit ON DELETE CASCADE. Unterschiede:
`Lehrperson` und `Typ` wurden NOT NULL (der Code schrieb dort schon immer einen leeren
Text), `Name` und `Titel` bekamen die Collation NOCASE.

Heute gibt es eine einzige Migration `InitialCreate` mit den englischen Namen; die App
führt sie beim Start mit `Migrate()` aus.

## Vertiefung: Include() und das N+1-Problem

Gemessen an der Fristenübersicht mit den Beispieldaten (4 offene Dokumente mit Frist):

| Variante | SQL-Abfragen |
|----------|--------------|
| `Include(document => document.Subject)` | 1 |
| ohne Include, Fach pro Dokument einzeln nachgeladen | 5 (1 + 4) |

`Include()` lohnt sich, wenn die verbundenen Daten für fast jede Zeile gebraucht werden,
wie der Fachname in der Fristenliste. Es lohnt sich nicht, wenn die Navigation Property
nicht angezeigt wird (`GetBySubject`: das Fach ist schon bekannt).

## Kontrolle (B4)

- Suche nach `SqliteConnection` und `SqliteCommand` im ganzen Projekt: keine Treffer.
- Verhaltensvergleich in K2: Ein Testszenario (Anlegen mit Validierung, Sortierung,
  Abgabe umschalten, Löschen mit Kaskade) lieferte mit EF Core dieselbe Ausgabe wie
  vorher mit ADO.NET.

## Challenge: Datenbindung ans DataGrid

Das Fenster **Dokument > Alle Dokumente** (`AllDocumentsWindow`) zeigt alle Dokumente
über alle Fächer in einem DataGrid.

- Das Code-Behind ruft nur `DocumentService.Search(searchText, filter, sortOrder)` auf.
- `DocumentRepository.Search(...)` setzt ein `IQueryable<Document>` schrittweise
  zusammen: `Include` für den Fachnamen, `FilterByTitle` (`EF.Functions.Like`),
  `FilterByStatus` (`DocumentFilter`) und `Sort` (`DocumentSortOrder`). Erst `ToList()`
  schickt ein einziges SQL-Statement an die Datenbank - gefiltert und sortiert wird in
  SQLite, nicht im Speicher.

## Reflexion & KI-Protokoll (K2)

Der Prompt vom 18.09.2026 wurde nicht protokolliert; K2-1 ist aus Commits und
Sitzungsnotizen rekonstruiert.

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| K2-1 | Umstieg auf EF Core (18.09. bis 23.10.2026) | Sinngemäss: K2-Aufgabenstellung als PDF übergeben; Datenzugriff auf EF Core umstellen, noch keine Interfaces und kein Repository-Pattern. | `AppDbContext`, Navigation Properties, Migration `InitialDbCreation`, beide DataAccess-Klassen auf LINQ, `Include()` für die Fristenübersicht (Pull Request [#2](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/2)). | Probleme: `dotnet ef migrations add` scheiterte unter Linux im WPF-Projekt (gelöst über ein Hilfsprojekt). Die alte `app.db` kennt keine Migrations, deshalb der neue Dateiname `schulapp.db`. Der Pull Request wurde ohne Review gemergt. | Erst die Modellkonfiguration (`ToTable`, `UseCollation`, `OnDelete`) sorgt dafür, dass das Schema dem bisherigen entspricht. |
| K2-2 | K2 abschliessen (Claude Code) | "ok branch ist angelegt kannst mit k2 weiter machen" | Befund: B1-B4 und die Vertiefung vorhanden; offen waren Challenge und KI-Protokoll. | Gut: Vorhandenes wurde nicht neu gemacht. | Vor neuer Arbeit den Stand prüfen lassen. |
| K2-3 | DataGrid mit Filter und Sortierung (Challenge) | Teil von K2-2: ganze Tabelle in einem DataGrid, Daten über die Service-Schicht, Filter und Sortierung als LINQ-Abfrage. | Fenster, Suchmethode in Service und Datenzugriff mit zusammengesetztem `IQueryable`, zwei Enums. | Gut: Die KI hat das Fenster durchgeklickt und selbst einen Fehler gefunden: Die Suche nach "PRÜF" fand "Prüfung" nicht, weil LIKE in SQLite Gross-/Kleinschreibung nur für A-Z ignoriert. Sie hat den Vergleich ergänzt. | Eine LINQ-Abfrage kann korrekt aussehen und trotzdem anders arbeiten als erwartet, weil die Datenbank sie ausführt. Das findet man nur durch Ausprobieren mit echten Daten. |

- **Welche Prompts habt ihr verwendet, um den Umstieg zu planen?** Siehe K2-1 und K2-2,
  jeweils mit den K2-Unterlagen als PDF.
- **Was hat die KI gut gemacht - wo musstet ihr korrigieren?** Gut: Die Methodensignaturen
  blieben gleich, die Service-Schicht musste nicht angepasst werden. Korrigiert: die
  Titelsuche mit Umlauten (K2-3) und die Migration für die englischen Tabellennamen, die
  von Hand auf "Daten kopieren" umgeschrieben wurde.
- **Wo wollte die KI zu schnell Interfaces oder ein Repository-Pattern einführen?** In den
  Commits von K2 ist kein Vorgriff sichtbar: Die Klassen hiessen weiter DataAccess, es
  gab keine Interfaces.
- **Was ist jetzt einfacher - und was ungewohnt?** Einfacher: kein SQL-Text und kein
  Auslesen von Spalten per Index; eine Abfrage ist eine Kette aus `Where` und `OrderBy`.
  Ungewohnt: Man sieht nicht direkt, welches SQL entsteht, und muss wissen, dass die
  Abfrage erst bei `ToList()` läuft.
