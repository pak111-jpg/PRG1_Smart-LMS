# Architekturentscheide

Die wichtigsten Entscheide zur Architektur der SchulApp, jeweils mit Ausgangslage,
Entscheid, verworfener Alternative und Folgen. Ergänzt die Schichtenbeschreibung in
[K1_Schichtenarchitektur.md](K1_Schichtenarchitektur.md) und
[K3_Interfaces_Repository_DTOs.md](K3_Interfaces_Repository_DTOs.md). Die Entscheide
A6 bis A8 kamen mit der Überarbeitung für die LB1 dazu.

## Übersicht

| Nr | Entscheid | Betrifft |
|----|-----------|----------|
| A1 | Drei Schichten als Ordner in einem Projekt | Schichtenarchitektur |
| A2 | Code-Behind statt MVVM, Listen nach jeder Aktion neu laden | UI |
| A3 | Dependency Injection von Hand in `App.xaml.cs` | alle Schichten |
| A4 | `IRepository<T>`, Interfaces pro Entität und generische Basisklasse | DataAccess |
| A5 | DTOs mit Mapping von Hand, keine Entity in der UI | Service / UI |
| A6 | Ein kurzlebiger `DbContext` pro Methode, erzeugt über `IDbContextFactory` | DataAccess |
| A7 | Lesen ohne Tracking, `Include()` gezielt, kein Lazy Loading | DataAccess |
| A8 | Regelverletzungen als `ValidationException`, technische Fehler getrennt | Service / UI |
| A9 | Frist als Text im Format `yyyy-MM-dd` | Datenmodell |
| A10 | Gross-/Kleinschreibung bei Fachnamen im Speicher vergleichen | DataAccess |

## A1 - Drei Schichten als Ordner in einem Projekt

- **Ausgangslage:** UI, Service und DataAccess müssen getrennt sein; die UI darf die
  Datenbank nicht kennen.
- **Entscheid:** Die Schichten sind Ordner und Namespaces im WPF-Projekt
  (`Services/`, `DataAccess/`, `Dtos/`, `Models/`). Die Trennung wird mit einer Suche
  kontrolliert: Kein Fenster hat `using SchulApp.DataAccess`, nur `App.xaml.cs` als
  Startpunkt.
- **Alternative:** Ein eigenes Klassenbibliotheks-Projekt pro Schicht (Vertiefung C aus
  K1). Dann würde der Compiler einen falschen Verweis verhindern.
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
  Root). Dort entstehen Context-Factory, Repositories, Initializer und Services; sie werden
  über Konstruktoren als Interfaces weitergegeben.
- **Alternative:** Ein DI-Container (`Microsoft.Extensions.DependencyInjection`). Bei vier
  Services und drei Repositories wäre das mehr Aufwand als Nutzen.
- **Folgen:** Alle Abhängigkeiten sind an einer Stelle lesbar. In den Tests werden Fakes
  oder eine In-Memory-Datenbank eingesetzt, ohne dass sich der Code der Services ändert.

## A4 - Repository-Interfaces und generische Basisklasse

- **Ausgangslage:** Beide Entitäten brauchen dieselben fünf Standardmethoden, aber auch
  eigene Abfragen.
- **Entscheid:** `IRepository<T>` mit den Standardmethoden, darauf aufbauend
  `ISubjectRepository` und `IDocumentRepository` mit den Zusätzen. `Repository<T>`
  setzt die Standardmethoden einmal mit `context.Set<T>()` um.
- **Alternative:** Eine Klasse pro Entität ohne gemeinsame Basis - Speichern, Ändern und
  Löschen stünden doppelt im Code.
- **Folgen:** Eine dritte Entität bekommt alle Standardmethoden mit einer Zeile
  Klassendeklaration. Spezialfälle (Texte bereinigen vor dem Speichern) überschreiben
  gezielt `Add` und `Update`.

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

## A6 - Kurzlebiger DbContext über eine Factory

- **Ausgangslage:** Ein `DbContext` soll nur für eine Operation leben. Bis K5 erzeugte
  jede Repository-Methode ihn mit `new AppDbContext()`. Damit waren die Repositories fest
  an die Datei `schulapp.db` gebunden und nur von Hand testbar.
- **Entscheid:** Die Repositories und der `DbInitializer` bekommen eine
  `IDbContextFactory<AppDbContext>` (Interface aus EF Core) und holen pro Methode einen
  neuen Context mit `using`. In der App liefert `AppDbContextFactory` die SQLite-Datei, in
  den Integrationstests eine SQLite-Datenbank im Arbeitsspeicher.
- **Alternative:** Einen Context als Feld im Repository halten. Das führt zu veralteten
  Daten und Tracking-Konflikten, weil der Context alle geladenen Objekte behält.
- **Folgen:** Die echten Repositories und Migrations laufen in Tests gegen echtes SQLite
  (Abdeckung `DataAccess/` von 6 % auf über 90 %). Auch der `StartupService` kennt die
  Datenbank nur noch über das Interface `IDbInitializer`.

## A7 - Lesen ohne Tracking, gezielt Include, kein Lazy Loading

- **Ausgangslage:** Typische ORM-Fallen sind das N+1-Problem (eine Abfrage pro Zeile für
  die verbundenen Daten) und unbemerktes Nachladen durch Lazy Loading.
- **Entscheid:** Lesende Abfragen verwenden `AsNoTracking()`, weil der Context direkt danach
  verworfen wird. Verbundene Daten werden nur dort mit `Include()` geladen, wo sie angezeigt
  werden (Fristenliste, Fächerliste, "Alle Dokumente"). Lazy Loading ist nicht eingeschaltet
  (kein Proxies-Paket).
- **Alternative:** Lazy Loading einschalten - bequem, aber jede Navigation in einer Schleife
  würde eine eigene Abfrage auslösen.
- **Folgen:** Die Tests zählen die SQL-Abfragen mit einem `DbCommandInterceptor`
  (`QueryCounter`): Fristenliste und Fächerliste brauchen je genau eine Abfrage, und ohne
  `Include()` bleibt `Document.Subject` leer, statt heimlich nachzuladen.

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
  Datum. Darum funktionieren Sortierung und der Filter "überfällig" direkt in SQLite. Die
  Entity bietet `DueDateAsDate`, Services und DTOs arbeiten mit `DateTime`.
- **Alternative:** Die Eigenschaft auf `DateTime?` umstellen. Das ginge nur mit einer neuen
  Migration, die bestehende Daten umwandelt, und brächte für die App keinen sichtbaren
  Nutzen.
- **Folgen:** Das Format ist an einer Stelle festgelegt (`Document.DueDateFormat`) und wird
  kulturunabhängig geschrieben.

## A10 - Fachnamen im Speicher vergleichen

- **Ausgangslage:** Fachnamen sollen unabhängig von Gross-/Kleinschreibung eindeutig sein.
  Die Collation `NOCASE` in SQLite ignoriert die Schreibweise aber nur für A-Z: "FRANZÖSISCH"
  und "Französisch" galten für die Datenbank als verschiedene Fächer.
- **Entscheid:** `NameExists` lädt nur die Namen und vergleicht sie im Speicher mit
  `StringComparison.OrdinalIgnoreCase`.
- **Alternative:** Eine eigene SQLite-Collation registrieren - mehr Aufwand und an die
  Verbindung gebunden.
- **Folgen:** Eine Abfrage über eine kurze Liste. Abgesichert durch einen Integrationstest
  gegen SQLite (`NameExists_SameNameWithUmlautInOtherCase_ReturnsTrue`).
