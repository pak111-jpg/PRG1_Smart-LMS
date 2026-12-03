# K2 - ORM / Entity Framework Core

> Hinweis: Dieses Dokument verwendet die heutigen, englischen Bezeichner. Während K2 waren
> die Namen deutsch; die Zuordnung steht in [Englische_Bezeichner.md](Englische_Bezeichner.md).
> Wo sich seit K2 etwas geändert hat, ist das im Text vermerkt.

Der Datenzugriff läuft über EF Core statt über rohes ADO.NET. Umgebaut wurde in K2 nur
die DataAccess-Schicht: Die Methodensignaturen blieben unverändert, `Services/` und
`MainWindow.xaml.cs` wurden in K2 nicht angefasst.

## Was ist neu?

| Datei                                | Aufgabe                                                               |
|--------------------------------------|-----------------------------------------------------------------------|
| `DataAccess/AppDbContext.cs`         | DbContext mit `DbSet<Subject> Subjects` und `DbSet<Document> Documents`, Verbindung per `UseSqlite`, Beziehung und Tabellennamen in `OnModelCreating` |
| `Migrations/`                        | Migration plus Model-Snapshot - daraus entsteht die Datenbank. In K2 war das `InitialDbCreation`; seit dem 03.12.2026 gibt es nur noch `InitialCreate` mit dem ganzen heutigen Schema. |
| `DataAccess/DbInitializer.cs`        | ruft beim Start nur noch `context.Database.Migrate()` auf             |
| `DataAccess/SubjectRepository.cs`    | LINQ statt SQL (in K2 hiess die Klasse `FachDataAccess`)              |
| `DataAccess/DocumentRepository.cs`   | LINQ statt SQL, `Include()` für die Fristenübersicht (in K2 `DokumentDataAccess`) |
| `Models/Subject.cs`, `Models/Document.cs` | Navigation Properties `Subject.Documents` und `Document.Subject` |

## Entscheide

- **Tabellennamen:** EF Core würde die Tabellen nach den DbSets benennen (Mehrzahl).
  Mit `ToTable(...)` sind sie in der Einzahl festgelegt: heute `Subject` und `Document`.
  In K2 waren es `Fach` und `Dokument`, damit das Schema gleich blieb wie in K0/K1.
- **Eigenschaften ohne Spalte:** Eigenschaften ohne Setter bildet EF Core von sich aus
  nicht auf Spalten ab. Heute sind das `Document.DueDateAsDate` und `HasDueDate`. In K2
  standen in den Entities noch viele Anzeige-Eigenschaften; sie sind seit K3 in den DTOs.
- **Gross-/Kleinschreibung:** Vorher stand `COLLATE NOCASE` in den SQL-Abfragen. Neu ist
  die Collation einmal am Modell hinterlegt (`UseCollation("NOCASE")` für `Subject.Name`
  und `Document.Title`) und gilt damit für Sortierung und Namensvergleich. Seit LB1
  werden Fachnamen zusätzlich in Grossbuchstaben gespeichert, weil `NOCASE` keine Umlaute
  kennt ([Architekturentscheide.md](Architekturentscheide.md), A10).
- **Fach löschen:** Die Dokumente löscht die Datenbank über die Beziehung mit
  (`OnDelete(DeleteBehavior.Cascade)`), das explizite zweite DELETE entfällt.
- **Neuer Dateiname `schulapp.db`:** Die alte `app.db` wurde per CREATE-TABLE-Skript
  angelegt und kennt keine Migrations. `Migrate()` würde dort scheitern, weil die
  Tabellen schon existieren. Die alte Datei bleibt liegen, die Beispieldaten werden neu
  angelegt.
- **Kurzlebiger Context:** Jede Methode im Datenzugriff erzeugt ihren eigenen Context mit
  `using` - kein Context als Feld.

## Schema-Vergleich (B2, Schritt 6)

Die in K2 generierte Migration `InitialDbCreation` entsprach dem Schema aus K0/K1, damals
mit deutschen Namen: Tabellen `Fach` und `Dokument`, gleiche Spalten, Fremdschlüssel
`FachId` mit ON DELETE CASCADE, Indizes `IX_Dokument_FachId` und `IX_Dokument_Frist`.
Unterschiede: `Lehrperson` und `Typ` wurden NOT NULL (der Code schrieb dort schon immer
einen leeren Text statt NULL), `Name` und `Titel` bekamen die Collation NOCASE.

