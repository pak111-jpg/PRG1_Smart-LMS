# K4 - Clean Code und Unit Testing

Der Code wurde nach der Clean-Code-Checkliste überarbeitet und sein Verhalten mit Unit
Tests abgesichert. In K4 waren die Namen noch deutsch; die Tabelle zeigt die Änderung von
damals und den heutigen englischen Namen.

## B1 - Code-Review

### Naming

| Vor K4 | Nach K4 | Heute | Regel |
|--------|---------|-------|-------|
| `Status(...)`, `Hinweis(...)`, `Fehler(...)` | `ZeigeStatus`, `ZeigeHinweis`, `ZeigeFehler` | `ShowStatus`, `ShowHint`, `ShowError` | Methoden sind Verben |
| `KannAblegen`, `neuerStatus` | `IstAblegenMoeglich`, `istNeuAbgegeben` | `IsSubmitEnabled`, `isNowSubmitted` | bool beginnt mit ist/hat (is/has) |
| `DokEingabe`, `TxtDokTitel` | `Eingabemaske`, `TxtDokumentTitel` | `InputForm`, `TxtDocumentTitle` | keine Abkürzungen |
| `d`, `f`, `t` in Lambdas | `dokument`, `fach`, `bereinigt` | `document`, `subject`, `trimmed` | aussagekräftig statt kurz |
| `Hinzufuegen` neben `GetAll` | - | alles englisch | keine gemischte Sprache |

Bewusst belassen: Präfixe an Steuerelementen (`TxtStatus`, `LstSubjects`). Sie bezeichnen
die Art des Steuerelements und unterscheiden z. B. `TxtSubjectCount` (Anzeige) von einer
Zahl `subjectCount`.

### Magic Numbers und Magic Strings

| Wert | Wo vorher | Jetzt |
|------|-----------|-------|
| `"yyyy-MM-dd"` | drei Klassen | `Document.DueDateFormat` |
| `"yyyy-MM-dd HH:mm:ss"` | zwei Klassen | `Subject.CreatedAtFormat` |
| `"Auftrag"`, `"Prüfung"` | XAML, zwei Services | Klasse `DocumentTypes` (`Default`, `All`); die ComboBox wird daraus gefüllt |
| `"–"` | zwei Services | `DisplayTexts.NoValue` |
| `"✓"`, `"Abgegeben"`, `"Offen"`, `"dd.MM.yyyy"` | Mapping | Konstanten in `DocumentMapper` |
| `100.0` | StatisticsService | `OneHundredPercent` |

## B2 - Single Responsibility

1. **Service und Formatierung getrennt.** `DocumentService` und `SubjectService`
   enthielten neben Regeln und Abläufen auch das Mapping auf DTOs samt Anzeigetexten. Das
   Mapping liegt jetzt in `DocumentMapper` und `SubjectMapper`. Eine Änderung an einem
   Anzeigetext betrifft nur den Mapper, eine Änderung an einer Regel nur den Service -
   und beides lässt sich getrennt testen.
2. **Eine Methode, drei Aufgaben.** `DocumentRepository.Search` filterte nach Titel und
   Status und sortierte in einer Methode. Sie ruft jetzt `FilterByTitle`,
   `FilterByStatus` und `Sort` auf.
3. **Systemuhr aus der Regel entfernt.** Die Regel "überfällig" griff direkt auf
   `DateTime.Today` zu. Neu wird der Stichtag übergeben (`IsOverdueOn(referenceDate)`);
   dadurch ist die Regel mit festen Daten testbar.

## B3 - xUnit-Testprojekt

`SchulApp.sln` enthält `SchulApp` und `SchulApp.Tests` (xUnit, Projektverweis auf das
Hauptprojekt). Ausführen: Test-Explorer oder `dotnet test`. Stand 04.12.2026: **83 von
83 Tests grün**.

| Testklasse | Tests | Was wird geprüft |
|------------|-------|------------------|
| `DocumentServiceTests` | 31 | Ablegen (gültig, Standardtyp, Grenzwerte der Frist), leerer und zu langer Titel, unbekannter Typ, Bearbeiten, Abgabe umschalten, fehlende Einträge, Fristenübersicht, Zähler, Löschen, Datei öffnen |
| `SubjectServiceTests` | 18 | Anlegen (gross gespeichert, Umlaute, Leerzeichen), leerer, zu langer und doppelter Name, Bearbeiten, Löschen, Kennzahlen im `SubjectDto` |
| `DocumentMapperTests` | 14 | Restzeit-Text, Regel "überfällig", Mapping mit und ohne Frist/Datei |
| `DatabaseSettingsTests` | 6 | Verbindungszeichenfolge aus der Einstellungsdatei lesen, auch bei fehlerhafter Datei |
| `StartupServiceTests` | 4 | Beispieldaten nur bei leerer Datenbank und nur einmal |
| `SubjectMapperTests` | 4 | Initialen |
| `StatisticsServiceTests` | 3 | Kennzahlen pro Fach, Fach ohne Dokumente, Gesamtauswertung |
| `DisplayTextsTests` | 3 | Einzahl und Mehrzahl in den Anzeigetexten |

Alle Tests folgen dem AAA-Muster; die Namen sind nach `Method_Scenario_ExpectedResult`
aufgebaut.

## B4 - Kontrolle

Positivtest: `Add_ValidName_SavesSubjectInUpperCaseAndReturnsId` (SubjectServiceTests). Negativtests (echte
Fehlerfälle) unter anderem:

