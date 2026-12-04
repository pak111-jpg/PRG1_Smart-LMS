# Architekturentscheide

Die wichtigsten Entscheide zur Architektur der SchulApp, jeweils mit Ausgangslage,
Entscheid, verworfener Alternative und Folgen. Ergänzt die Schichtenbeschreibung in
[K1_Schichtenarchitektur.md](K1_Schichtenarchitektur.md) und
[K3_Interfaces_Repository_DTOs.md](K3_Interfaces_Repository_DTOs.md).

## Übersicht

| Nr | Entscheid | Betrifft |
|----|-----------|----------|
| A1 | Drei Schichten als Ordner in einem Projekt | Schichtenarchitektur |
| A2 | Code-Behind statt MVVM, Listen nach jeder Aktion neu laden | UI |
| A3 | Dependency Injection von Hand in `App.xaml.cs` | alle Schichten |
| A4 | `IRepository<T>` mit generischer Basisklasse und Filter in der Datenbank | DataAccess |
| A5 | DTOs mit Mapping von Hand, keine Entity in der UI | Service / UI |
| A6 | Ein kurzlebiger `DbContext` pro Methode | DataAccess |
| A7 | Lesen ohne Tracking, kein Lazy Loading | DataAccess |
| A8 | Regelverletzungen als `ValidationException`, technische Fehler getrennt | Service / UI |
| A9 | Frist als Text im Format `yyyy-MM-dd` | Datenmodell |
| A10 | Fachnamen in Grossbuchstaben speichern | Datenmodell |

## A1 - Drei Schichten als Ordner in einem Projekt

- **Ausgangslage:** UI, Service und DataAccess müssen getrennt sein; die UI darf die
  Datenbank nicht kennen.
- **Entscheid:** Die Schichten sind Ordner und Namespaces im WPF-Projekt
  (`UI/`, `Services/`, `DataAccess/`, dazu `Dtos/` und `Models/`). Die Trennung wird mit
  einer Suche kontrolliert: Keine Datei in `UI/` hat `using SchulApp.DataAccess`, nur
  `App.xaml.cs` als Startpunkt.
- **Alternative:** Ein eigenes Klassenbibliotheks-Projekt pro Schicht. Dann würde der Compiler einen falschen Verweis verhindern.
- **Folgen:** Weniger Projektdateien und einfacheres Bauen. Der Preis ist, dass die
  Regel "UI greift nicht auf DataAccess zu" nicht vom Compiler, sondern durch Kontrolle
  und Review durchgesetzt wird.

## A2 - Code-Behind statt MVVM

- **Ausgangslage:** Das Modul verlangt Code-Behind ohne MVVM und ohne
  `INotifyPropertyChanged`.
- **Entscheid:** Das Code-Behind enthält nur UI-Logik und Aufrufe der Services. Nach
  jeder Änderung lädt `ReloadLists()` die betroffenen Listen neu.
- **Alternative:** Einzelne Zeilen in der Liste von Hand nachführen - fehleranfällig,
  weil dieselben Daten an drei Stellen erscheinen (Fächerliste, Dokumente, Fristen).
- **Folgen:** Die Anzeige stimmt immer mit der Datenbank überein. Bei den Datenmengen der
  App ist das Neuladen nicht spürbar.

## A3 - Dependency Injection von Hand

- **Ausgangslage:** Services sollen ihr Repository nicht selbst erzeugen, sonst sind sie
  nicht ohne Datenbank testbar.
- **Entscheid:** `App.xaml.cs` ist die einzige Stelle, die alle Schichten kennt (Composition
  Root). Dort entstehen Repositories, `DbInitializer` und Services; Repositories und
  Initializer werden über Konstruktoren als Interfaces (`IRepository<T>`,
  `IDbInitializer`) weitergegeben.
- **Alternative:** Ein DI-Container (`Microsoft.Extensions.DependencyInjection`). Bei drei
  Services und zwei Repositories wäre das mehr Aufwand als Nutzen.
- **Folgen:** Alle Abhängigkeiten sind an einer Stelle lesbar. Weil die Services nur
  Interfaces kennen, setzen die Tests eine andere Implementierung ein
  (`InMemoryRepository<T>`, `FakeDbInitializer`), ohne dass sich der Code der Services
  ändert. So sind auch die Abläufe (Abgeben, Fristenliste, Start) ohne Datenbank getestet.

## A4 - Generisches Repository mit Filter in der Datenbank

- **Ausgangslage:** Beide Entitäten brauchen dieselben Standardmethoden (`GetAll`,
  `GetById`, `Add`, `Update`, `Delete`). Bis zum 04.12.2026 setzten `SubjectRepository`
  und `DocumentRepository` sie je selbst um: Speichern, Ändern und Löschen standen doppelt
  im Code. Und weil das Interface keine Abfrage mit Bedingung kannte, luden die Services
  ganze Tabellen und filterten im Arbeitsspeicher.
