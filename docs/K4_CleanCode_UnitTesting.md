# K4 - Clean Code und Unit Testing

> Hinweis: Dieses Dokument verwendet die heutigen, englischen Bezeichner. Während K4 waren
> die Namen deutsch.

Die Architektur aus K3 ist unverändert. In K4 wurde der Code nach der
Clean-Code-Checkliste überarbeitet und sein Verhalten mit Unit Tests abgesichert.

## B1 - Code-Review

### Naming

Die Tabelle zeigt, was in K4 geändert wurde (damals mit deutschen Namen), und wie die
Stelle heute heisst.

| Vor K4 | Nach K4 | Heute (englisch) | Regel |
|--------|---------|------------------|-------|
| `Status(...)`, `Hinweis(...)`, `Fehler(...)` | `ZeigeStatus`, `ZeigeHinweis`, `ZeigeFehler` | `ShowStatus`, `ShowHint`, `ShowError` | Methoden sind Verben |
| `BeispieldatenAnlegen()` | `LegeBeispieldatenAn()` | `CreateSampleData()` | einheitliche Verbform |
| `neuerStatus` | `istNeuAbgegeben` | `isNowSubmitted` | bool beginnt mit ist/hat (is/has) |
| `TxtDokTitel` | `TxtDokumentTitel` | `TxtDocumentTitle` | keine Abkürzungen |
| `prg`, `ism`, `lds` | `programmierenId`, `sicherheitId`, `datenstrukturenId` | `programmingId`, `securityId`, `dataStructuresId` | aussagekräftig, keine Abkürzungen |
| `d`, `f`, `t` in Lambdas und Methoden | `dokument`, `fach`, `bereinigt` | `document`, `subject`, `trimmed` | aussagekräftig statt kurz |

Kommentare nach Zusatzblatt: Abschnittsbanner (`// ---------- READ ----------`,
`// ==================== Fächer ====================`) entfernt, am Zeilenende
angehängte Kommentare auf eine eigene Zeile davor verschoben, öffentliche Methoden mit
XML-Kommentaren (`<returns>`, `<exception>`) ergänzt.

Bewusst belassen:

- **Präfixe an Steuerelementen** (`TxtStatus`, `BtnDeleteSubject`, `LstSubjects`): Sie
  bezeichnen die Art des Steuerelements, nicht einen Datentyp, und unterscheiden z. B.
  `TxtSubjectCount` (Anzeige) von einer Zahl `subjectCount`.

In K4 noch offen, mit der Umstellung auf Englisch erledigt:

- **Gemischte Sprache:** `Get...`, `Add`, `Update`, `Delete` aus `IRepository<T>` standen
  neben deutschen Namen wie `Hinzufuegen`. Heute ist alles englisch.
- **`Abgegeben` (bool ohne ist/hat):** Der Name war gleichzeitig der Spaltenname in der
  Datenbank. Heute heissen Eigenschaft und Spalte `IsSubmitted`.

### Magic Numbers und Magic Strings

| Wert | Wo vorher | Jetzt |
|------|-----------|-------|
| `"yyyy-MM-dd"` | DocumentService, StartupService, DocumentRepository (3x) | `Document.DueDateFormat` |
| `"yyyy-MM-dd HH:mm:ss"` | SubjectService, SubjectRepository (2x) | `Subject.CreatedAtFormat` |
| `"Auftrag"`, `"Prüfung"` | XAML der Eingabemaske, DocumentService, StartupService | Klasse `DocumentTypes` (inkl. `Default` und `All`); die ComboBox wird daraus gefüllt. |
| `"–"` | DocumentService | `DisplayTexts.NoValue` |
| `"✓"`, `"○"`, `"Abgegeben"`, `"Offen"`, `"dd.MM.yyyy"` | Mapping im DocumentService | Konstanten in `DocumentMapper` |
| `"Keine Lehrperson"`, `"?"`, `2` (Anzahl Initialen) | Mapping im SubjectService | Konstanten in `SubjectMapper` |

### DRY

- "1 Dokument" / "n Dokumente" stand an drei Stellen. Jetzt:
  `DisplayTexts.DocumentCount(count)`. Dabei ist ein Anzeigefehler verschwunden:
  Der Kopf der Dokumentenliste zeigte "1 Dokumente".

## B2 - Single Responsibility

**1. Service und Formatierung getrennt.** `DocumentService` und `SubjectService`
enthielten seit K3 neben Regeln und Abläufen auch das Mapping auf DTOs samt allen
Anzeigetexten (Datumsformat, "in 3 Tagen", Initialen). Das ist genau das Warnsignal aus
den Unterlagen: Geschäftslogik und Formatierung in einer Klasse. Das Mapping liegt jetzt
in `DocumentMapper` und `SubjectMapper`. Eine Änderung an einem Anzeigetext betrifft nur
noch den Mapper, eine Änderung an einer Regel nur noch den Service - und beides lässt
sich getrennt testen.

