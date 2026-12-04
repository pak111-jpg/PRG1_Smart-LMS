# K0 - KI-gestützte App-Erstellung: KI-Protokoll

> Hinweis: Der Starter-Prompt in Abschnitt 2 steht so da, wie er für K0 formuliert war
> (deutsch). Der Code verwendet heute englische Bezeichner.

Dieses Dokument deckt K0 (B1-B5) ab.

> Hinweis zum Stand: Der ursprüngliche K0-Code (Code-Behind + ADO.NET mit
> `Microsoft.Data.Sqlite`) wurde in K1 in Schichten aufgeteilt und in K2 auf
> EF Core umgestellt. Der K0-Stand ist in der Git-Historie nachvollziehbar
> (erster Upload und die Commits vor `feature/k1-schichten`).

## 1. App-Idee (B1)

**SchulApp - Dokumente und Fristen:** Schulunterlagen pro Fach ablegen und
Abgabefristen im Blick behalten.

| Punkt            | Umsetzung                                                                 |
|------------------|---------------------------------------------------------------------------|
| Entität 1        | Fach - heute Klasse `Subject` (Id, Name, Teacher, CreatedAt)              |
| Entität 2        | Dokument - heute Klasse `Document` (Id, Title, Type, FilePath, DueDate, IsSubmitted, SubjectId) |
| 1:N-Beziehung    | Ein Fach hat mehrere Dokumente; Fremdschlüssel `SubjectId` in `Document`  |
| Kernprozess      | Dokument als abgegeben markieren (und zurücknehmen)                       |
| Sichtbarer Effekt| Haken, grüne Zeile, Status-Text; das Dokument fällt aus "Offene Fristen"; überfällige Dokumente werden rot markiert und oben gezählt |
| Nutzwert         | Übersicht über alle offenen Abgaben über alle Fächer, sortiert nach Datum |

## 2. Angepasster Starter-Prompt (B1)

Ausgangspunkt war der Kern-Prompt aus den K0-Unterlagen (Abschnitt 3.1). Wir haben ihn
unverändert übernommen und nur die Stellen in eckigen Klammern auf unsere App angepasst.
Die ausgefüllte Fassung haben wir damals nicht gespeichert; der folgende Text ist die
Vorlage mit unseren Angaben, rekonstruiert aus dem ersten Commit (`a2d888d`): Tabellen,
Spalten und Workflow entsprechen dem, was dort in `DbInitializer.cs` steht.

```text
Erstelle eine WPF Desktop-Applikation in C# mit .NET 10 mit folgenden Anforderungen:

App-Idee: Eine Schul-App, in der ich pro Fach Dokumente (Aufträge, Prüfungen,
Notizen, Skripte, Projekte) ablege und Abgabefristen überwache.

Technische Rahmenbedingungen (PFLICHT - NICHT ändern!):
- WPF mit Code-Behind (KEIN MVVM, kein INotifyPropertyChanged, kein ViewModel!)
- SQLite mit Microsoft.Data.Sqlite (KEIN Entity Framework, KEIN ORM!)
- Nur direkte SQL-Abfragen: SqliteConnection, SqliteCommand, SqliteDataReader
- Ziel-Framework: .NET 10

Datenmodell (1:N-Beziehung):
- Entität 1: Fach (Id INTEGER PK, Name TEXT, Lehrperson TEXT, Erstellt TEXT)
- Entität 2: Dokument (Id INTEGER PK, Titel TEXT, Typ TEXT, Dateipfad TEXT,
  Frist TEXT, Abgegeben INTEGER, FachId INTEGER FK)

Prozess / Workflow:
- Ein Dokument als abgegeben markieren; Status in der DB aktualisieren und in der
  UI sichtbar machen (Haken und Zeilenfarbe). Offene Dokumente mit Frist
  erscheinen in einer Fristenübersicht, überfällige werden rot hervorgehoben.

Mindestfunktionen:
1. DbInitializer.cs mit CREATE TABLE IF NOT EXISTS für beide Tabellen (inkl. FK)
2. Fächer anzeigen (ListBox)
3. Fach hinzufügen (Textfeld + Button + INSERT) und löschen (DELETE)
4. Dokumente anzeigen (DataGrid), gefiltert nach gewähltem Fach
5. Dokument hinzufügen und als abgegeben markieren

Struktur:
- Alle DB-Zugriffe in Repository-Klassen (FachRepository.cs, DokumentRepository.cs)
- Im Code-Behind nur UI-Logik und Aufrufe der Repository-Methoden
- Verbindungszeichenfolge: "Data Source=app.db"
```