- **Entscheid:**
  - `IRepository<T>` bekommt eine sechste Methode `Find(filter)`. Der Filter ist ein
    `Expression<Func<T, bool>>`, also ein Ausdruck, den EF Core in die `WHERE`-Bedingung
    der SQL-Abfrage übersetzt. Beispiel: `Find(d => d.SubjectId == subjectId)` wird zu
    `WHERE SubjectId = @p`, die Datenbank filtert.
  - Die generische Basisklasse `Repository<T>` setzt alle sechs Methoden einmal mit
    `context.Set<T>()` um. `SubjectRepository` und `DocumentRepository` erben davon und
    überschreiben nur, was entitätsspezifisch ist: die Sortierung der Fächer und das
    Bereinigen der Texte vor dem Speichern.
- **Alternativen:**
  - Pro Entität ein eigenes Interface mit festen Abfragen (z. B. `GetOpenDueDates()`).
    Das ergibt für jede neue Abfrage eine neue Methode in Interface, Repository und Fake.
  - Kein Filter im Interface (unser Stand bis 04.12.2026): einfacher, aber die Services
    laden alle Zeilen.
- **Folgen:**
  - Eine dritte Entität bekommt alle Operationen mit einer einzigen Klassenzeile
    (`class XyRepository : Repository<Xy>`); eine neue Abfrage braucht keine neue Methode.
  - Die Services formulieren die Bedingung, die Datenbank führt sie aus.
  - Sortiert wird weiterhin im Service, weil die Regel "ohne Frist zuletzt" eine berechnete
    Eigenschaft (`HasDueDate`) braucht, die EF Core nicht in SQL übersetzen kann. Das betrifft
    nur die bereits gefilterten Zeilen.

## A5 - DTOs mit Mapping von Hand

- **Ausgangslage:** Die UI braucht andere Daten als die Tabellen (Fachname zum Dokument,
  fertige Anzeigetexte) und soll keine Entity verändern können.
- **Entscheid:** Die Services geben nur DTOs heraus. `DocumentMapper` und `SubjectMapper`
  bilden von Hand ab. Für das Bearbeiten gibt es ein eigenes `DocumentEditDto` mit
  Rohwerten (ganzer Dateipfad, Frist als Datum), das in beide Richtungen verwendet wird.
- **Alternative:** AutoMapper (in den Unterlagen ausgeschlossen) oder Entities direkt in der
  UI.
- **Folgen:** Mehr Klassen, aber jede Anzeigeregel ist an einer Stelle und testbar. Warum
  welche Felder fehlen, steht in den DTO-Klassen und in K3.

## A6 - Kurzlebiger DbContext pro Methode

- **Ausgangslage:** Ein `DbContext` soll nur für eine Operation leben.
- **Entscheid:** Jede Repository-Methode erzeugt ihren Context mit
  `using var context = new AppDbContext()`. Die Verbindung kommt aus `DatabaseSettings`.
- **Alternativen:**
  - Einen Context als Feld im Repository halten. Das führt zu veralteten Daten und
    Tracking-Konflikten, weil der Context alle geladenen Objekte behält.
  - Eine `IDbContextFactory<AppDbContext>` in die Repositories injizieren. Dann könnten
    Tests die echten Repositories gegen SQLite im Arbeitsspeicher laufen lassen. Für eine
    CRUD-App dieser Grösse ist das mehr Aufbau als verlangt.
- **Folgen:** Die Repositories sind fest an die SQLite-Datei gebunden. Die Unit Tests
  prüfen deshalb die Services gegen das `InMemoryRepository<T>` (A3). Dass die App mit der
  echten Datenbank startet und die Migration läuft, prüft die CI bei jedem Push
  (README, Vertiefung V-C).

## A7 - ORM-Fallen: kein Lazy Loading, kein N+1, Lesen ohne Tracking

- **Ausgangslage:** Fristenliste und Fächerliste zeigen Daten aus beiden Tabellen
  (Fachname beim Dokument, Zähler beim Fach). Die typische Falle ist das N+1-Problem: Mit
  Lazy Loading würde die Fristenliste zuerst die Dokumente laden (1 Abfrage) und dann beim
  Anzeigen für jedes Dokument einzeln sein Fach nachladen (N Abfragen). Bei 30 Dokumenten
  wären das 31 Abfragen.
- **Entscheid:**
  - Lazy Loading ist nicht eingeschaltet (kein Proxies-Paket). Eine Navigation lädt nie
    heimlich nach.
  - Wo beide Tabellen gebraucht werden, lädt der Service jede Tabelle mit **einer**
    Abfrage und ordnet im Speicher über `SubjectId` zu (`SubjectService.GetAll`,
    `DocumentService.GetOpenDueDates`). Die Dokumente kommen dabei schon gefiltert aus der
    Datenbank (`Find`, A4).
  - Lesende Abfragen verwenden `AsNoTracking()`, weil der Context direkt danach verworfen
    wird und EF Core die Objekte nicht überwachen muss.
