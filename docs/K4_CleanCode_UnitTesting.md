# K4 - Clean Code und Unit Testing

> Hinweis: Dieses Dokument verwendet die heutigen, englischen Bezeichner. Während K4 waren
> die Namen deutsch; die Zuordnung steht in [Englische_Bezeichner.md](Englische_Bezeichner.md).

Die Architektur aus K3 ist unverändert. In K4 wurde der Code nach der
Clean-Code-Checkliste überarbeitet und sein Verhalten mit Unit Tests abgesichert.

## B1 - Code-Review

### Naming

Die Tabelle zeigt, was in K4 geändert wurde (damals mit deutschen Namen), und wie die
Stelle heute heisst.

| Vor K4 | Nach K4 | Heute (englisch) | Regel |
|--------|---------|------------------|-------|
| `Status(...)`, `Hinweis(...)`, `Fehler(...)` | `ZeigeStatus`, `ZeigeHinweis`, `ZeigeFehler` | `ShowStatus`, `ShowHint`, `ShowError` | Methoden sind Verben |
| `FokusAufTitel()` | `SetzeFokusAufTitel()` | `FocusTitle()` | Methoden sind Verben |
| `BeispieldatenAnlegen()` | `LegeBeispieldatenAn()` | `CreateSampleData()` | einheitliche Verbform |
| `KannAblegen` | `IstAblegenMoeglich` | `IsSubmitEnabled` (bis LB1 `IsAddEnabled`) | bool beginnt mit ist/hat (is/has) |
| `neuerStatus` | `istNeuAbgegeben` | `isNowSubmitted` | bool beginnt mit ist/hat (is/has) |
| `DokEingabe`, `TxtDokTitel` | `Eingabemaske`, `TxtDokumentTitel` | `InputForm`, `TxtDocumentTitle` | keine Abkürzungen |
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
  Datenbank. Heute heisst die Eigenschaft `IsSubmitted`; die Spalte wurde mit der
  Migration `RenameSchemaToEnglish` umbenannt.

### Magic Numbers und Magic Strings

| Wert | Wo vorher | Jetzt |
|------|-----------|-------|
| `"yyyy-MM-dd"` | DocumentService, StartupService, DocumentRepository (3x) | `Document.DueDateFormat` |
| `"yyyy-MM-dd HH:mm:ss"` | SubjectService, SubjectRepository (2x) | `Subject.CreatedAtFormat` |
| `"Auftrag"`, `"Prüfung"`, `"Notizen"`, `"Skript"`, `"Projekt"` | XAML der Eingabemaske, DocumentService, StartupService | Klasse `DocumentTypes` (inkl. `Default` und `All`); die ComboBox wird daraus gefüllt |
| `"–"` | DocumentService, StatisticsService | `DisplayTexts.NoValue` |
| `"✓"`, `"○"`, `"Abgegeben"`, `"Offen"`, `"dd.MM.yyyy"` | Mapping im DocumentService | Konstanten in `DocumentMapper` |
| `"Keine Lehrperson"`, `"?"`, `2` (Anzahl Initialen) | Mapping im SubjectService | Konstanten in `SubjectMapper` |
| `100.0` | StatisticsService | `OneHundredPercent` |

### DRY

- "1 Dokument" / "n Dokumente" stand an drei Stellen. Jetzt:
  `DisplayTexts.DocumentCount(count)`. Dabei ist ein Anzeigefehler verschwunden:
  Der Kopf der Dokumentenliste zeigte "1 Dokumente".
- Die Sortierung "ohne Frist ans Ende, dann nach Frist, dann nach Titel" stand im
  `DocumentRepository` zweimal und liegt jetzt in `SortByDueDate`.

## B2 - Single Responsibility

**1. Service und Formatierung getrennt.** `DocumentService` und `SubjectService`
enthielten seit K3 neben Regeln und Abläufen auch das Mapping auf DTOs samt allen
Anzeigetexten (Datumsformat, "in 3 Tagen", Initialen). Das ist genau das Warnsignal aus
den Unterlagen: Geschäftslogik und Formatierung in einer Klasse. Das Mapping liegt jetzt
in `DocumentMapper` und `SubjectMapper`. Eine Änderung an einem Anzeigetext betrifft nur
noch den Mapper, eine Änderung an einer Regel nur noch den Service - und beides lässt
sich getrennt testen.

**2. Eine Methode, drei Aufgaben.** `DocumentRepository.Search` filterte nach Titel,
filterte nach Status (switch) und sortierte (switch) in einer einzigen Methode. Sie ruft
jetzt drei Methoden mit je einer Aufgabe auf: `FilterByTitle`, `FilterByStatus` und
`Sort`.

**3. Systemuhr aus der Regel entfernt.** Die Regel "überfällig" in `Document` und die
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