**2. Systemuhr aus der Regel entfernt.** Die Regel "überfällig" in `Document` und die
Berechnung der Restzeit griffen direkt auf `DateTime.Today` zu. Neu wird der Stichtag
übergeben (`IsOverdueOn(referenceDate)`, `GetRemainingText(dueDate, today)`); nur die
Services fragen die Uhr ab. Dadurch sind die Regeln mit festen Daten testbar.

## B3 - xUnit-Testprojekt

- `SchulApp.sln` enthält `SchulApp` und `SchulApp.Tests`.
- `SchulApp.Tests/SchulApp.Tests.csproj`: xUnit (`xunit`, `xunit.runner.visualstudio`,
  `Microsoft.NET.Test.Sdk`), Projektverweis auf `SchulApp.csproj`.
- Weil das Testprojekt in einem Unterordner des Hauptprojekts liegt, schliesst
  `SchulApp.csproj` den Ordner `SchulApp.Tests` vom Kompilieren aus.

Tests ausführen: Test-Explorer in Visual Studio oder `dotnet test` im Projektordner.

**78 Unit Tests** in sieben Testklassen:

| Testklasse | Tests | Was wird geprüft |
|------------|-------|------------------|
| `DocumentServiceTests` | 29 | Ablegen (gültig, Standardtyp, Grenzwerte der Frist, Frist mit Uhrzeit), Ablehnungen (leerer und zu langer Titel, unbekannter und entfernter Typ, Frist ausserhalb des Bereichs), Bearbeiten (Status und Fach bleiben, alte Werte bei Fehler, gelöschtes Dokument), Kernprozess Abgeben und Zurücknehmen, gelöschtes Dokument abgeben, Sortierung pro Fach, Fristenliste mit Fachname, **keine N+1-Abfragen**, Datei öffnen (keine Datei, gelöschte Datei, vorhandene Datei), Zähler |
| `SubjectServiceTests` | 18 | Anlegen in Grossbuchstaben, Leerzeichen, ohne Lehrperson, leerer und zu langer Name (inkl. genau Höchstlänge), zu lange Lehrperson, Duplikat in anderer Schreibweise und mit Umlaut, Bearbeiten (eigener Name erlaubt, fremder Name abgelehnt, gelöschtes Fach), Zähler pro Fach, **keine N+1-Abfragen**, Platzhalter, Löschen |
| `StartupServiceTests` | 4 | Datenbank vorbereiten und Beispieldaten nur beim ersten Start, nicht bei vorhandenen Fächern |
| `DocumentMapperTests` | 14 | Restzeit-Text, Regel "überfällig", Mapping mit und ohne Frist/Datei |
| `SubjectMapperTests` | 4 | Initialen |
| `DisplayTextsTests` | 3 | Einzahl und Mehrzahl in den Anzeigetexten |
| `DatabaseSettingsTests` | 6 | Verbindungszeichenfolge aus der Einstellungsdatei lesen |

Alle Tests folgen dem AAA-Muster; die Namen sind nach
`Method_Scenario_ExpectedResult` aufgebaut. Die Service-Tests laufen gegen
`InMemoryRepository<T>` (`SchulApp.Tests/Fakes/`): ein Fake, der `IRepository<T>` mit
einer Liste im Speicher umsetzt. Weil die Services nur das Interface kennen, merken sie
den Unterschied nicht. Der Fake zählt ausserdem die Lesezugriffe (`QueryCount`), damit
die Tests das N+1-Problem ausschliessen können. Kein Unit Test erreicht die Datenbank.
Dass die App mit der echten Datenbank startet, prüft die CI (siehe README, Vertiefung V-C).

### Bewusste Refactoring-Entscheide (04.12.2026)

1. **Doppelten Code entfernt (DRY):** `SubjectRepository` und `DocumentRepository`
   enthielten dieselben Methoden für Speichern, Ändern und Löschen. Jetzt stehen sie einmal
   in der generischen Basisklasse `Repository<T>`; die beiden Klassen überschreiben nur,
   was sich unterscheidet (Sortierung, Texte bereinigen).
2. **Filtern dort, wo die Daten liegen:** Statt `GetAll()` und `Where` im Service gibt
   der Service eine Bedingung an `Find` weiter, und die Datenbank filtert.
3. **Abhängigkeit über ein Interface:** Der `StartupService` erzeugte `DbInitializer`
   selbst und war deshalb nicht ohne Datenbank testbar. Jetzt bekommt er
   `IDbInitializer` über den Konstruktor, wie die Repositories.
4. **Tests ohne Datenbank:** Die Service-Tests bauten echte Repositories und konnten
   deshalb nur Ablehnungen prüfen, die vor dem Datenbankzugriff passieren. Mit dem Fake
   sind jetzt auch Abgeben, Fristenliste, Sortierung, Bearbeiten und die Eindeutigkeit der
   Fachnamen getestet.

Begründungen und Alternativen: [Architekturentscheide.md](Architekturentscheide.md),
A3, A4, A6 und A7.

## B4 - Kontrolle