- **Alternativen:** `Include()` lädt beides in einer Abfrage mit JOIN. Das bräuchte im
  generischen Repository eine eigene Methode pro Navigation. Lazy Loading wäre bequem,
  führt aber genau zum N+1-Problem.
- **Folgen und Nachweis:**
  - Immer genau zwei Abfragen, egal wie viele Dokumente es gibt.
  - Die Tests zählen die Abfragen am Fake-Repository:
    `GetOpenDueDates_ManyDocuments_LoadsEachTableOnlyOnce` und
    `GetAll_ManySubjects_LoadsEachTableOnlyOnce` verlangen je genau eine Abfrage pro
    Tabelle, auch bei vielen Dokumenten.
  - Wo der Service nicht zuordnet (`GetBySubject`), bleibt `Document.Subject` leer.

## A8 - Regelverletzungen und technische Fehler getrennt

- **Ausgangslage:** Der Benutzer soll bei einer falschen Eingabe einen verständlichen
  Hinweis bekommen, bei einem Datenbankfehler eine Fehlermeldung.
- **Entscheid:** Die Services prüfen alle Regeln und werfen bei einer Verletzung eine
  `ValidationException` mit deutschem Text. Dazu zählen auch Einträge, die es nicht mehr
  gibt. Die Fenster zeigen sie als Hinweis, andere Ausnahmen als Fehler. Was kein Fenster
  abfängt, zeigt `App.DispatcherUnhandledException` als Meldung, statt dass die App
  abstürzt. Beim Ändern werden zuerst alle Regeln geprüft und erst dann die Entity
  angepasst.
- **Alternative:** Rückgabewerte wie `bool` oder Fehlercodes - die UI müsste jeden Fall
  einzeln kennen.
- **Folgen:** Eine Regel steht an genau einer Stelle und ist ohne UI testbar. Die
  Bearbeiten-Dialoge bleiben bei einem Hinweis offen, damit die Eingaben nicht verloren
  gehen. Löschen eines Eintrags, den es nicht mehr gibt, ist bewusst kein Fehler: Das Ziel
  (Eintrag weg) ist erreicht.

## A9 - Frist als Text im Format yyyy-MM-dd

- **Ausgangslage:** Seit K0 speichert die Spalte die Frist als Text. SQLite hat keinen
  eigenen Datumstyp.
- **Entscheid:** Beibehalten. Das Format `yyyy-MM-dd` sortiert als Text gleich wie als
  Datum. Darum funktioniert die Sortierung nach Frist direkt in SQLite. Die
  Entity bietet `DueDateAsDate`, Services und DTOs arbeiten mit `DateTime`.
- **Alternative:** Die Eigenschaft auf `DateTime?` umstellen. Das ginge nur mit einer neuen
  Migration, die bestehende Daten umwandelt, und brächte für die App keinen sichtbaren
  Nutzen.
- **Folgen:** Das Format ist an einer Stelle festgelegt (`Document.DueDateFormat`) und wird
  kulturunabhängig geschrieben.

## A10 - Fachnamen in Grossbuchstaben speichern

- **Ausgangslage:** Ein Fach soll es nur einmal geben, egal wie es geschrieben wird
  ("Mathe", "mathe", "MATHE"). Die Collation `NOCASE` in SQLite ignoriert die Schreibweise
  nur für A-Z: "FRANZÖSISCH" und "Französisch" galten für die Datenbank als verschiedene
  Fächer.
- **Entscheid:** Es gibt genau eine Schreibweise. `Subject.NormalizeName` entfernt
  Leerzeichen am Rand und wandelt in Grossbuchstaben um (`ToUpperInvariant`). Der Service
  prüft und speichert den Namen so, das Repository wendet dieselbe Methode vor jedem
  Speichern an. `SubjectService.NameExists` ist ein einfacher Gleichheitsvergleich, und
  ein eindeutiger Index auf `Subject.Name` garantiert die Regel zusätzlich.
- **Alternativen:** Den Namen wie eingegeben speichern und beim Vergleich alle Namen laden
  und im Speicher ohne Rücksicht auf die Schreibweise vergleichen - dann stehen
  verschiedene Schreibweisen in der Datenbank, und sie kann die Regel nicht selbst
  garantieren. Eine eigene SQLite-Collation registrieren (an die Verbindung gebunden)
  oder eine zweite Spalte mit dem normalisierten Namen führen (Anzeige bliebe wie
  eingegeben, dafür zwei Spalten, die zusammenpassen müssen).
- **Folgen:** Fachnamen werden überall gross angezeigt ("MATHE"). Den eindeutigen Index
  legt die Migration `InitialCreate` an.