| Testklasse | Tests | Was wird geprüft |
|------------|-------|------------------|
| `SubjectServiceTests` | 7 | Fach anlegen (gültig, mit Leerzeichen), leerer Name, doppelter Name, Löschen, Kennzahlen im SubjectDto |
| `DocumentServiceTests` | 9 | Dokument ablegen, Standardtyp, leerer Titel, Abgabe umschalten in beide Richtungen, unbekannte Id, Fristenübersicht, Zähler, Löschen |
| `DocumentMapperTests` | 12 | Restzeit-Text (6 Fälle), Regel "überfällig" (4 Fälle), Mapping mit und ohne Frist/Datei |
| `StatisticsServiceTests` | 3 | Kennzahlen pro Fach, Fach ohne Dokumente, Gesamtauswertung |
| `SubjectMapperTests` | 4 | Initialen (zwei Wörter, ein Wort, ein Buchstabe, leer) |
| **Total K4** | **35** | |
| `DatabaseSettingsTests` (seit K5) | 4 | Verbindungszeichenfolge aus der Einstellungsdatei lesen |
| **Total vor LB1** | **39** | |

Mit der Überarbeitung für die LB1 kamen Tests für das Bearbeiten, für die Grenzwerte der
Eingaben, Integrationstests gegen SQLite und UI-Tests dazu: heute **109 Tests** in zwölf
Testklassen. Die Aufteilung steht in [LB1_Uebersicht.md](LB1_Uebersicht.md), Abschnitt 4.

Alle Tests folgen dem AAA-Muster; die Namen sind nach
`Method_Scenario_ExpectedResult` aufgebaut.

## B4 - Kontrolle

Negativtests (echte Fehlerfälle) sind unter anderem:

- `Add_EmptyName_ThrowsValidationException` (SubjectServiceTests)
- `Add_NameAlreadyExists_ThrowsValidationException` (SubjectServiceTests)
- `Add_EmptyTitle_ThrowsValidationException` (DocumentServiceTests)
- `MarkAsSubmitted_NonExistingDocument_ThrowsAndChangesNothing` (DocumentServiceTests; bis LB1
  `…_ChangesNothing`, seither meldet der Service einen fehlenden Eintrag als Hinweis)

Stand der Prüfung: `dotnet test` mit .NET 10 ergab am Ende von K5 39 von 39 Tests grün.
Seit LB1 läuft jeder Push durch GitHub Actions auf Windows: 109 von 109 Tests grün.

## Vertiefung: Fake-Repositories

`SchulApp.Tests/Fakes/FakeSubjectRepository.cs` und `FakeDocumentRepository.cs`
implementieren `ISubjectRepository` bzw. `IDocumentRepository` mit einer `List<T>` im
Speicher. Alle Service-Tests verwenden diese Fakes - kein Service-Test spricht eine
Datenbank an. Seit LB1 gibt es zusätzlich Integrationstests gegen SQLite im Arbeitsspeicher:
Ein Fake prüft nur, was er nachbildet. Der Fake verglich Fachnamen zum Beispiel mit
`OrdinalIgnoreCase`, SQLite mit `NOCASE` nur für A-Z - die Service-Tests waren grün,
die App verhielt sich bei Umlauten trotzdem anders.

**Wäre das ohne das Interface aus K3 möglich gewesen?** Nein. Vor K3 erzeugten die
Services ihre DataAccess-Klasse selbst (damals `new FachDataAccess()`), und diese öffnete
direkt die SQLite-Datei. Ein Test hätte eine echte Datenbank gebraucht und wäre von deren
Inhalt abhängig gewesen. Erst weil die Services ihr Repository über den Konstruktor als
Interface erhalten, kann der Test eine andere Implementierung einsetzen.

## Challenge: Testabdeckung

- Methode mit mehreren Fallunterscheidungen: `DocumentMapper.GetRemainingText` hat sechs
  Fälle (ohne Frist, mehrere Tage überfällig, 1 Tag überfällig, heute, morgen, in
  mehreren Tagen) - pro Fall ein eigener Test in `DocumentMapperTests`.
- Anzahl Tests im Projekt: **35** am Ende von K4, **39** am Ende von K5, **109** seit LB1.
- Code Coverage, gemessen am 03.12.2026 mit `dotnet-coverage` über `dotnet test`
  (Zeilenabdeckung, ohne generierten Code und Migrations):

  | Bereich | Abgedeckte Zeilen | Anteil |
  |---------|-------------------|--------|
  | `Dtos/` | 32 von 32 | 100 % |
  | `Models/` | 26 von 28 | 93 % |
  | `Services/` | 352 von 434 | 81 % |
  | `DataAccess/` | 20 von 398 | 5 % |
  | Fenster, `App`, `Controls/` | 0 von 708 | 0 % |
  | **Gesamt** | **430 von 1600** | **27 %** |

  Seit LB1 misst die CI die Abdeckung bei jedem Push (jede Codezeile einmal gezählt, darum
  andere Zeilenzahlen): `Services/` 100 %, `DataAccess/` 97 %, Fenster 40 %, gesamt 71 %
  (vor LB1 mit derselben Messung: 81 %, 6 %, 0 %, 26 %).

  Die Zahlen bestätigen die Einschätzung: Regeln, Mapper und Services sind gut abgedeckt.
  Die echten Repository-Klassen sprechen mit der Datenbank und werden in den Tests durch
  Fakes ersetzt; das Code-Behind der Fenster ist nicht automatisiert getestet. Die tiefe
  Gesamtzahl kommt also daher, dass genau die Schichten ohne Geschäftslogik ungetestet
  sind.