Später kamen `RenameSchemaToEnglish` (Details in `Englische_Bezeichner.md`) und
`UniqueUppercaseSubjectName` dazu. Am 03.12.2026 haben wir alle Migrations gelöscht und
durch eine einzige ersetzt: `InitialCreate` legt die Tabellen `Subject` und `Document`
mit den heutigen englischen Namen, dem Fremdschlüssel mit ON DELETE CASCADE und den
Indizes `IX_Document_DueDate`, `IX_Document_SubjectId` und `IX_Subject_Name` (eindeutig)
an. Wir fangen mit einer leeren Datenbank neu an; eine `schulapp.db` aus einem älteren
Stand muss gelöscht werden, sonst scheitert `Migrate()`, weil die Tabellen schon
existieren.

## Vertiefung: Include() und das N+1-Problem

Gemessen an der Fristenübersicht mit den Beispieldaten (4 offene Dokumente mit Frist):

| Variante                                               | SQL-Abfragen |
|--------------------------------------------------------|--------------|
| `Include(document => document.Subject)`                | 1            |
| ohne Include, Fach pro Dokument einzeln nachgeladen    | 5 (1 + 4)    |

`Include()` lohnt sich, wenn die verbundenen Daten für (fast) jede Zeile gebraucht werden -
wie hier der Fachname in der Fristenliste. Es lohnt sich nicht, wenn die Navigation
Property gar nicht angezeigt wird (z. B. `GetBySubject`: das Fach ist dort schon bekannt) -
dann macht der JOIN die Abfrage nur grösser.

Für die Fächerliste zählte K2 die Dokumente pro Fach direkt in der Abfrage. Seit K3 lädt
`SubjectRepository.GetAllWithDocuments()` die Dokumente mit `Include()` in derselben
Abfrage mit, und das Mapping zählt sie. Beides vermeidet das Nachladen pro Fach.

## Kontrolle (B4)

- Suche nach `SqliteConnection` und `SqliteCommand` im ganzen Projekt: keine Treffer.
  Das Paket `Microsoft.Data.Sqlite` ist nicht mehr direkt referenziert.
- Verhaltensvergleich in K2: Ein Testszenario über Services und DataAccess (Beispieldaten,
  Anlegen mit Validierung, Sortierung, Abgabe umschalten, Update, Löschen mit Kaskade)
  lieferte mit EF Core zeilengenau dieselbe Ausgabe wie vorher mit ADO.NET.

## Arbeiten mit Migrations

Nach einer Änderung an einer Entity-Klasse in der Paket-Manager-Konsole:

```
Add-Migration <SprechenderName>
```

`Update-Database` ist nicht nötig - die App führt fehlende Migrations beim Start selbst aus.

Die generierte Migration muss gelesen werden, bevor sie ins Repository kommt. Beim
Umbenennen von Tabellen erzeugt EF Core "löschen und neu anlegen", was die Daten löschen
würde; `RenameSchemaToEnglish` wurde deshalb von Hand so angepasst, dass die Daten
kopiert werden.

## Challenge: Datenbindung ans DataGrid

Das Fenster **Dokument > Alle Dokumente…** (`AllDocumentsWindow`) zeigt die ganze
Tabelle `Document` über alle Fächer in einem DataGrid.

- **Daten über die Service-Schicht:** Das Code-Behind ruft nur
  `DocumentService.Search(searchText, filter, sortOrder)` auf und setzt das Ergebnis als
  `ItemsSource`. Kein `AppDbContext` und kein `using SchulApp.DataAccess` im Fenster.
- **Suche, Filter, Sortierung als LINQ-Abfrage:** `DocumentRepository.Search(...)` setzt
  die Abfrage schrittweise zusammen (`IQueryable<Document>`): `Include` für den
  Fachnamen, `Where` mit `EF.Functions.Like` für die Titelsuche, `Where` je nach
  Statusfilter (`DocumentFilter`: All, Open, Submitted, Overdue) und `OrderBy` je nach
  `DocumentSortOrder` (DueDate, Title, Subject). Erst `ToList()` schickt ein einziges
  SQL-Statement an die Datenbank - gefiltert und sortiert wird also in SQLite, nicht im
  Speicher. Seit K4 sind die drei Schritte eigene Methoden: `FilterByTitle`,
  `FilterByStatus` und `Sort`.