## 3. KI-Protokoll (B1, B5)

Pro Eintrag: Kernfrage, was die KI geliefert hat, was gut war bzw. korrigiert
werden musste, was wir gelernt haben.

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| 1  | Starter-Prompt (K0, August 2026) | Der Kern-Prompt aus den K0-Unterlagen (Abschnitt 3.1), eckige Klammern auf unsere App angepasst - siehe Abschnitt 2. Verwendet wurde Claude. | Die erste lauffähige Version, hochgeladen am 21.08.2026 in einem Commit (`a2d888d`): `MainWindow.xaml(.cs)`, `DbInitializer.cs`, die Datenklassen `Fach` und `Dokument` und je eine Repository-Klasse mit SQL. | Ob am ersten Ergebnis der KI etwas korrigiert werden musste, wurde im August nicht festgehalten. Sichtbar ist im ersten Commit nur das Resultat: Die Vorgaben aus dem Prompt (Code-Behind, kein ORM, parametrisierte SQL-Abfragen) sind eingehalten. | Ohne Protokoll lässt sich später nicht mehr belegen, was die KI geliefert und was wir geändert haben. Seither führen wir das Protokoll laufend mit. |
| 2  | K0 abschliessen (Claude Code) | "Arbeite nach den K-Punkten, stelle unser Projekt anhand der Unterlagen fertig, fange bei K0 an." | Abgleich des Projekts mit K0: Basis B2-B4 war erfüllt; offen war das KI-Protokoll. | Gut: Die KI hat zuerst den Ist-Stand geprüft statt neu zu generieren. Korrigiert: Wir hatten vergessen, vorher einen Branch anzulegen, und haben ihn nachträglich erstellt. | Zuerst abgleichen, was schon erfüllt ist. Und: Branch anlegen, bevor die Arbeit beginnt. |
| 3  | Komplexität hinterfragen (03.12.2026, Claude Code, nachgetragen aus der LB1) | "ist der ganze code doch viel zu complex aufgebaut, wir könnten das doch viel einfacher mache [...] ist eine einfach crud app verlangt von uns oder?" und danach: "nimme alles weg was nicht erwartet wird von uns" | Eine Aufstellung, was Pflicht ist (drei Schichten, Repository mit Interfaces, DTOs, Unit Tests) und was darüber hinausging. Danach der Rückbau: Context-Factory, `IDbInitializer`, Integrationstests, UI-Tests und CI entfernt, Fachnamen einheitlich gross gespeichert, die Fenster in den Ordner `UI/` verschoben. | Nicht gut: Die KI hatte in der LB1-Überarbeitung auf den Auftrag "so dass wir alle Punkte bekommen" deutlich mehr gebaut, als verlangt war, und wir hatten es übernommen, ohne jede Änderung durchzugehen. Selbst korrigiert: Wir haben den Umfang hinterfragt, die Änderungen Schritt für Schritt durchgesehen und entschieden, was bleibt. Gut: Auf Nachfrage hat die KI Pflicht und Zusatz sauber getrennt und auch gesagt, was der Rückbau kostet (weniger automatische Tests). | Wer der KI blind das Ja gibt, steht am Ende mit einem viel zu komplexen Produkt da. Es lohnt sich, jeden Vorschlag zu hinterfragen und die Änderungen durchzugehen, bevor man sie übernimmt. |
| 4  | Migrations neu aufsetzen (03.12.2026, Claude Code) | "lösche alle migrationen wir wollen mit einer leeren db anfangen" | Alle bisherigen Migrations gelöscht und durch eine einzige ersetzt (`InitialCreate`); sie legt die Tabellen `Subject` und `Document` mit Fremdschlüssel und Indizes an. Hinweis in der Doku, dass eine `schulapp.db` aus einem älteren Stand gelöscht werden muss. | Korrigiert: Die KI hatte in die Doku geschrieben, etwas sei von Hand geprüft worden, das nicht geprüft war, und ein falsches Datum verwendet. Beides wurde berichtigt, die Migration bekam das richtige Datum im Namen. | Was die KI in die Doku schreibt, muss man gegenlesen: Sie hatte etwas als geprüft beschrieben, das nicht geprüft war. |
| 5  | Vertiefungen entfernen (04.12.2026, Claude Code) | "nimm alle vertiefungen raus, raus aus der doku und raus aus dem code" | Die freiwilligen Vertiefungen aus K0-Z, K2, K3 und K4 aus Code und Doku entfernt; die Basis-Aufgaben bleiben erfüllt. Die Tests, die nur mit den entfernten Teilen liefen, fielen weg (40 Tests statt 83). | Nicht gut: Nach dem Auftrag aus Eintrag 3 ("nimme alles weg was nicht erwartet wird von uns") hatte die KI die Vertiefungen im Code gelassen. Wir mussten es ein zweites Mal und ausdrücklich sagen. Gut: Danach wurden Code und Doku zusammen angepasst, und die App wurde nach dem Umbau gestartet und geprüft. | Die KI setzt einen Auftrag nicht immer vollständig um. Nach jedem Schritt prüfen, ob wirklich alles gemacht ist, was man gesagt hat. |
| 6  | Gezielt auf das Kriterienraster ausrichten (04.12.2026, Claude) | Kriterienraster und Modulleitfaden hochgeladen, die KI bewertete den Stand. Danach: "ES MUSS EINE 6 sein". | Zuerst eine Einschätzung pro Kriterium (4 / 4 / 4 / 4 / 5) mit den Lücken zur 5: Das README beschrieb zwei Buttons, die der Commit `dab7470` entfernt hatte. Die Services luden ganze Tabellen und filterten im Speicher, und die beiden Repositories enthielten denselben Code doppelt. Der Kernprozess "Abgeben" hatte keinen Test, und für den Stand nach `dab7470` gab es keinen Nachweis, dass er baut. Danach: generische Basisklasse `Repository<T>` mit `Find` (die Datenbank filtert), `IDbInitializer`, ein Fake-Repository mit 38 zusätzlichen Tests (von 40 auf 78), darunter zwei, die N+1 ausschliessen, und die CI als Vertiefung V-C. | Gut: Geprüft wurde durch die CI auf Windows, nicht durch Behaupten - Build, alle Tests grün, veröffentlichte App gestartet. Korrigiert: Der erste App-Start-Test der KI prüfte nur, ob die Datei `schulapp.db` entsteht. Sie war 4096 Bytes gross, was auch eine leere Datenbank sein könnte (SQLite schreibt im WAL-Modus zuerst in eine Nebendatei). Die KI hat den Nachweis darauf verschärft: Die CI liest jetzt über UI Automation die Statuszeile "Bereit." und die Beispiel-Fächer aus dem Fenster. | 4 Punkte sind das Soll. Für eine 5 verlangt das Raster pro Kriterium etwas Bestimmtes, z. B. "ORM-Fallen nachweisbar vermieden" oder "Fehlerfälle getestet". Genau das gezielt ergänzen ist etwas anderes als pauschal mehr Umfang (Eintrag 3). Und: Ein Test, der nur prüft, ob eine Datei existiert, beweist wenig. |

