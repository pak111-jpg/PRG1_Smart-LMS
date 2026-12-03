# K0 - KI-gestützte App-Erstellung: KI-Protokoll

> Hinweis: Die Abschnitte 4 bis 6 verwenden die heutigen, englischen Bezeichner. Der
> Starter-Prompt in Abschnitt 2 steht so da, wie er für K0 formuliert war (deutsch). Die
> Zuordnung steht in [Englische_Bezeichner.md](Englische_Bezeichner.md).

Dieses Dokument deckt K0 (B1-B5) und die Zusatzeinheit K0-Z (A1-A3) ab.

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
| 1  | Starter-Prompt (K0, August 2026) | Der Kern-Prompt aus den K0-Unterlagen (Abschnitt 3.1), eckige Klammern auf unsere App angepasst - siehe Abschnitt 2. Verwendet wurde Claude. | Die erste lauffähige Version, hochgeladen am 21.08.2026 in einem Commit (`a2d888d`): `MainWindow.xaml(.cs)`, `DbInitializer.cs`, die Datenklassen `Fach` und `Dokument` und je eine Repository-Klasse mit SQL. | Ob am ersten Ergebnis der KI etwas korrigiert werden musste, wurde im August nicht festgehalten. Sichtbar ist im ersten Commit nur das Resultat: Die Vorgaben aus dem Prompt (Code-Behind, kein ORM, parametrisierte SQL-Abfragen) sind eingehalten. | Ohne Protokoll lässt sich später nicht mehr belegen, was die KI geliefert und was wir geändert haben. Seit K0-Z führen wir das Protokoll deshalb laufend mit. |
| 2  | K0 abschliessen, K0-Z umsetzen (Claude Code) | "Arbeite nach den K-Punkten, stelle unser Projekt anhand der Unterlagen fertig, fange bei K0 an." | Abgleich des Projekts mit K0/K0-Z: Basis B2-B4 war erfüllt; offen waren KI-Protokoll und K0-Z. Vorschlag: ProgressBar + Menu (A2), Eingabemaske als UserControl (A3). | Gut: Die KI hat zuerst den Ist-Stand geprüft statt neu zu generieren. Korrigiert: Wir hatten vergessen, vorher einen Branch anzulegen, und haben ihn nachträglich erstellt. | Zuerst abgleichen, was schon erfüllt ist. Und: Branch anlegen, bevor die Arbeit beginnt. |
| 3  | ProgressBar + Menu (A2) | Teil von Nr. 2: zwei weitere Steuerelemente, die zum Workflow passen und echte Daten verwenden. | `ProgressBar` "Abgabe-Fortschritt" im Dokumente-Kopf (abgegeben / alle Dokumente des Fachs) und `Menu` (Datei, Fach, Dokument, Hilfe) mit Click-Handlern im Code-Behind. | Gut: Beide Steuerelemente hängen an echten Daten bzw. Aktionen. Korrigiert werden musste nichts. | Eine `ProgressBar` braucht nur `Maximum` und `Value`; sie wird nach jeder Änderung zusammen mit der Dokumentenliste neu gesetzt. |
| 4  | UserControl (A3) | Teil von Nr. 2: Eingabemaske von Entität 2 in ein UserControl umbauen. | Das UserControl für die Eingabemaske (heute `UI/Controls/DocumentInput.xaml(.cs)`); Styles von `Window.Resources` nach `App.xaml` verschoben, weil ein UserControl die Ressourcen des Fensters beim Laden nicht findet. | Gut: Die KI hat begründet, weshalb die Styles nach `App.xaml` mussten. Später korrigiert: In K4 wurden die abgekürzten Namen (`DokEingabe`, `TxtDokTitel`) ausgeschrieben. | Ein UserControl gibt seine Eingaben über Eigenschaften und ein eigenes Ereignis nach aussen; das Fenster greift nicht auf dessen Textfelder zu. |
| 5  | Komplexität hinterfragen (03.12.2026, Claude Code, nachgetragen aus der LB1) | "ist der ganze code doch viel zu complex aufgebaut, wir könnten das doch viel einfacher mache [...] ist eine einfach crud app verlangt von uns oder?" und danach: "nimme alles weg was nicht erwartet wird von uns" | Eine Aufstellung, was Pflicht ist (drei Schichten, Repository mit Interfaces, DTOs, Unit Tests) und was darüber hinausging. Danach der Rückbau: Context-Factory, `IDbInitializer`, Integrationstests, UI-Tests und CI entfernt, Fachnamen einheitlich gross gespeichert, die Fenster in den Ordner `UI/` verschoben. | Nicht gut: Die KI hatte in der LB1-Überarbeitung auf den Auftrag "so dass wir alle Punkte bekommen" deutlich mehr gebaut, als verlangt war, und wir hatten es übernommen, ohne jede Änderung durchzugehen. Selbst korrigiert: Wir haben den Umfang hinterfragt, die Änderungen Schritt für Schritt durchgesehen und entschieden, was bleibt. Gut: Auf Nachfrage hat die KI Pflicht und Zusatz sauber getrennt und auch gesagt, was der Rückbau kostet (weniger automatische Tests). | Wer der KI blind das Ja gibt, steht am Ende mit einem viel zu komplexen Produkt da. Es lohnt sich, jeden Vorschlag zu hinterfragen und die Änderungen durchzugehen, bevor man sie übernimmt. |