Negativtests (echte Fehlerfälle) sind unter anderem:

- `Add_EmptyName_ThrowsValidationException` (SubjectServiceTests)
- `Add_EmptyTitle_ThrowsValidationException` (DocumentServiceTests)
- `Add_RemovedType_ThrowsValidationException` (DocumentServiceTests, drei Fälle)
- `Add_SameNameInOtherSpelling_ThrowsAndSavesNothing` (SubjectServiceTests, drei Fälle)
- `Update_EmptyTitle_ThrowsAndKeepsOldValues` (DocumentServiceTests)
- `ToggleSubmission_DeletedDocument_ThrowsValidationException` (DocumentServiceTests)
- `GetFilePathToOpen_FileWasDeleted_ThrowsValidationException` (DocumentServiceTests)

Stand der Prüfung: GitHub Actions baut und testet bei jedem Push auf Windows mit .NET 10
(siehe README). Letzter Lauf: 78 von 78 Tests grün.

## Reflexion & KI-Protokoll (K4)

Fortsetzung des Protokolls aus K0-K3.

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| K4-1 | Code-Review (B1, B2) | "Weiter mit K4" - K4-Unterlagen und Naming-Zusatzblatt als Vorgabe, bestehender Code als Kontext. | Liste der Naming-Verstösse, Magic Strings und SRP-Stellen (siehe oben) und deren Umsetzung. | Gut: Die KI hat das Naming-Zusatzblatt als Checkliste genommen und jede Änderung einer Regel zugeordnet. Offen blieb damals die gemischte Sprache (englische Namen aus den Unterlagen neben deutschen); das haben wir erst später mit der Umstellung auf Englisch behoben. | Formatierung in einer Serviceklasse ist ein Verstoss gegen Single Responsibility, auch wenn die Schichten formal stimmen. |
| K4-2 | Testprojekt (B3) | Teil von K4-1. | Solution und xUnit-Testprojekt. | Besonderheit: Weil das Testprojekt in einem Unterordner des Hauptprojekts liegt, musste `SchulApp.csproj` diesen Ordner vom Kompilieren ausschliessen. | Ein Testprojekt im Unterordner des Hauptprojekts wird sonst vom Hauptprojekt mitkompiliert. |
| K4-3 | Tests generieren (B3) | Teil von K4-1. | 35 Tests in fünf Testklassen, davon pro Fall der Restzeit-Berechnung einer. | Korrigiert: Eine Analyzer-Warnung (`Assert.Equal` für die Listengrösse) wurde auf `Assert.Single` geändert. Zu prüfen war, ob die Tests die richtigen Regeln festschreiben: "am Tag der Frist noch nicht überfällig" und "Fachname unabhängig von Gross-/Kleinschreibung eindeutig". Beide Regeln galten schon im ersten K0-Stand. | Damit eine Regel mit Datum testbar ist, darf sie nicht selbst die Systemuhr abfragen; der Stichtag wird übergeben. |

Fragen aus Kapitel 7 - bitte aus eigener Erfahrung beantworten:

- **Welche Prompts habt ihr verwendet, um Code-Smells zu finden und Tests zu generieren?** Ein einziger: "Weiter mit K4", mit den K4-Unterlagen und dem Naming-Zusatzblatt als PDF. Review, Umbau und Tests entstanden in einem Durchgang.
- **Wo hat die KI beim Testen gut geholfen - wo musstet ihr die generierten Tests korrigieren oder ergänzen?** Gut: Für jede Regel gibt es einen Positiv- und einen Negativtest, und die sechs Fälle des Restzeit-Texts haben je einen eigenen Test. Korrigiert wurde nur die Analyzer-Warnung. Ergänzt wurden in K5 vier Tests für die Einstellungsdatei.
- **Hat die KI Testfälle vorgeschlagen, die fachlich falsch waren? Woran habt ihr das erkannt?** Kritisch sind die Tests, die eine fachliche Entscheidung festlegen, die man auch anders treffen könnte. Davon gibt es zwei: Am Tag der Frist gilt ein Dokument noch nicht als überfällig, und "Mathematik" und "mathematik" gelten als dasselbe Fach. Der Vergleich mit dem ursprünglichen K0-Code zeigt: Dort stand bereits "Frist kleiner als heute" und `COLLATE NOCASE` in den Abfragen. Die Tests schreiben also das bestehende Verhalten fest und führen keine neue Regel ein.
- **Was hat sich für euch am meisten verändert - der Code selbst oder euer Vertrauen in seine Korrektheit?** Das Vertrauen. Der Nutzen zeigte sich bei der Umstellung auf englische Bezeichner: Dabei wurden praktisch alle Dateien geändert, und nach dem Umbau liefen dieselben 39 Tests wieder grün. Ohne Tests hätten wir jede Funktion von Hand durchklicken müssen. Es gibt aber auch eine Grenze: Datenzugriff und Oberfläche sind nicht abgedeckt, dort bleibt nur das Ausprobieren.