## Reflexion & KI-Protokoll (K4)

Fortsetzung des Protokolls aus K0-K3.

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| K4-1 | Code-Review (B1, B2) | "Weiter mit K4" - K4-Unterlagen und Naming-Zusatzblatt als Vorgabe, bestehender Code als Kontext. | Liste der Naming-Verstösse, Magic Strings und SRP-Stellen (siehe oben) und deren Umsetzung. | Gut: Die KI hat das Naming-Zusatzblatt als Checkliste genommen und jede Änderung einer Regel zugeordnet. Offen blieb damals die gemischte Sprache (englische Namen aus den Unterlagen neben deutschen); das haben wir erst später mit der Umstellung auf Englisch behoben. | Formatierung in einer Serviceklasse ist ein Verstoss gegen Single Responsibility, auch wenn die Schichten formal stimmen. |
| K4-2 | Testprojekt und Fakes (B3, Vertiefung) | Teil von K4-1. | Solution, xUnit-Testprojekt, zwei Fake-Repositories. | Gut: Kein Test braucht eine Datenbank. Besonderheit: Weil das Testprojekt in einem Unterordner des Hauptprojekts liegt, musste `SchulApp.csproj` diesen Ordner vom Kompilieren ausschliessen. | Die Fakes sind nur möglich, weil die Services seit K3 ein Interface bekommen und nicht selbst eine Klasse erzeugen. |
| K4-3 | Tests generieren (B3, Challenge) | Teil von K4-1. | 35 Tests in fünf Testklassen, davon pro Fall der Restzeit-Berechnung einer. | Korrigiert: Eine Analyzer-Warnung (`Assert.Equal` für die Listengrösse) wurde auf `Assert.Single` geändert. Zu prüfen war, ob die Tests die richtigen Regeln festschreiben: "am Tag der Frist noch nicht überfällig" und "Fachname unabhängig von Gross-/Kleinschreibung eindeutig". Beide Regeln galten schon im ersten K0-Stand. | Damit eine Regel mit Datum testbar ist, darf sie nicht selbst die Systemuhr abfragen; der Stichtag wird übergeben. |

Fragen aus Kapitel 7 - bitte aus eigener Erfahrung beantworten:

- **Welche Prompts habt ihr verwendet, um Code-Smells zu finden und Tests zu generieren?** Ein einziger: "Weiter mit K4", mit den K4-Unterlagen und dem Naming-Zusatzblatt als PDF. Review, Umbau und Tests entstanden in einem Durchgang.
- **Wo hat die KI beim Testen gut geholfen - wo musstet ihr die generierten Tests korrigieren oder ergänzen?** Gut: Für jede Regel gibt es einen Positiv- und einen Negativtest, und die sechs Fälle des Restzeit-Texts haben je einen eigenen Test. Korrigiert wurde nur die Analyzer-Warnung. Ergänzt wurden in K5 vier Tests für die Einstellungsdatei.
- **Hat die KI Testfälle vorgeschlagen, die fachlich falsch waren? Woran habt ihr das erkannt?** Kritisch sind die Tests, die eine fachliche Entscheidung festlegen, die man auch anders treffen könnte. Davon gibt es zwei: Am Tag der Frist gilt ein Dokument noch nicht als überfällig, und "Mathematik" und "mathematik" gelten als dasselbe Fach. Der Vergleich mit dem ursprünglichen K0-Code zeigt: Dort stand bereits "Frist kleiner als heute" und `COLLATE NOCASE` in den Abfragen. Die Tests schreiben also das bestehende Verhalten fest und führen keine neue Regel ein.
- **Was hat sich für euch am meisten verändert - der Code selbst oder euer Vertrauen in seine Korrektheit?** Das Vertrauen. Der Nutzen zeigte sich bei der Umstellung auf englische Bezeichner: Dabei wurden praktisch alle Dateien geändert, und nach dem Umbau liefen dieselben 39 Tests wieder grün. Ohne Tests hätten wir jede Funktion von Hand durchklicken müssen. Die Messung zeigt aber auch die Grenze: Datenzugriff und Oberfläche sind nicht abgedeckt, dort bleibt nur das Ausprobieren.