**Selbstbewertung (B5):** Was hat die KI gut gemacht, wo mussten wir korrigieren?

Gut war die KI dort, wo sie bestehenden Code als Ausgangspunkt hatte: Sie hat zuerst
abgeglichen, was erfüllt ist, und die Vorgaben der Unterlagen eingehalten (kein MVVM,
kein ORM in K0). Korrigieren mussten wir vor allem den Ablauf, nicht den Code: Der Branch
fehlte zu Beginn. Einmal hat die KI einen eigenen Fehler im Test gefunden (Suche mit
Umlauten in K2). Für die ursprüngliche K0-Entwicklung im August können wir die
Korrekturen nicht mehr belegen, weil wir damals kein Protokoll geführt haben.

Nicht gut war die KI beim Umfang: Sie baut eher zu viel als zu wenig. Wenn man ihr blind
das Ja gibt, steht man am Ende mit einem viel zu komplexen Produkt da. Bei der LB1 hatten
wir eine Context-Factory, Integrations- und UI-Tests und eine CI im Projekt, die niemand
verlangt hatte. Das haben wir
selber gebessert: Wir sind die Änderungen durchgegangen, haben nachgefragt, was wirklich
verlangt ist, und den Rest wieder entfernt (Eintrag 5). Dieses Hinterfragen lohnt sich.

## 4. K0-Z A1 - Analyse der eigenen App

**Layoutelemente (Panels) in `MainWindow.xaml`:**

- `Grid` - Grundraster des Fensters (Zeilen: Kopf, Inhalt, Statuszeile) und die
  drei Spalten Fächer / Dokumente / Fristen.
- `StackPanel` - stapelt z.B. Menü und Kopfleiste oder Feldtitel und Textfeld.
- `Border` - die weissen "Karten" mit runden Ecken und Schatten (Style `Card`).
- `ScrollViewer` - macht die Fristenliste scrollbar.

**Steuerelemente:** `ListBox` (`LstSubjects`), `DataGrid` (`GrdDocuments`),
`TextBox` (`TxtNewSubject`), `Button` (`BtnAddSubject`), `ProgressBar`
(`PrgSubmission`), `Menu`; im UserControl `DocumentInput` zusätzlich `ComboBox`
(`CmbType`) und `DatePicker` (`DpDueDate`).

**Zwei Ereignisse und ihre Registrierung:**

| Ereignis | Registrierung | Handler |
|----------|---------------|---------|
| Klick auf "Fach anlegen" | XAML-Attribut `Click="BtnAddSubject_Click"` | `BtnAddSubject_Click` in `MainWindow.xaml.cs` |
| Auswahl in der Fächerliste | XAML-Attribut `SelectionChanged="LstSubjects_SelectionChanged"` | `LstSubjects_SelectionChanged` lädt die Dokumente des gewählten Fachs |

Alle Handler sind im XAML registriert, keiner per `+=` im Code. Eine Ausnahme
in die andere Richtung ist das eigene Ereignis `SubmitRequested` des UserControls (bis
LB1 `AddRequested`): Es wird im Control mit `SubmitRequested?.Invoke(...)` ausgelöst und
im Hauptfenster wieder per XAML-Attribut (`SubmitRequested="InputForm_SubmitRequested"`)
abonniert.

**Was passiert beim Start des Fensters?**
`App.xaml.cs` erzeugt in `OnStartup` die Repositories und Services, übergibt sie dem
Konstruktor von `MainWindow` und ruft `Show()` auf. (In K0 öffnete `App.xaml` das Fenster
noch über `StartupUri`; das ist seit K3 entfallen.) Der Konstruktor ruft
`InitializeComponent()` auf; damit wird das XAML geladen und alle Steuerelemente mit
`x:Name` stehen als Felder zur Verfügung. Unser eigener Code läuft danach im
`Loaded`-Ereignis (`Window_Loaded`): Datenbank vorbereiten
(`StartupService.Initialize()`), Dokumenttypen in die Eingabemaske füllen, Datum setzen,
dann `LoadSubjects()` und `LoadDueDates()`. Weil `LoadSubjects()` das erste Fach
auswählt, löst das `SelectionChanged` aus und die Dokumente werden ebenfalls geladen.