**Selbstbewertung (B5):** Was hat die KI gut gemacht, wo mussten wir korrigieren?

Gut war die KI dort, wo sie bestehenden Code als Ausgangspunkt hatte: Sie hat zuerst
abgeglichen, was erfüllt ist, und die Vorgaben der Unterlagen eingehalten (kein MVVM,
kein ORM in K0). Korrigieren mussten wir vor allem den Ablauf, nicht den Code: Der Branch
fehlte zu Beginn. Für die ursprüngliche K0-Entwicklung im August können wir die
Korrekturen nicht mehr belegen, weil wir damals kein Protokoll geführt haben.

Nicht gut war die KI beim Umfang: Sie baut eher zu viel als zu wenig. Wenn man ihr blind
das Ja gibt, steht man am Ende mit einem viel zu komplexen Produkt da. Bei der LB1 hatten
wir eine Context-Factory, Integrations- und UI-Tests und eine CI im Projekt, die niemand
verlangt hatte. Das haben wir
selber gebessert: Wir sind die Änderungen durchgegangen, haben nachgefragt, was wirklich
verlangt ist, und den Rest wieder entfernt (Eintrag 3). Dieses Hinterfragen lohnt sich.

Danach haben wir am Kriterienraster geprüft, was für eine 5 pro Kriterium konkret verlangt
ist, und nur das ergänzt (Eintrag 6). Dazu gehören ein Filter in der Datenbank statt ganzer
Tabellen, Tests für den Kernprozess und die Grenzfälle sowie ein Nachweis, dass jeder Stand
baut und startet. Der Unterschied zum Rückbau: Jede Ergänzung lässt sich einem Satz im
Raster zuordnen.
