# LB1 - Übersicht für die Bewertung

Diese Seite ordnet die SchulApp den fünf Kriterien aus dem Kriterienraster LB1 zu und
zeigt, wo der Nachweis jeweils steht. Die Überarbeitung für die LB1 entstand im Branch
`feature/lb1-feedback` und kam über `feature/lb1-abgabe` (Pull Request #14) nach `main`.

**Stand der Prüfung:** Bei jedem Push baut GitHub Actions die App auf Windows mit .NET 10
und führt alle Tests aus (`.github/workflows/ci.yml`). Letzter Lauf: **109 von 109 Tests
grün**, die Zeilenabdeckung steht in der Zusammenfassung jedes Laufs unter
[Actions](https://github.com/pak111-jpg/PRG1_Smart-LMS/actions/workflows/ci.yml).
Lokal: `dotnet test` im Projektordner.

## 1. Funktionalität (20 %)

### CRUD

| Entität | Create | Read | Update | Delete |
|---------|--------|------|--------|--------|
| Fach | "Fach anlegen" (Name, Lehrperson) | Fächerliste mit Zählern; Auswertung pro Fach | "Bearbeiten" unter der Fächerliste oder Menü **Fach > Fach bearbeiten…** | "Löschen" mit Rückfrage; die Dokumente löscht die Datenbank mit (Kaskade) |
| Dokument | Eingabemaske "Dokument ablegen" (Titel, Typ, Frist, Datei) | Tabelle pro Fach, Fristenliste über alle Fächer, **Dokument > Alle Dokumente…** mit Suche, Filter und Sortierung | "Bearbeiten" in der Tabelle oder Menü **Dokument > Ausgewähltes Dokument bearbeiten…**; Kernprozess "Abgeben" / "Zurücknehmen" | "Löschen" in der Tabelle mit Rückfrage |

Die Bearbeiten-Dialoge prüfen die Eingaben über dieselben Service-Regeln wie das Anlegen.
Bei einem Regelverstoss bleibt der Dialog mit den Eingaben offen.

### Fehlerbehandlung und Grenzfälle

| Fall | Verhalten der App | Test |
|------|-------------------|------|
| Leerer Fachname oder Titel | Hinweis, nichts wird gespeichert | `SubjectServiceTests.Add_EmptyName_…`, `DocumentServiceTests.Add_EmptyTitle_…` |
| Fach gibt es schon, auch in anderer Schreibweise und mit Umlaut ("FRANZÖSISCH" / "Französisch") | Hinweis "Das Fach … gibt es bereits." | `Add_NameAlreadyExists_…`, `Add_NameWithUmlautInOtherCase_…`, gegen SQLite: `NameExists_SameNameWithUmlautInOtherCase_ReturnsTrue` |
| Fach in eigene Schreibweise umbenennen ("mathematik" → "Mathematik") | erlaubt | `Update_OwnNameInOtherCase_IsAllowed` |
| Zu lange Eingaben (Fach und Lehrperson 50, Titel 120, Dateipfad 260 Zeichen) | Hinweis mit der Höchstlänge; genau die Höchstlänge ist erlaubt | `Add_NameTooLong_…`, `Add_NameWithMaximumLength_IsAccepted`, `Add_TitleTooLong_…`, `Add_TeacherTooLong_…` |
| Unbekannter Dokumenttyp | Hinweis | `Add_UnknownType_…` |
| Frist ausserhalb 2000-2099 (Tippfehler im Jahr) | Hinweis; die Grenzen selbst sind erlaubt | `Add_DueDateOutsidePlausibleRange_…` (2 Fälle), `Add_DueDateOnRangeLimits_IsAccepted` |
| Ungültiges Datum im Feld "Frist" getippt ("31.02.2026") | Hinweis, statt das Datum still zu verwerfen | nicht automatisiert (Ereignis `DateValidationError` des DatePickers) |
| Eintrag wurde inzwischen gelöscht (Abgeben, Bearbeiten) | Hinweis "… gibt es nicht mehr.", Ansicht wird neu geladen | `ToggleSubmission_DeletedDocument_…`, `MarkAsSubmitted_NonExistingDocument_…`, `Update_NonExisting…`, `GetForEdit_NonExistingDocument_…` |
| Regelverstoss beim Bearbeiten | alte Werte bleiben gespeichert, Dialog bleibt offen | `Update_EmptyTitle_ThrowsAndKeepsOldValues`, `Update_NameOfAnotherSubject_ThrowsAndKeepsOldName` |
| `%` oder `_` in der Suche | werden wörtlich gesucht ("50%" findet nicht "500") | gegen SQLite: `Search_PercentSign_…`, `Search_Underscore_…` |
| Umlaute in der Suche ("PRÜF") | findet "Prüfung" in jeder Schreibweise | gegen SQLite: `Search_TitleWithUmlaut_IsFoundInAnyCase` (3 Fälle) |
| Leerer Dateipfad oder leere Frist | wird als "keine Datei" / "keine Frist" gespeichert | `Add_BlankFilePath_StoresNoFile`, `Add_BlankDueDateAndFilePath_AreStoredAsNull` |
| `appsettings.json` enthält kein gültiges JSON oder einen falschen Wert | ungültiges JSON: Fehlermeldung beim Start statt Absturz (`Window_Loaded`); fehlender oder leerer Wert: Standarddatei | `DatabaseSettingsTests` (6 Fälle) |
| Datenbank mit altem, deutschem Schema | Migration übernimmt alle Daten | `Initialize_DatabaseWithGermanSchema_CopiesDataIntoEnglishTables` |
| Fehler der Datenbank | Fehlermeldung mit Ursache, die App läuft weiter | `try`/`catch` in jedem Fenster |
| Fehler, den kein Fenster abfängt | Meldung statt Absturz | `App.DispatcherUnhandledException` |

Dass die App startet und alle Fenster ohne Fehler öffnen, prüfen die UI-Tests in
`SchulApp.Tests/Ui/WindowSmokeTests.cs` bei jedem Push (siehe Abschnitt 4).

## 2. Schichtenarchitektur (25 %)

- Schichten, Diagramm und Aufruftabelle: [K1_Schichtenarchitektur.md](K1_Schichtenarchitektur.md),
  aktueller Stand in [K3_Interfaces_Repository_DTOs.md](K3_Interfaces_Repository_DTOs.md).
- Begründete Entscheide mit Alternativen: [Architekturentscheide.md](Architekturentscheide.md)
  (A1-A10).
- Neu mit der LB1:
  - Die Repositories erzeugen den `DbContext` nicht mehr selbst, sondern über
    `IDbContextFactory<AppDbContext>` (A6).
  - Der `StartupService` kennt die Datenbank nur noch über `IDbInitializer`. Damit greift
    kein Service mehr auf eine konkrete DataAccess-Klasse zu.
  - `App.xaml.cs` ist die einzige Stelle, die alle Schichten kennt (A3).

**Kontrolle (Suche im Code):**

| Suche | Treffer |
|-------|---------|
| `using SchulApp.DataAccess` in Fenstern und `Controls/` | nur `App.xaml.cs` (Startpunkt) |
| `new SubjectRepository`, `new DocumentRepository`, `new DbInitializer` | nur `App.xaml.cs` (und Tests) |
| `AppDbContext` in `Services/`, Fenstern und `Controls/` | keine; nur `App.xaml.cs` erzeugt die `AppDbContextFactory` |
| Entity-Klassen (`Subject`, `Document`) in den Fenstern | keine; die Fenster arbeiten mit DTOs |

## 3. ORM + Repository + DTOs (25 %)

- **EF Core:** `AppDbContext` mit Beziehung, Tabellennamen, Collation und Index
  ([K2_EFCore.md](K2_EFCore.md)). Zwei Migrations; die zweite wurde von Hand so
  umgeschrieben, dass beim Umbenennen der Tabellen keine Daten verloren gehen.
  **Getestet:** Alle Migrations laufen auf einer leeren Datenbank, ein zweiter Start
  zerstört nichts, und Daten aus dem alten Schema werden übernommen (`DbInitializerTests`).
- **Repository:** `IRepository<T>`, `ISubjectRepository`, `IDocumentRepository`,
  generische Basisklasse `Repository<T>` ([K3](K3_Interfaces_Repository_DTOs.md)). Die
  Services kennen nur die Interfaces.
- **DTOs:** `SubjectDto`, `DocumentDto`, `SubjectStatisticsDto` und seit LB1
  `DocumentEditDto` für den Bearbeiten-Dialog. Keine Entity erreicht ein Fenster.

**Typische ORM-Fallen - vermieden und mit Tests nachgewiesen:**

| Falle | Massnahme | Nachweis |
|-------|-----------|----------|
| N+1-Problem | `Include()` für Fristenliste, Fächerliste und "Alle Dokumente" | `QueryCounter` zählt die SQL-Abfragen: `GetOpenDueDates_…_LoadsSubjectsInOneQuery` und `GetAllWithDocuments_…_LoadsEverythingInOneQuery` verlangen genau **eine** Abfrage |
| Lazy Loading | nicht eingeschaltet (kein Proxies-Paket); verbundene Daten nur über `Include()` | `GetBySubject_Documents_AreSortedAndLoadedWithoutSubject`: `Document.Subject` bleibt leer, es läuft genau eine Abfrage |
| Unnötiges Change Tracking | `AsNoTracking()` bei allen lesenden Abfragen | Code in `Repository<T>`, `SubjectRepository`, `DocumentRepository` |
| Langlebiger Context | ein Context pro Methode über die Factory, mit `using` | [Architekturentscheide.md](Architekturentscheide.md), A6 |
| Eigenheiten von SQLite (`NOCASE` und `LIKE` nur für A-Z, Platzhalter `%` `_`) | Vergleich im Speicher, Escape-Zeichen in `LIKE` | Integrationstests gegen SQLite (siehe Abschnitt 1) |

## 4. Codequalität + Testing (25 %)

| Art | Testklassen | Tests |
|-----|-------------|-------|
| Unit Tests mit Fake-Repositories | `SubjectServiceTests` (17), `DocumentServiceTests` (23), `StatisticsServiceTests` (3), `StartupServiceTests` (4) | 47 |
| Unit Tests ohne Abhängigkeiten | `DocumentMapperTests` (14), `SubjectMapperTests` (4), `DisplayTextsTests` (3), `DatabaseSettingsTests` (6) | 27 |
| Integrationstests gegen SQLite im Arbeitsspeicher | `SubjectRepositoryTests` (7), `DocumentRepositoryTests` (19), `DbInitializerTests` (3) | 29 |
| UI-Tests (echte WPF-Fenster) | `WindowSmokeTests` (6) | 6 |
| **Total** | | **109** |

Die Tests folgen dem AAA-Muster und dem Namensschema `Method_Scenario_ExpectedResult`.
Neben dem Normalfall prüfen sie Fehlerfälle und Grenzwerte (siehe Tabelle in Abschnitt 1).
Die UI-Tests öffnen jedes Fenster. Das Hauptfenster läuft dabei durch alle Schichten bis
zur Datenbank. Die Bearbeiten-Dialoge werden wie von einem Benutzer ausgefüllt und
gespeichert. Ausserdem prüfen sie, dass Buttons und Tabellenspalten vollständig sichtbar
sind.

**Zeilenabdeckung** (GitHub Actions, `dotnet-coverage`, ohne Migrations und generierten Code):

| Bereich | vor LB1 | nach LB1 |
|---------|---------|----------|
| `Services/` | 81 % | 100 % |
| `DataAccess/` | 6 % | 97 % |
| `Models/`, `Dtos/` | 92-100 % | 100 % |
| Fenster, `App`, `Controls/` | 0 % | 40 % |
| **Gesamt** | **26 %** | **71 %** |

**Bewusste Refactorings in der LB1:**

1. `ReloadLists()` ersetzt das an sieben Stellen wiederholte Paar `LoadSubjects()` +
   `LoadDueDates()` im Hauptfenster (DRY).
2. Jede Eingaberegel ist eine eigene private Methode (`ValidateTitle`, `ValidateType`,
   `ValidateDueDate`, `ValidateName`, …), die Anlegen und Bearbeiten gemeinsam nutzen.
3. Beim Bearbeiten werden zuerst alle Regeln geprüft und erst dann die Entity geändert -
   eine Entity ist nie halb geändert.
4. Grenzwerte und Meldungen sind Konstanten (`MaxTitleLength`, `MessageDocumentNotFound`, …);
   die Tests verwenden dieselben Konstanten statt kopierter Texte.
5. Das Ereignis des UserControls heisst `SubmitRequested` statt `AddRequested`, weil es seit
   LB1 auch "Speichern" im Bearbeiten-Dialog auslöst.
6. Test-Smells behoben: ein Test prüfte nebenbei etwas ohne Bezug (jetzt eigene Klasse
   `DisplayTextsTests`), `Assert.True(x == null)` wurde zu `Assert.Null(x)`, und ein Test,
   der eigentlich die Filterlogik des Fakes prüfte, prüft jetzt das Mapping. Die
   Filterlogik selbst wird gegen SQLite getestet.

Clean-Code-Review aus K4: [K4_CleanCode_UnitTesting.md](K4_CleanCode_UnitTesting.md).

## 5. Vertiefungen (freiwillig)

| Vertiefung | Wo beschrieben | Trägt bei zu Kriterium |
|------------|----------------|------------------------|
| Robuste Fehlerbehandlung: Bearbeiten mit Validierung, Grenzfälle, globale Fehlerbehandlung | Abschnitt 1 | Funktionalität |
| WPF-Vertiefung: Menu, ProgressBar, eigenes UserControl (wiederverwendet im Bearbeiten-Dialog) | [K0_KI_Protokoll.md](K0_KI_Protokoll.md), Abschnitte 5 und 6 | Funktionalität |
| Context-Factory und `IDbInitializer`, begründete Architekturentscheide | [Architekturentscheide.md](Architekturentscheide.md) | Schichtenarchitektur |
| Generische Repository-Basisklasse `Repository<T>` | [K3](K3_Interfaces_Repository_DTOs.md), "Vertiefung: Generische Basisklasse" | ORM + Repository + DTOs |
| `Include()` und N+1: gemessen (K2) und per Test nachgewiesen (LB1) | [K2](K2_EFCore.md), Abschnitt 3 oben | ORM + Repository + DTOs |
| Fake-Repositories für Service-Tests | [K4](K4_CleanCode_UnitTesting.md), "Vertiefung: Fake-Repositories" | Codequalität + Testing |
| Integrationstests gegen SQLite inkl. Migrations, UI-Tests, CI auf Windows mit Coverage | Abschnitt 4 | Codequalität + Testing |

## 6. Reflexion & KI-Protokoll (LB1)

Fortsetzung des Protokolls aus K0-K4.

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| LB1-1 | Selbstcheck gegen das Kriterienraster (03.12.2026, Claude) | "wie würde unser produkt bewertet werden" - mit dem Kriterienraster als PDF und dem Link zum Repository. | Eine Einschätzung pro Kriterium (4 / 4 / 5 / 5 / 3, gewichtet 4.45 von 5) und eine Liste der Lücken: Platzhalter im KI-Protokoll, Update nur als "Abgabe umschalten", Vertiefungen keinem Kriterium zugeordnet, echte Repositories ungetestet, Fake verhält sich anders als SQLite. | Gut: Jede Lücke mit Datei und Zeile belegt. Grenze: Die KI konnte die WPF-App in ihrer Umgebung (Linux, kein Zugriff auf NuGet) weder bauen noch starten. Die Einschätzung beruhte nur auf dem Lesen des Codes, und "39 von 39 Tests grün" übernahm sie aus unserer Doku. | Eine Einschätzung ohne Build und ohne Testlauf ist eine Vermutung. Deshalb kam im nächsten Schritt die CI dazu. |
| LB1-2 | Überarbeitung nach dem Raster (03.12.2026, Claude) | "kannst du das alles korrigieren, so dass wir alle Punkte bekommen" | Branch `feature/lb1-feedback`: CI auf Windows, Context-Factory und `IDbInitializer`, Bearbeiten von Fach und Dokument, strengere Validierung, 70 neue Tests (von 39 auf 109), diese Übersicht und die Architekturentscheide. | Geprüft wurde nicht durch Lesen, sondern durch die CI: zuerst der unveränderte Stand (39 von 39 grün), dann jeder Push. Die Platzhalter im Protokoll hat die KI nicht mit erfundenen Prompts gefüllt, sondern vermerkt, dass die Prompts nicht protokolliert wurden. Die KI konnte die Screenshots aus der CI nicht herunterladen. Ob Buttons und Spalten sichtbar sind, prüfen deshalb die UI-Tests per Code. | Eine KI kann Tests schreiben, die sie selbst nicht ausführen kann. Erst ein Lauf auf der echten Plattform (Windows, WPF, SQLite) zeigt, ob sie stimmen. |
| LB1-3 | Fehler aus früheren KI-Schritten, beim Review gefunden | Teil von LB1-1. | Vier Befunde, in der Tabelle unten mit "Review für die LB1" markiert. | Alle korrigiert und mit Tests abgesichert. | Ein grüner Test mit Fake beweist nur, was der Fake nachbildet - nicht, was die Datenbank tut. |
| LB1-4 | Abgleich vor der Abgabe (03./04.12.2026, Claude Code) | "Was fehlt jetzt noch spezifisch in unserem Projekt?" - mit dem ILIAS-Export der Unterlagen. Danach: "können wir mal starten das auszubessern". | Befund für `main`: Bearbeiten fehlt (CRUD unvollständig), Platzhalter im KI-Protokoll, keine gebündelten Architekturentscheide. Die KI stellte fest, dass der Branch `feature/lb1-feedback` das meiste davon enthält, aber ohne Merge geschlossen war, und brachte ihn über `feature/lb1-abgabe` auf den aktuellen Stand. | Gut: Die KI las `Versionierung.txt` und bemerkte, dass die Vertiefungen seit dem 20.11.2026 freiwillig sind - ihre erste Einschätzung beruhte noch auf dem alten Raster. Grenze: Auf dem Linux-Laptop liess sich die WPF-App weder bauen noch starten, geprüft wurde wieder nur über die CI auf Windows. Die Prompts vom 18.09.2026 konnte auch das Teammitglied, das sie geschrieben hatte, nicht mehr nennen; sie bleiben als "nicht protokolliert" vermerkt. | Ein geschlossener Pull Request ist nicht gemergt: Was nicht auf `main` liegt, sieht bei der Bewertung niemand. Und Prompts muss man am selben Tag notieren. |
| LB1-5 | Vorbereitung auf die Präsentation LB2 (03.12.2026, Claude Code, zeitlich vor LB1-4) | "Oke siehst du mein Github Repo [...] ich muss mich nun vorbereiten" - mit den Guidelines des Dozenten zur Präsentation und dem Link zum Repository. | Eine Lerntabelle pro Thema (Schichten, Verdrahtung, Repository, DTO, EF Core, Migration, N+1, Validierung, Tests): jeweils Datei und Methode, Entscheid mit Alternative und ein "Was wenn". Dazu der Ablauf bei leerer Datenbank von `Window_Loaded` bis `StatisticsService.Calculate` und ein Vorschlag für die Aufteilung der 5 Minuten Demo. | Gut: Die KI gab keine Musterantworten zum Auswendiglernen, sondern verwies auf Stellen im eigenen Code. Sie bemerkte dabei, dass `main` und der Branch `feature/lb1-feedback` zwei verschiedene Stände waren, und baute die Tabelle auf `main` auf. Korrigiert: Die Tabelle beschrieb danach den alten Stand; nach dem Merge von #14 stimmen zwei Zeilen nicht mehr (Context aus der Factory, `IDbInitializer`). | Erklären können wir nur, was wir im Code selbst nachgeschlagen haben. Eine Lernhilfe der KI veraltet mit dem nächsten Merge. |

### Fehler in KI-gestützten Schritten und ihre Korrektur

| Wo | Was falsch war | Wie erkannt | Korrektur |
|----|----------------|-------------|-----------|
| Titelsuche (K2) | `LIKE` ignoriert in SQLite die Schreibweise nur für A-Z: "PRÜF" fand "Prüfung" nicht. | Die KI fand es selbst beim Durchklicken (K2-5). | Vergleich zusätzlich mit klein- und grossgeschriebenem Suchtext; seit LB1 als Test gegen SQLite. |
| Migration `RenameSchemaToEnglish` | Das Werkzeug von EF Core erzeugte im KI-gestützten Umbau beim Umbenennen der Tabellen "löschen und neu anlegen" - alle Daten wären verloren gegangen. | Lesen der generierten Migration vor dem Commit. | Von Hand auf "Daten kopieren" umgeschrieben; seit LB1 mit Test, der Daten im alten Schema anlegt und nach der Migration prüft. |
| Fake-Repository (K4) | Der Fake verglich Fachnamen mit `OrdinalIgnoreCase`, das echte Repository verliess sich auf SQLite `NOCASE` (nur A-Z). Die Tests waren grün, die App liess aber "FRANZÖSISCH" neben "Französisch" zu. | Review für die LB1. | `NameExists` vergleicht im Speicher; Integrationstest gegen SQLite. |
| Titelsuche (K2) | `%` und `_` im Suchtext wirkten als Platzhalter: "50%" fand auch "500". | Review für die LB1. | Escape-Zeichen in `LIKE`; zwei Integrationstests. |
| `IRepository.Update` (K3) | Die Methode war implementiert, aber nirgends aufgerufen. Fach und Dokument liessen sich nicht bearbeiten, obwohl das Interface es vorsah. | Review gegen das Kriterium "alle CRUD-Operationen". | Bearbeiten in Service und UI, Tests auf allen Ebenen. |
| Test `GetOpenDueDates_…` (K4) | Der Test prüfte die Filterlogik, die im Fake nachgebaut war - nicht den Code der App. | Review für die LB1. | Test prüft jetzt das Mapping; der Filter wird gegen SQLite getestet. |

### Gesamtreflexion zum KI-Einsatz

**Wobei die KI geholfen hat:** Grosse, gleichförmige Änderungen (Umstellung auf englische
Bezeichner, Mapper-Klassen, Testgerüste) gingen schnell und konsistent. Die KI hat vor
neuer Arbeit jeweils zuerst den Ist-Stand gegen die Unterlagen abgeglichen. Und sie hat
Begründungen und Kontrollen gleich mitdokumentiert.

**Wo ihre Grenzen lagen:**

- Sie kennt die Eigenheiten der Laufzeitumgebung nicht sicher: Drei der sechs Fehler oben
  sind SQLite-Eigenheiten (`LIKE`, `NOCASE`, Platzhalter), die im C#-Code korrekt
  aussehen.
- Sie schreibt Tests, die zu ihrem eigenen Code passen. Wenn sie Fake und Test gleichzeitig
  erzeugt, prüft der Test die Annahmen der KI und nicht das echte Verhalten.
- Sie kann nicht wissen, was nicht im Repository steht. Die Prompts vom 18.09.2026 kann sie
  nicht nachliefern, und sie darf sie auch nicht erfinden.
- Sie konnte die App in ihrer eigenen Umgebung nicht starten.

**Wie wir KI-Ergebnisse prüfen:**

- Generierte Migrations lesen, bevor sie ins Repository kommen.
- Datenbanklogik gegen echtes SQLite testen, Service-Logik mit Fakes.
- Jeder Push wird auf Windows gebaut und getestet.
- Die UI-Tests öffnen die echten Fenster.
