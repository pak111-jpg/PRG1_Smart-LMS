# Umstellung auf englische Bezeichner

Nach K5 wurde der Code vollständig auf englische Bezeichner und Kommentare umgestellt
(Branch `refactor/english-naming`, Pull Request [#10](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/10)). Der Merge wurde zurückgenommen
([#12](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/12)), weil er ohne Review erfolgt war; derselbe Inhalt liegt jetzt auf
`refactor/english-naming-v2`. Architektur und Verhalten sind unverändert.

## Warum

- Das Naming-Zusatzblatt zu K4 verlangt: eine Sprache wählen und dabei bleiben, nicht
  mischen. Vorher standen englische Namen aus den Unterlagen (`GetAll`, `Add`,
  `Repository`) neben deutschen (`Hinzufuegen`, `Loeschen`, `Fach`).
- Englisch ist in der Praxis die übliche Sprache für Code; Umlaute mussten vorher
  umschrieben werden (`Loeschen`, `Ueberfaellig`).

## Was englisch ist und was deutsch bleibt

| Englisch | Deutsch |
|----------|---------|
| Klassen, Methoden, Eigenschaften, Variablen | alle Texte, die der Benutzer sieht (Beschriftungen, Meldungen, Statuszeile) |
| Kommentare im Code und im XAML | die Dokumenttypen (`"Auftrag"`, `"Prüfung"`, ...), weil sie angezeigt und gespeichert werden |
| Tabellen- und Spaltennamen in der Datenbank | die Dokumentation unter `docs/` und das README |
| Namen der Tests und ihre Fehlermeldungen | Testdaten wie Fachnamen und Titel |

Der Projektname `SchulApp` und damit der Namespace bleiben, weil es der Name des
Produkts ist.

**Stand der Dokumentation:** Alle Dokumente K0 bis K5 verwenden die heutigen, englischen
Namen. Deutsche Namen stehen nur noch dort, wo ausdrücklich ein früherer Stand gemeint
ist:

- Klassen, die es nicht mehr gibt (`FachDataAccess` und `DokumentDataAccess` aus K1/K2),
- der Starter-Prompt in `K0_KI_Protokoll.md`,
- die Spalten "Vor K4" und "Nach K4" der Naming-Tabelle in `K4_CleanCode_UnitTesting.md`,
- das Schema der ersten Migration `InitialDbCreation` in `K2_EFCore.md`,
- der Abschnitt "Wichtigste Commits" im README.

Der Code unter den Tags `v1.0-k0` bis `v1.0-k5` hat noch die deutschen Namen.

Die Tabellen unten übersetzen die alten Namen in den heutigen Stand.

## Datenbank

(Stand damals. Am 03.12.2026 wurden alle Migrations durch eine einzige `InitialCreate`
ersetzt; `RenameSchemaToEnglish` gibt es im Projekt nicht mehr.)

Die Migration `RenameSchemaToEnglish` benennt Tabellen und Spalten um. EF Core hatte
dafür "Tabelle löschen und neu anlegen" generiert, was alle Daten gelöscht hätte. Die
Migration wurde deshalb von Hand angepasst: neue Tabellen anlegen, Daten mit
`INSERT INTO ... SELECT` kopieren, erst dann die alten Tabellen löschen. Geprüft mit
einer bestehenden Datenbank: Alle Fächer und Dokumente inklusive Abgabestatus waren nach
dem Start noch vorhanden.

| Vorher | Nachher |
|--------|---------|
| Tabelle `Fach` (Name, Lehrperson, Erstellt) | Tabelle `Subject` (Name, Teacher, CreatedAt) |
| Tabelle `Dokument` (Titel, Typ, Dateipfad, Frist, Abgegeben, FachId) | Tabelle `Document` (Title, Type, FilePath, DueDate, IsSubmitted, SubjectId) |

## Klassen

| Vorher | Nachher |
|--------|---------|
| `Fach`, `Dokument` | `Subject`, `Document` |
| `DokumentTypen`, `DokumentFilter`, `DokumentSortierung` | `DocumentTypes`, `DocumentFilter`, `DocumentSortOrder` |
| `FachDto`, `DokumentDto`, `FachAuswertungDto` | `SubjectDto`, `DocumentDto`, `SubjectStatisticsDto` |
| `IFachRepository`, `IDokumentRepository` | `ISubjectRepository`, `IDocumentRepository` |
| `FachRepository`, `DokumentRepository` | `SubjectRepository`, `DocumentRepository` |
| `Datenbankeinstellungen` | `DatabaseSettings` |
| `FachService`, `DokumentService` | `SubjectService`, `DocumentService` |
| `AuswertungService`, `StartService` | `StatisticsService`, `StartupService` |
| `FachMapper`, `DokumentMapper` | `SubjectMapper`, `DocumentMapper` |
| `ValidierungsException`, `Anzeigetexte` | `ValidationException`, `DisplayTexts` |
| `AuswertungWindow`, `AlleDokumenteWindow` | `StatisticsWindow`, `AllDocumentsWindow` |
| `Controls/DokumentEingabe` | `Controls/DocumentInput` |
| `FakeFachRepository`, `FakeDokumentRepository` | `FakeSubjectRepository`, `FakeDocumentRepository` |

Unverändert: `IRepository<T>`, `Repository<T>`, `AppDbContext`, `DbInitializer`,
`MainWindow`, `App`.

## Wichtigste Methoden und Eigenschaften

| Vorher | Nachher |
|--------|---------|
| `FachService.GetAlle()`, `Hinzufuegen(...)`, `Loeschen(...)` | `SubjectService.GetAll()`, `Add(...)`, `Delete(...)` |
| `DokumentService.GetByFach(...)` | `DocumentService.GetBySubject(...)` |
| `DokumentService.GetOffeneFristen()` | `DocumentService.GetOpenDueDates()` |
| `DokumentService.Suche(...)` | `DocumentService.Search(...)` |
| `DokumentService.Hinzufuegen(...)`, `Loeschen(...)` | `DocumentService.Add(...)`, `Delete(...)` |
| `DokumentService.AbgabeUmschalten(...)` | `DocumentService.ToggleSubmission(...)` |
| `DokumentService.MarkiereAlsAbgegeben(...)` | `DocumentService.MarkAsSubmitted(...)` |
| `ZaehleOffene(...)`, `ZaehleUeberfaellige(...)` | `CountOpen(...)`, `CountOverdue(...)` |
| `AuswertungService.GetAuswertungProFach()`, `GetGesamtauswertung()` | `StatisticsService.GetStatisticsPerSubject()`, `GetOverallStatistics()` |
| `StartService.Initialisiere()`, `LegeBeispieldatenAn()` | `StartupService.Initialize()`, `CreateSampleData()` |
| `IFachRepository.GetAlleMitDokumenten()`, `ExistiertName(...)` | `ISubjectRepository.GetAllWithDocuments()`, `NameExists(...)` |
| `IDokumentRepository.SetAbgegeben(...)` | `IDocumentRepository.SetSubmitted(...)` |
| `ZuDto(...)`, `BerechneRestText(...)`, `BerechneInitialen(...)` | `ToDto(...)`, `GetRemainingText(...)`, `GetInitials(...)` |
| `Dokument.Abgegeben`, `Frist`, `FristDatum`, `HatFrist` | `Document.IsSubmitted`, `DueDate`, `DueDateAsDate`, `HasDueDate` |
| `Dokument.IstUeberfaelligAm(...)` | `Document.IsOverdueOn(...)` |
| `Dokument.FristFormat`, `Fach.ErstelltFormat` | `Document.DueDateFormat`, `Subject.CreatedAtFormat` |
| `FristAnzeige`, `RestText`, `StatusZeichen`, `DateiAnzeige` | `DueDateDisplay`, `RemainingText`, `StatusSymbol`, `FileDisplay` |
| `AnzahlDokumente`, `AnzahlOffen`, `LehrpersonAnzeige` | `DocumentCount`, `OpenCount`, `TeacherDisplay` |

## Oberfläche

| Vorher | Nachher |
|--------|---------|
| `BtnAbgabeUmschalten_Click` | `BtnToggleSubmission_Click` |
| `BtnFachHinzufuegen_Click`, `BtnFachLoeschen_Click` | `BtnAddSubject_Click`, `BtnDeleteSubject_Click` |
| `Eingabemaske_Ablegen` (Ereignis `Ablegen`) | `InputForm_AddRequested` (Ereignis `AddRequested`), seit LB1 `InputForm_SubmitRequested` (Ereignis `SubmitRequested`) |
| `LadeFaecher()`, `LadeDokumente(...)`, `LadeFristen()` | `LoadSubjects()`, `LoadDocuments(...)`, `LoadDueDates()` |
| `ZeigeStatus`, `ZeigeHinweis`, `ZeigeFehler` | `ShowStatus`, `ShowHint`, `ShowError` |
| `LstFaecher`, `GrdDokumente`, `LstFristen`, `PrgAbgabe` | `LstSubjects`, `GrdDocuments`, `LstDueDates`, `PrgSubmission` |
| Style-Namen wie `Karte`, `Feld`, `Zeile`, `ButtonPrimaer` | `Card`, `Field`, `Row`, `ButtonPrimary` |

Mit der Umstellung ist auch eine Ausnahme aus dem K4-Review erledigt: Die Spalte
`Abgegeben` heisst jetzt `IsSubmitted` und folgt damit der Regel "bool beginnt mit
ist/hat" (im Englischen is/has).

## Kontrolle

- `dotnet build`: 0 Fehler, 0 Warnungen (mit .NET 10).
- `dotnet test`: 39 von 39 Tests grün.
- App gestartet auf einer Datenbank mit dem alten Schema: Migration lief durch, Daten
  vorhanden; Fach anlegen, Dokument ablegen, Abgeben, Suche und Auswertung funktionieren.