- **Sortierung im Grid ausgeschaltet** (`CanUserSortColumns="False"`), damit die
  Reihenfolge wirklich aus der LINQ-Abfrage kommt.

## Reflexion & KI-Protokoll (K2)

Fortsetzung des Protokolls aus `K0_KI_Protokoll.md` und `K1_Schichtenarchitektur.md`.

Die Prompts vom 18.09.2026 wurden damals nicht protokolliert. Die mit "Sinngemäss:" markierten
Einträge sind aus Commits, Pull Request und Sitzungsnotizen rekonstruiert, nicht wörtlich.

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| K2-1 | Analyse und Modell (18.09.2026) | Sinngemäss: Die K2-Aufgabenstellung als PDF übergeben mit dem Auftrag, auf dem K1-Stand weiterzumachen und den Datenzugriff auf EF Core umzustellen. Vorgaben dabei: noch keine Interfaces und kein Repository-Pattern, die Klassen heissen weiter `...DataAccess`. Die Commits stammen vom selben Tag und derselben Person wie K1, das mit Claude Code umgesetzt wurde. | Commits `43e2fd2` und `8925c13`: EF-Core-Pakete, `AppDbContext`, Navigation Properties, DbSets, Modellkonfiguration und die Migration `InitialDbCreation`. | Die dabei getroffenen Entscheide (Tabellennamen, Collation, Kaskade) stehen oben unter "Entscheide"; dieser Text stammt aus dem ursprünglichen Dokument vom 18.09.2026. Aus den Arbeitsnotizen der Sitzung: Die KI arbeitete unter Linux, dort scheiterte `dotnet ef migrations add` direkt im WPF-Projekt. Die Migration wurde deshalb über ein Konsolen-Hilfsprojekt erzeugt, das die Models und den Datenzugriff einbindet; gebaut und gestartet wurde die App danach unter Windows. Weitere Korrekturen aus dieser Sitzung sind nicht dokumentiert. | Aus dem ursprünglichen Dokument ablesbar: Erst die Modellkonfiguration (`ToTable`, `UseCollation`, `OnDelete`) sorgt dafür, dass das Schema aus der Migration dem bisherigen entspricht. Deshalb der Schema-Vergleich. |
| K2-2 | Umbau des Datenzugriffs (18.09.2026) | Sinngemäss: Teil von K2-1: das Schema über Migrations anlegen statt über das CREATE-TABLE-Skript, die beiden DataAccess-Klassen auf LINQ umstellen. Die Commits stammen vom selben Tag und derselben Person wie K1, das mit Claude Code umgesetzt wurde. | Commits `421b932`, `4f4a37f` und `c2d1ae7`: Schema über Migrations statt CREATE-TABLE-Skript, beide DataAccess-Klassen auf LINQ umgestellt (eine pro Commit), `Include()` für die Fristenübersicht. | Im ursprünglichen Dokument festgehalten: Die alte `app.db` kennt keine Migrations, `Migrate()` wäre daran gescheitert - deshalb der neue Dateiname `schulapp.db`. Weitere Korrekturen aus dieser Sitzung sind nicht dokumentiert. | Aus dem ursprünglichen Dokument ablesbar: Eine Datenbank, die ohne Migrations angelegt wurde, lässt sich nicht einfach mit `Migrate()` weiterführen. |
| K2-3 | Kontrolle und Pull Request (18.09. bis 23.10.2026) | Sinngemäss: Teil von K2-1: restlichen ADO.NET-Code entfernen, Schema und Verhalten mit dem Stand vor dem Umbau vergleichen, Ergebnisse dokumentieren. Die Commits stammen vom selben Tag und derselben Person wie K1, das mit Claude Code umgesetzt wurde. | Commits `9e738ee` und `aebb6d6`: letzter ADO.NET-Code und der direkte Verweis auf `Microsoft.Data.Sqlite` entfernt; Schema-Vergleich, Include-Messung und Verhaltensvergleich im Dokument. Pull Request [#2](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/2) vom 23.10.2026. | Kontrolle laut ursprünglichem Dokument: kein `SqliteConnection` oder `SqliteCommand` mehr im Projekt, und ein Testszenario lieferte mit EF Core dieselbe Ausgabe wie vorher. Der Pull Request hat keine Beschreibung und wurde am selben Tag von derselben Person erstellt und gemergt - ohne Review. Weitere Korrekturen aus dieser Sitzung sind nicht dokumentiert. | Aus dem ursprünglichen Dokument ablesbar: Ein Vergleich vor und nach dem Umbau (gleiche Ausgabe mit ADO.NET und EF Core) zeigt, dass sich das Verhalten nicht verändert hat. |
| K2-4 | K2 abschliessen (Claude Code) | "Branch ist angelegt, kannst mit K2 weitermachen" - Abgleich des Projekts mit den K2-Aufgaben. | Befund: B1-B4 und die Vertiefung (Include, N+1-Messung) waren vorhanden; offen waren die Challenge (DataGrid) und das KI-Protokoll. | Gut: Vorhandenes wurde nicht neu gemacht. Korrigiert werden musste nichts. | Vor neuer Arbeit den Stand prüfen lassen: Von K2 fehlten nur die Challenge und das Protokoll. |
| K2-5 | DataGrid mit Filter und Sortierung (Challenge) | Teil von K2-4: ganze Tabelle in einem DataGrid, Daten über die Service-Schicht, Filter/Sortierung als LINQ-Abfrage. | Das Fenster (heute `AllDocumentsWindow`), die Suchmethode im Service und im Datenzugriff (heute `Search`) mit zusammengesetztem `IQueryable`, zwei Enums (heute `DocumentFilter` und `DocumentSortOrder`). | Gut: Die KI hat das Fenster nach dem Bauen automatisiert durchgeklickt und dabei selbst einen Fehler gefunden: Die Suche nach "PRÜF" fand "Prüfung" nicht, weil LIKE in SQLite Gross-/Kleinschreibung nur für A-Z ignoriert. Sie hat den Vergleich um die klein- und grossgeschriebene Variante ergänzt. | Eine LINQ-Abfrage kann korrekt aussehen und trotzdem anders arbeiten als erwartet, weil die Datenbank sie ausführt. Solche Stellen findet man nur durch Ausprobieren mit echten Daten. |

Fragen aus Kapitel 7 - bitte aus eigener Erfahrung beantworten:

- **Welche Prompts habt ihr verwendet, um den Umstieg auf EF Core zu planen?** Der Wortlaut vom 18.09.2026 wurde nicht protokolliert. Sinngemäss: Wir haben die K2-Aufgabenstellung als PDF übergeben und verlangt, auf dem K1-Stand aufzubauen, ohne Interfaces und Repository-Pattern vorwegzunehmen. Für den Abschluss am 13.11.2026 war der Prompt "ok branch ist angelegt kannst mit k2 weiter machen", zusammen mit den K2-Unterlagen als PDF.
- **Was hat die KI beim Umbau auf EF Core gut gemacht - wo musstet ihr korrigieren?** Gut: Die Methodensignaturen blieben gleich, die Service-Schicht musste in K2 nicht angepasst werden. Korrigiert wurde später an zwei Stellen: die Titelsuche mit Umlauten (siehe K2-5) und die Migration für die englischen Tabellennamen, die EF Core als "löschen und neu anlegen" generiert hatte und die deshalb von Hand auf "Daten kopieren" umgeschrieben wurde.
- **Wo wollte die KI zu schnell Interfaces oder ein Repository-Pattern einführen - und wie habt ihr sie zurückgeholt?** In den Commits von K2 ist kein Vorgriff sichtbar: Die Klassen heissen weiter DataAccess, es gibt keine Interfaces, und die Methodensignaturen blieben gleich. Auch beim Abschluss am 13.11.2026 wurde die Suche als Methode der bestehenden Klasse ergänzt, ohne Interface.
- **Was ist am Umgang mit der Datenbank jetzt einfacher als vorher - und was ist (noch) ungewohnt?** Einfacher: kein SQL-Text und kein Auslesen von Spalten per Index mehr; eine neue Abfrage ist eine Kette aus `Where` und `OrderBy`. Ungewohnt: Man sieht nicht direkt, welches SQL entsteht, und muss wissen, wann die Abfrage wirklich läuft (erst bei `ToList()`). Auch Migrations muss man lesen - das zeigt die Umbenennung, bei der sonst alle Daten verloren gegangen wären.