**Zugriff über `x:Name`:**
In `LoadSubjects()` wird `LstSubjects.ItemsSource = subjects;` gesetzt - die
ListBox zeigt damit die frisch geladenen Fächer an. Direkt danach wird über
`TxtSubjectCount.Text` der Zähler ("3 Fächer") und über
`TxtNoSubjects.Visibility` der Leer-Hinweis ein- oder ausgeblendet.

**Erkenntnisse (5-8 Sätze): Was war neu, was war bekannt?**

Bekannt waren uns die Steuerelemente selbst und dass ein Button über `Click` eine Methode
im Code-Behind aufruft. Neu war, wie viel im XAML ohne eigenen Code passiert: Die Farbe
einer Zeile setzt ein `DataTrigger`, und der Text eines Buttons wechselt über einen
Style-Trigger zwischen "Abgeben" und "Zurücknehmen". Neu war auch, woher ein Handler in
einer Tabellenzeile weiss, welches Dokument gemeint ist: über den `DataContext` des
angeklickten Buttons. Das Fenster ändert nie einzelne Zeilen, sondern lädt nach jeder
Aktion die Listen neu (`LoadSubjects`, `LoadDueDates`). Schliesslich hat uns überrascht,
dass ein UserControl die Styles des Fensters nicht findet und sie deshalb in `App.xaml`
liegen müssen.

## 5. K0-Z A2 - Weitere Steuerelemente

| Steuerelement | Wo | Daten / Aktion |
|---------------|----|----------------|
| `ComboBox` (`CmbType`) | Eingabemaske Dokument | Typ des Dokuments, wird in der DB gespeichert |
| `DatePicker` (`DpDueDate`) | Eingabemaske Dokument | Abgabefrist, wird in der DB gespeichert |
| `ProgressBar` (`PrgSubmission`) | Kopf der Dokumente-Karte | Anteil abgegebener Dokumente des gewählten Fachs; reagiert sofort auf "Abgeben" / "Zurücknehmen", Hinzufügen und Löschen |
| `Menu` | oberster Fensterrand | Datei (Aktualisieren, Beenden), Fach (Neu, Löschen), Dokument (Neu, Alle Dokumente), Auswertung, Hilfe (Über) |

Test: Fach wählen, ein Dokument abgeben -> Balken wächst und der Tooltip zeigt
"x von y abgegeben"; bei einem Fach ohne Dokumente ist der Balken ausgeblendet.

## 6. K0-Z A3 - Eigenes UserControl

Die Eingabemaske für Dokumente (Titel, Typ, Frist, Dateipfad, Buttons) liegt
in `UI/Controls/DocumentInput.xaml` und wird im Hauptfenster so eingebunden:

```xml
<controls:DocumentInput x:Name="InputForm" Grid.Row="2" Margin="0,14,0,0"
                        SubmitRequested="InputForm_SubmitRequested"/>
```

Seit der Überarbeitung für die LB1 verwendet auch der Dialog "Dokument bearbeiten"
(`EditDocumentWindow`) dasselbe UserControl; dort heisst der Button "Speichern". Deshalb
wurden das Ereignis von `AddRequested` in `SubmitRequested` und die Eigenschaft
`IsAddEnabled` in `IsSubmitEnabled` umbenannt.

Was sich durch die Umstellung geändert hat:

- **Klassendeklaration:** `public partial class DocumentInput : UserControl`
  (statt `: Window`), im Namespace `SchulApp.Controls`.
- **XAML-Wurzelelement:** `<UserControl x:Class="SchulApp.Controls.DocumentInput" ...>`
  statt `<Window ...>`.
- **Title-Attribut:** entfällt, ebenso `Height`/`Width`/`WindowStartupLocation` -
  ein UserControl hat keinen Fensterrahmen.
- **Einbindung:** Im Hauptfenster braucht es den Namespace
  `xmlns:controls="clr-namespace:SchulApp.Controls"`.
- **Kommunikation:** Das Fenster greift nicht direkt auf die Textfelder des Controls
  zu, sondern auf Eigenschaften (`DocumentTitle`, `DocumentType`, `FilePath`,
  `DueDate`, `IsSubmitEnabled`, `SubmitText`), Methoden (`SetTypes()`, `ShowValues()`,
  `Clear()`, `FocusTitle()`) und das Ereignis `SubmitRequested`. Gespeichert wird im
  Fenster über `DocumentService` - das UserControl enthält nur UI-Logik.
- **Styles:** von `Window.Resources` nach `Application.Resources` (`App.xaml`)
  verschoben, damit Fenster und UserControl dieselben Styles verwenden.