- `Add_EmptyName_ThrowsValidationException` (SubjectServiceTests)
- `Add_NameAlreadyExists_ThrowsValidationException` (SubjectServiceTests)
- `Add_EmptyTitle_ThrowsValidationException` (DocumentServiceTests)
- `MarkAsSubmitted_NonExistingDocument_ThrowsAndChangesNothing` (DocumentServiceTests)

## Vertiefung: Fake-Repositories

`SchulApp.Tests/Fakes/FakeSubjectRepository.cs` und `FakeDocumentRepository.cs`
implementieren die Repository-Interfaces mit einer `List<T>` im Speicher. Alle
Service-Tests verwenden diese Fakes; kein Test spricht eine Datenbank an.

**Wäre das ohne das Interface aus K3 möglich gewesen?** Nein. Vor K3 erzeugten die
Services ihre DataAccess-Klasse selbst, und diese öffnete direkt die SQLite-Datei. Erst
weil die Services ihr Repository über den Konstruktor als Interface erhalten, kann der
Test eine andere Implementierung einsetzen.

**Grenze:** Ein Fake prüft nur, was er nachbildet. Was nur die echte Datenbank zeigt
(Suche, Migrations), prüfen wir von Hand in der laufenden App.

## Challenge: Testabdeckung

`DocumentMapper.GetRemainingText` hat sechs Fälle (ohne Frist, mehrere Tage überfällig,
1 Tag überfällig, heute, morgen, in mehreren Tagen) - pro Fall ein eigener Test.

Code Coverage, gemessen am 04.12.2026 mit `dotnet-coverage` (Zeilenabdeckung, ohne
generierten Code, Migrations und Testprojekt):

| Bereich | Abgedeckte Zeilen | Anteil |
|---------|-------------------|--------|
| `Dtos/` | 18 von 18 | 100 % |
| `Models/` | 17 von 17 | 100 % |
| `Services/` | 300 von 308 | 97 % |
| `DataAccess/` | 10 von 220 | 5 % |
| `UI/` und `App` | 0 von 522 | 0 % |
| **Gesamt** | **345 von 1085** | **32 %** |

Regeln, Mapper und Services sind fast vollständig abgedeckt. Die echten Repositories
werden in den Tests durch Fakes ersetzt, das Code-Behind ist nicht automatisiert
getestet - diese Schichten enthalten keine Geschäftslogik und werden von Hand geprüft.

## Reflexion & KI-Protokoll (K4)

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| K4-1 | Code-Review (B1, B2) | "Weiter mit K4" - K4-Unterlagen und Naming-Zusatzblatt als Vorgabe. | Liste der Naming-Verstösse, Magic Strings und SRP-Stellen und deren Umsetzung. | Gut: Jede Änderung ist einer Regel zugeordnet. Offen blieb die gemischte Sprache; das haben wir später mit der Umstellung auf Englisch behoben. | Formatierung in einer Serviceklasse verstösst gegen Single Responsibility, auch wenn die Schichten formal stimmen. |
| K4-2 | Testprojekt und Fakes (B3, Vertiefung) | Teil von K4-1. | Solution, xUnit-Testprojekt, zwei Fake-Repositories. | Gut: Kein Test braucht eine Datenbank. Besonderheit: Das Testprojekt liegt in einem Unterordner, `SchulApp.csproj` musste ihn vom Kompilieren ausschliessen. | Die Fakes sind nur möglich, weil die Services seit K3 ein Interface bekommen. |
| K4-3 | Tests generieren (B3, Challenge) | Teil von K4-1. | 35 Tests in fünf Testklassen. | Korrigiert: eine Analyzer-Warnung (`Assert.Single` statt `Assert.Equal` für die Listengrösse). Geprüft haben wir, ob die Tests die richtigen Regeln festschreiben (siehe unten). | Damit eine Regel mit Datum testbar ist, darf sie nicht selbst die Systemuhr abfragen. |

- **Welche Prompts habt ihr verwendet?** Einen: "Weiter mit K4", mit den K4-Unterlagen
  und dem Naming-Zusatzblatt als PDF.
- **Wo hat die KI beim Testen gut geholfen - wo musstet ihr korrigieren oder ergänzen?**
  Gut: Für jede Regel gibt es einen Positiv- und einen Negativtest. Korrigiert wurde die
  Analyzer-Warnung; ergänzt wurden später die Tests für Einstellungsdatei, Bearbeiten,
  Grenzwerte und Datei öffnen (von 35 auf 83).
- **Hat die KI Testfälle vorgeschlagen, die fachlich falsch waren?** Kritisch sind zwei
  Tests, die eine fachliche Entscheidung festlegen: Am Tag der Frist gilt ein Dokument
  noch nicht als überfällig, und "Mathematik" und "mathematik" sind dasselbe Fach. Der
  Vergleich mit dem K0-Code zeigt: Beides galt dort schon ("Frist kleiner als heute",
  `COLLATE NOCASE`). Die Tests schreiben also bestehendes Verhalten fest.
- **Was hat sich am meisten verändert - der Code oder euer Vertrauen?** Das Vertrauen.
  Bei der Umstellung auf englische Bezeichner wurden praktisch alle Dateien geändert, und
  danach liefen dieselben Tests wieder grün. Die Coverage zeigt aber auch die Grenze:
  Datenzugriff und Oberfläche bleiben Handarbeit.
