# LB1 - Übersicht für die Bewertung

Diese Seite ordnet die SchulApp den fünf Kriterien aus dem Kriterienraster LB1 zu und
zeigt, wo der Nachweis jeweils steht. Die Überarbeitung für die LB1 entstand im Branch
`feature/lb1-feedback` und kam über `feature/lb1-abgabe` (Pull Request #14) nach `main`.

**Stand der Prüfung:** Am 03.12.2026 auf Windows mit .NET 10: `dotnet build` ohne Warnungen,
`dotnet test` mit **75 von 75 Tests grün**. Die App wurde zusätzlich auf einer Kopie der
Datenbank gestartet: Alle Migrations liefen durch.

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
| Fachname in beliebiger Schreibweise ("Mathe", " mathe ", "Französisch") | wird ohne Leerzeichen am Rand und in Grossbuchstaben gespeichert ("MATHE", "FRANZÖSISCH") | `Add_ValidName_SavesSubjectInUpperCaseAndReturnsId`, `Add_NameWithUmlaut_SavesUmlautInUpperCase`, `Add_NameWithSurroundingSpaces_…` |
| Fach gibt es schon, auch in anderer Schreibweise und mit Umlaut ("FRANZÖSISCH" / "Französisch") | Hinweis "Das Fach … gibt es bereits."; zusätzlich verhindert ein eindeutiger Index ein zweites Fach | `Add_NameAlreadyExists_…`, `Add_NameWithUmlautInOtherCase_…`; der Index steht in `AppDbContext` |
| Fach unter dem eigenen Namen erneut speichern (z. B. nur die Lehrperson ändern) | erlaubt, das Fach selbst zählt nicht als Duplikat | `Update_OwnNameInOtherCase_IsAllowed` |
| Datenbank mit Fachnamen in gemischter Schreibweise (vor der Umstellung) | Migration wandelt die Namen um; gleiche Namen bleiben als zwei Fächer erhalten, das jüngere bekommt seine Id angehängt | nicht automatisiert; am 03.12.2026 von Hand geprüft: App auf einer Kopie der Datenbank gestartet, " Französisch " wurde zu "FRANZÖSISCH", Index angelegt |
| Zu lange Eingaben (Fach und Lehrperson 50, Titel 120, Dateipfad 260 Zeichen) | Hinweis mit der Höchstlänge; genau die Höchstlänge ist erlaubt | `Add_NameTooLong_…`, `Add_NameWithMaximumLength_IsAccepted`, `Add_TitleTooLong_…`, `Add_TeacherTooLong_…` |
| Unbekannter Dokumenttyp | Hinweis | `Add_UnknownType_…` |
| Frist ausserhalb 2000-2099 (Tippfehler im Jahr) | Hinweis; die Grenzen selbst sind erlaubt | `Add_DueDateOutsidePlausibleRange_…` (2 Fälle), `Add_DueDateOnRangeLimits_IsAccepted` |
| Ungültiges Datum im Feld "Frist" getippt ("31.02.2026") | Hinweis, statt das Datum still zu verwerfen | nicht automatisiert (Ereignis `DateValidationError` des DatePickers) |
| Eintrag wurde inzwischen gelöscht (Abgeben, Bearbeiten) | Hinweis "… gibt es nicht mehr.", Ansicht wird neu geladen | `ToggleSubmission_DeletedDocument_…`, `MarkAsSubmitted_NonExistingDocument_…`, `Update_NonExisting…`, `GetForEdit_NonExistingDocument_…` |
| Regelverstoss beim Bearbeiten | alte Werte bleiben gespeichert, Dialog bleibt offen | `Update_EmptyTitle_ThrowsAndKeepsOldValues`, `Update_NameOfAnotherSubject_ThrowsAndKeepsOldName` |
| `%` oder `_` in der Suche | werden wörtlich gesucht ("50%" findet nicht "500") | nicht automatisiert (`DocumentRepository.Search`, Escape-Zeichen in `LIKE`) |
| Umlaute in der Suche ("PRÜF") | findet "Prüfung" in jeder Schreibweise | nicht automatisiert (`DocumentRepository.Search`); beim Durchklicken geprüft (K2-5) |
| Leerer Dateipfad oder leere Frist | wird als "keine Datei" / "keine Frist" gespeichert | `Add_BlankFilePath_StoresNoFile`, `Add_BlankDueDateAndFilePath_AreStoredAsNull` |
| `appsettings.json` enthält kein gültiges JSON oder einen falschen Wert | ungültiges JSON: Fehlermeldung beim Start statt Absturz (`Window_Loaded`); fehlender oder leerer Wert: Standarddatei | `DatabaseSettingsTests` (6 Fälle) |
| Datenbank mit altem, deutschem Schema | Migration übernimmt alle Daten | nicht automatisiert; von Hand geprüft ([Englische_Bezeichner.md](Englische_Bezeichner.md)) |
| Fehler der Datenbank | Fehlermeldung mit Ursache, die App läuft weiter | `try`/`catch` in jedem Fenster |
| Fehler, den kein Fenster abfängt | Meldung statt Absturz | `App.DispatcherUnhandledException` |

Die Regeln in den Services sind mit Unit Tests abgesichert. Was nur mit der echten
Datenbank oder im Fenster sichtbar wird, ist nicht automatisiert und wird von Hand geprüft.

## 2. Schichtenarchitektur (25 %)

- Schichten, Diagramm und Aufruftabelle: [K1_Schichtenarchitektur.md](K1_Schichtenarchitektur.md),
  aktueller Stand in [K3_Interfaces_Repository_DTOs.md](K3_Interfaces_Repository_DTOs.md).
- Begründete Entscheide mit Alternativen: [Architekturentscheide.md](Architekturentscheide.md)
  (A1-A10).
- Stand nach der LB1:
  - Jede Repository-Methode erzeugt einen kurzlebigen `AppDbContext` und gibt ihn mit
    `using` wieder frei (A6).
  - Die Services kennen die Repositories nur über Interfaces. Einzige Ausnahme: Der
    `StartupService` ruft beim Start `DbInitializer.Initialize()` direkt auf.
  - `App.xaml.cs` ist die einzige Stelle, die alle Schichten kennt (A3).

**Kontrolle (Suche im Code):**

| Suche | Treffer |
|-------|---------|
| `using SchulApp.DataAccess` im Ordner `UI/` (Fenster und `Controls/`) | nur `App.xaml.cs` (Startpunkt) |
| `new SubjectRepository`, `new DocumentRepository` | nur `App.xaml.cs` |
| `new DbInitializer` | nur `StartupService` |
| `AppDbContext` in `Services/` und `UI/` | keine |
| Entity-Klassen (`Subject`, `Document`) in den Fenstern | keine; die Fenster arbeiten mit DTOs |

## 3. ORM + Repository + DTOs (25 %)

- **EF Core:** `AppDbContext` mit Beziehung, Tabellennamen, Collation und Index
  ([K2_EFCore.md](K2_EFCore.md)). Drei Migrations; die zweite wurde von Hand so
  umgeschrieben, dass beim Umbenennen der Tabellen keine Daten verloren gehen, die
  dritte wandelt bestehende Fachnamen in Grossbuchstaben um und legt den eindeutigen
  Index an. **Geprüft von Hand:** Die App wurde auf einer Kopie der bestehenden Datenbank
  gestartet; alle Migrations liefen durch, die Daten blieben erhalten.
- **Repository:** `IRepository<T>`, `ISubjectRepository`, `IDocumentRepository`,
  generische Basisklasse `Repository<T>` ([K3](K3_Interfaces_Repository_DTOs.md)). Die
  Services kennen nur die Interfaces.
- **DTOs:** `SubjectDto`, `DocumentDto`, `SubjectStatisticsDto` und seit LB1
  `DocumentEditDto` für den Bearbeiten-Dialog. Keine Entity erreicht ein Fenster.

**Typische ORM-Fallen - vermieden:**

| Falle | Massnahme | Wo |
|-------|-----------|----------|
| N+1-Problem | `Include()` für Fristenliste, Fächerliste und "Alle Dokumente" | `GetOpenDueDates`, `GetAllWithDocuments`; in K2 gemessen ([K2_EFCore.md](K2_EFCore.md)) |
| Lazy Loading | nicht eingeschaltet (kein Proxies-Paket); verbundene Daten nur über `Include()` | `SchulApp.csproj`, Repositories |
| Unnötiges Change Tracking | `AsNoTracking()` bei allen lesenden Abfragen | Code in `Repository<T>`, `SubjectRepository`, `DocumentRepository` |
| Langlebiger Context | ein Context pro Methode, mit `using` | [Architekturentscheide.md](Architekturentscheide.md), A6 |
| Eigenheiten von SQLite (`NOCASE`, `upper()` und `LIKE` nur für A-Z, Platzhalter `%` `_`) | Fachnamen in C# normalisieren (`Subject.NormalizeName`) statt in SQL, Escape-Zeichen in `LIKE` | `Subject.NormalizeName`, `DocumentRepository.Search` |

## 4. Codequalität + Testing (25 %)

| Art | Testklassen | Tests |
|-----|-------------|-------|
| Unit Tests mit Fake-Repositories | `SubjectServiceTests` (18), `DocumentServiceTests` (23), `StatisticsServiceTests` (3), `StartupServiceTests` (4) | 48 |
| Unit Tests ohne Abhängigkeiten | `DocumentMapperTests` (14), `SubjectMapperTests` (4), `DisplayTextsTests` (3), `DatabaseSettingsTests` (6) | 27 |
| **Total** | | **75** |

Die Tests folgen dem AAA-Muster und dem Namensschema `Method_Scenario_ExpectedResult`.
Neben dem Normalfall prüfen sie Fehlerfälle und Grenzwerte (siehe Tabelle in Abschnitt 1).
Datenzugriff und Fenster sind nicht automatisiert getestet: Die Service-Tests verwenden
Fake-Repositories, die echte Datenbank und die Oberfläche werden von Hand geprüft.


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
   der eigentlich die Filterlogik des Fakes prüfte, prüft jetzt das Mapping.

Clean-Code-Review aus K4: [K4_CleanCode_UnitTesting.md](K4_CleanCode_UnitTesting.md).

## 5. Vertiefungen (freiwillig)

| Vertiefung | Wo beschrieben | Trägt bei zu Kriterium |
|------------|----------------|------------------------|
| Robuste Fehlerbehandlung: Bearbeiten mit Validierung, Grenzfälle, globale Fehlerbehandlung | Abschnitt 1 | Funktionalität |
| WPF-Vertiefung: Menu, ProgressBar, eigenes UserControl (wiederverwendet im Bearbeiten-Dialog) | [K0_KI_Protokoll.md](K0_KI_Protokoll.md), Abschnitte 5 und 6 | Funktionalität |
| Generische Repository-Basisklasse `Repository<T>` | [K3](K3_Interfaces_Repository_DTOs.md), "Vertiefung: Generische Basisklasse" | ORM + Repository + DTOs |
| `Include()` und N+1: gemessen (K2) | [K2](K2_EFCore.md), Abschnitt 3 oben | ORM + Repository + DTOs |
| Fake-Repositories für Service-Tests | [K4](K4_CleanCode_UnitTesting.md), "Vertiefung: Fake-Repositories" | Codequalität + Testing |

Am 03.12.2026 hat das Team die App auf das Verlangte reduziert: Context-Factory,
`IDbInitializer`, Integrationstests gegen SQLite, UI-Tests und die CI auf GitHub Actions
wurden wieder entfernt (siehe LB1-7 im Protokoll unten).

## 6. Reflexion & KI-Protokoll (LB1)

Fortsetzung des Protokolls aus K0-K4.

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| LB1-1 | Selbstcheck gegen das Kriterienraster (03.12.2026, Claude) | "wie würde unser produkt bewertet werden" - mit dem Kriterienraster als PDF und dem Link zum Repository. | Eine Einschätzung pro Kriterium (4 / 4 / 5 / 5 / 3, gewichtet 4.45 von 5) und eine Liste der Lücken: Platzhalter im KI-Protokoll, Update nur als "Abgabe umschalten", Vertiefungen keinem Kriterium zugeordnet, echte Repositories ungetestet, Fake verhält sich anders als SQLite. | Gut: Jede Lücke mit Datei und Zeile belegt. Grenze: Die KI konnte die WPF-App in ihrer Umgebung (Linux, kein Zugriff auf NuGet) weder bauen noch starten. Die Einschätzung beruhte nur auf dem Lesen des Codes, und "39 von 39 Tests grün" übernahm sie aus unserer Doku. | Eine Einschätzung ohne Build und ohne Testlauf ist eine Vermutung. Deshalb kam im nächsten Schritt die CI dazu. |
| LB1-2 | Überarbeitung nach dem Raster (03.12.2026, Claude) | "kannst du das alles korrigieren, so dass wir alle Punkte bekommen" | Branch `feature/lb1-feedback`: CI auf Windows, Context-Factory und `IDbInitializer`, Bearbeiten von Fach und Dokument, strengere Validierung, 70 neue Tests (von 39 auf 109), diese Übersicht und die Architekturentscheide. | Geprüft wurde nicht durch Lesen, sondern durch die CI: zuerst der unveränderte Stand (39 von 39 grün), dann jeder Push. Die Platzhalter im Protokoll hat die KI nicht mit erfundenen Prompts gefüllt, sondern vermerkt, dass die Prompts nicht protokolliert wurden. Die KI konnte die Screenshots aus der CI nicht herunterladen. Ob Buttons und Spalten sichtbar sind, prüfen deshalb die UI-Tests per Code. | Eine KI kann Tests schreiben, die sie selbst nicht ausführen kann. Erst ein Lauf auf der echten Plattform (Windows, WPF, SQLite) zeigt, ob sie stimmen. |
| LB1-3 | Fehler aus früheren KI-Schritten, beim Review gefunden | Teil von LB1-1. | Vier Befunde, in der Tabelle unten mit "Review für die LB1" markiert. | Alle korrigiert und mit Tests abgesichert. | Ein grüner Test mit Fake beweist nur, was der Fake nachbildet - nicht, was die Datenbank tut. |
| LB1-4 | Abgleich vor der Abgabe (03./04.12.2026, Claude Code) | "Was fehlt jetzt noch spezifisch in unserem Projekt?" - mit dem ILIAS-Export der Unterlagen. Danach: "können wir mal starten das auszubessern". | Befund für `main`: Bearbeiten fehlt (CRUD unvollständig), Platzhalter im KI-Protokoll, keine gebündelten Architekturentscheide. Die KI stellte fest, dass der Branch `feature/lb1-feedback` das meiste davon enthält, aber ohne Merge geschlossen war, und brachte ihn über `feature/lb1-abgabe` auf den aktuellen Stand. | Gut: Die KI las `Versionierung.txt` und bemerkte, dass die Vertiefungen seit dem 20.11.2026 freiwillig sind - ihre erste Einschätzung beruhte noch auf dem alten Raster. Grenze: Auf dem Linux-Laptop liess sich die WPF-App weder bauen noch starten, geprüft wurde wieder nur über die CI auf Windows. Die Prompts vom 18.09.2026 konnte auch das Teammitglied, das sie geschrieben hatte, nicht mehr nennen; sie bleiben als "nicht protokolliert" vermerkt. | Ein geschlossener Pull Request ist nicht gemergt: Was nicht auf `main` liegt, sieht bei der Bewertung niemand. Und Prompts muss man am selben Tag notieren. |
| LB1-5 | Vorbereitung auf die Präsentation LB2 (03.12.2026, Claude Code, zeitlich vor LB1-4) | "Oke siehst du mein Github Repo [...] ich muss mich nun vorbereiten" - mit den Guidelines des Dozenten zur Präsentation und dem Link zum Repository. | Eine Lerntabelle pro Thema (Schichten, Verdrahtung, Repository, DTO, EF Core, Migration, N+1, Validierung, Tests): jeweils Datei und Methode, Entscheid mit Alternative und ein "Was wenn". Dazu der Ablauf bei leerer Datenbank von `Window_Loaded` bis `StatisticsService.Calculate` und ein Vorschlag für die Aufteilung der 5 Minuten Demo. | Gut: Die KI gab keine Musterantworten zum Auswendiglernen, sondern verwies auf Stellen im eigenen Code. Sie bemerkte dabei, dass `main` und der Branch `feature/lb1-feedback` zwei verschiedene Stände waren, und baute die Tabelle auf `main` auf. Korrigiert: Die Tabelle beschrieb danach den alten Stand; nach dem Merge von #14 stimmen zwei Zeilen nicht mehr (Context aus der Factory, `IDbInitializer`). | Erklären können wir nur, was wir im Code selbst nachgeschlagen haben. Eine Lernhilfe der KI veraltet mit dem nächsten Merge. |
| LB1-6 | Fachnamen vereinfachen (03.12.2026, Claude Code) | "ich sehe wir haben es viel zu kompliziert gebaut mache ein .ToUpperCase ausdem und das es 1 fach nur 1mal geben kann [...] das macht das ganze auch komplezer zum querien" | `Subject.NormalizeName` (Trim + `ToUpperInvariant`), `NameExists` als Gleichheitsvergleich in der Datenbank, eindeutiger Index, Migration `UniqueUppercaseSubjectName` für bestehende Daten, vier neue Tests (113). | Der Anstoss kam vom Team: Die KI hatte in LB1-2 den Vergleich im Speicher gebaut, der funktionierte, aber die Daten uneinheitlich liess. Die KI stellte richtig, dass "Mathe" neben "mathe" schon vorher nicht möglich war, und wies darauf hin, dass `upper()` in SQLite keine Umlaute kennt - die Migration ersetzt sie deshalb einzeln. Die Migration wurde von Hand geschrieben (kein `dotnet ef` installiert) und gegen SQLite getestet. | Daten beim Speichern in eine einzige Form bringen ist einfacher, als bei jedem Vergleich alle Formen zu berücksichtigen. |
| LB1-7 | Auf das Verlangte reduzieren (03.12.2026, Claude Code) | "ist der ganze code doch viel zu complex aufgebaut [...] wie ich es von den anforderungen vestehe ist eine einfach crud app verlangt" und danach: "nimme alles weg was nicht erwartet wird von uns" | Die KI trennte zuerst Pflicht (drei Schichten, Repository mit Interfaces, DTOs, Unit Tests) von freiwilligen Vertiefungen. Entfernt wurden `AppDbContextFactory`, `IDbInitializer`, die Integrationstests samt `QueryCounter`, die UI-Tests und der CI-Workflow. Die Repositories erzeugen den Context wieder mit `new AppDbContext()`. 75 Unit Tests bleiben. | Die KI riet vom Rückbau am Abend vor der Abgabe ab und nannte den Preis: Datenbanklogik (Suche, Migrations, eindeutiger Index) ist nicht mehr automatisch getestet, und die Vertiefungen können kein Kriterium mehr anheben. Das Team entschied sich trotzdem für die einfachere Lösung. Geprüft: Build ohne Warnungen, 75 von 75 Tests grün, App auf einer Kopie der Datenbank gestartet. | Wer der KI blind das Ja gibt, steht am Ende mit einem viel zu komplexen Produkt da. Dafür muss jetzt von Hand geprüft werden, was vorher ein Test abdeckte. |

### Fehler in KI-gestützten Schritten und ihre Korrektur

| Wo | Was falsch war | Wie erkannt | Korrektur |
|----|----------------|-------------|-----------|
| Titelsuche (K2) | `LIKE` ignoriert in SQLite die Schreibweise nur für A-Z: "PRÜF" fand "Prüfung" nicht. | Die KI fand es selbst beim Durchklicken (K2-5). | Vergleich zusätzlich mit klein- und grossgeschriebenem Suchtext. |
| Migration `RenameSchemaToEnglish` | Das Werkzeug von EF Core erzeugte im KI-gestützten Umbau beim Umbenennen der Tabellen "löschen und neu anlegen" - alle Daten wären verloren gegangen. | Lesen der generierten Migration vor dem Commit. | Von Hand auf "Daten kopieren" umgeschrieben. |
| Fake-Repository (K4) | Der Fake verglich Fachnamen mit `OrdinalIgnoreCase`, das echte Repository verliess sich auf SQLite `NOCASE` (nur A-Z). Die Tests waren grün, die App liess aber "FRANZÖSISCH" neben "Französisch" zu. | Review für die LB1. | Zuerst: `NameExists` vergleicht im Speicher. Seit dem 03.12.2026 einfacher: Fachnamen werden gross gespeichert, Gleichheitsvergleich in der Datenbank, eindeutiger Index. |
| Titelsuche (K2) | `%` und `_` im Suchtext wirkten als Platzhalter: "50%" fand auch "500". | Review für die LB1. | Escape-Zeichen in `LIKE`. |
| `IRepository.Update` (K3) | Die Methode war implementiert, aber nirgends aufgerufen. Fach und Dokument liessen sich nicht bearbeiten, obwohl das Interface es vorsah. | Review gegen das Kriterium "alle CRUD-Operationen". | Bearbeiten in Service und UI, Unit Tests für die Service-Regeln. |
| Umfang der LB1-Überarbeitung (LB1-2) | Auf "so dass wir alle Punkte bekommen" baute die KI viel mehr als verlangt: Context-Factory, `IDbInitializer`, Integrations- und UI-Tests, CI. Wir übernahmen es, ohne jede Änderung durchzugehen. | Wir haben den Umfang hinterfragt und nachgefragt, was wirklich verlangt ist. | Auf das Verlangte reduziert (LB1-7). |
| Test `GetOpenDueDates_…` (K4) | Der Test prüfte die Filterlogik, die im Fake nachgebaut war - nicht den Code der App. | Review für die LB1. | Test prüft jetzt das Mapping. |

### Gesamtreflexion zum KI-Einsatz

**Wobei die KI geholfen hat:** Grosse, gleichförmige Änderungen (Umstellung auf englische
Bezeichner, Mapper-Klassen, Testgerüste) gingen schnell und konsistent. Die KI hat vor
neuer Arbeit jeweils zuerst den Ist-Stand gegen die Unterlagen abgeglichen. Und sie hat
Begründungen und Kontrollen gleich mitdokumentiert.

**Wo ihre Grenzen lagen:**

- Sie kennt die Eigenheiten der Laufzeitumgebung nicht sicher: Drei der Fehler oben
  sind SQLite-Eigenheiten (`LIKE`, `NOCASE`, Platzhalter), die im C#-Code korrekt
  aussehen.
- Sie schreibt Tests, die zu ihrem eigenen Code passen. Wenn sie Fake und Test gleichzeitig
  erzeugt, prüft der Test die Annahmen der KI und nicht das echte Verhalten.
- Sie kann nicht wissen, was nicht im Repository steht. Die Prompts vom 18.09.2026 kann sie
  nicht nachliefern, und sie darf sie auch nicht erfinden.
- Sie konnte die App in ihrer eigenen Umgebung nicht starten.
- Sie baut eher zu viel als zu wenig. Wer ihr blind das Ja gibt, steht am Ende mit einem
  viel zu komplexen Produkt da. Bei uns waren das Factory, Integrations- und UI-Tests und
  CI, die niemand verlangt hatte.

**Wie wir KI-Ergebnisse prüfen:**

- Jeden Vorschlag hinterfragen und die Änderungen durchgehen, bevor wir sie übernehmen.
- Generierte Migrations lesen, bevor sie ins Repository kommen.
- Service-Logik mit Fakes testen; Datenbanklogik in der laufenden App von Hand prüfen.
- Vor jedem Merge lokal `dotnet build` und `dotnet test`.
