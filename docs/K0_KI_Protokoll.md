# K0 - KI-gestützte App-Erstellung: KI-Protokoll

Deckt K0 (B1-B5) und die Zusatzeinheit K0-Z (A1-A3) ab. Der ursprüngliche K0-Code
(Code-Behind + ADO.NET) ist in der Git-Historie sichtbar (Commit `a2d888d`); die
Bezeichner in diesem Dokument sind die heutigen, englischen.

## 1. App-Idee (B1)

**SchulApp - Dokumente und Fristen:** Schulunterlagen pro Fach ablegen und
Abgabefristen im Blick behalten.

| Punkt | Umsetzung |
|-------|-----------|
| Entität 1 | Fach - Klasse `Subject` (Id, Name, Teacher, CreatedAt) |
| Entität 2 | Dokument - Klasse `Document` (Id, Title, Type, FilePath, DueDate, IsSubmitted, SubjectId) |
| 1:N-Beziehung | Ein Fach hat mehrere Dokumente; Fremdschlüssel `SubjectId` in `Document` |
| Kernprozess | Dokument als abgegeben markieren (und zurücknehmen) |
| Sichtbarer Effekt | Haken, grüne Zeile, Status-Text; das Dokument fällt aus "Offene Fristen"; überfällige Dokumente sind rot und werden oben gezählt |

## 2. Angepasster Starter-Prompt (B1)

Der Kern-Prompt aus den K0-Unterlagen (Abschnitt 3.1), eckige Klammern auf unsere App
angepasst. Die ausgefüllte Fassung haben wir damals nicht gespeichert; der Text ist aus
dem ersten Commit (`a2d888d`) rekonstruiert.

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

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| 1 | Starter-Prompt (August 2026, Claude) | Der Starter-Prompt aus Abschnitt 2. | Die erste lauffähige Version (`a2d888d`): Hauptfenster, `DbInitializer`, zwei Datenklassen und je eine Repository-Klasse mit SQL. | Die Vorgaben (Code-Behind, kein ORM, parametrisierte SQL-Abfragen) sind eingehalten. Ob wir korrigieren mussten, haben wir damals nicht festgehalten. | Ohne Protokoll lässt sich später nicht belegen, was die KI geliefert und was wir geändert haben. Seither führen wir es laufend. |
| 2 | K0 abschliessen (Claude Code) | "Arbeite nach den K-Punkten, stelle unser Projekt anhand der Unterlagen fertig, fange bei K0 an." | Abgleich mit K0/K0-Z: B2-B4 erfüllt, offen waren KI-Protokoll und K0-Z. | Gut: zuerst den Ist-Stand geprüft statt neu generiert. Korrigiert: Wir hatten keinen Branch angelegt ("wir hätten zuerst die branchen erstellen müssen gebe mir die commands die ich ausführen soll / wir nutzten git conventional als commit rules"). Die Befehle haben wir selbst ausgeführt. | Zuerst abgleichen, was erfüllt ist. Branch anlegen, bevor die Arbeit beginnt. |
| 3 | ProgressBar und Menu (A2) | Teil von Nr. 2: zwei weitere Steuerelemente, die zum Workflow passen und echte Daten verwenden. | `ProgressBar` "Abgabe-Fortschritt" (abgegeben / alle Dokumente des Fachs) und `Menu` mit Click-Handlern im Code-Behind. | Gut: Beide Steuerelemente hängen an echten Daten bzw. Aktionen. Korrigiert werden musste nichts. | Eine `ProgressBar` braucht nur `Maximum` und `Value`; sie wird nach jeder Änderung zusammen mit der Dokumentenliste neu gesetzt. |
| 4 | UserControl (A3) | Teil von Nr. 2: Eingabemaske von Entität 2 in ein UserControl umbauen. | Das UserControl `DocumentInput`; Styles von `Window.Resources` nach `App.xaml` verschoben. | Gut: Die KI hat begründet, weshalb die Styles nach `App.xaml` mussten (ein UserControl findet die Ressourcen des Fensters nicht). Später korrigiert: abgekürzte Namen (`DokEingabe`) in K4 ausgeschrieben. | Ein UserControl gibt seine Eingaben über Eigenschaften und ein eigenes Ereignis nach aussen; das Fenster greift nicht auf dessen Textfelder zu. |
| 5 | Dokumentation prüfen und kürzen (04.12.2026, Claude Code) | "halte die dokumentation so kurz wie geht und nur alles was relevant ist alles was ueberfluessig ist kann raus und was nicht benotigt wird fuer die bewertung" und auf die Rückfrage der KI, wie weit sie streichen soll: "mache es so wie es vom dozent verlangt wird" | Die KI hat in den Unterlagen K0 bis K5 nachgeschlagen, was jede Aufgabe schriftlich verlangt, und die Dokumentation darauf reduziert (von rund 13'000 auf 7'100 Wörter). Danach Links geprüft und die Tests laufen lassen. | Nicht gut: Die Doku war über die Wochen viel zu lang geworden, weil die KI jede Änderung als Entstehungsgeschichte dazugeschrieben hatte ("in K2 hiess die Klasse ...", alte Testzahlen). Gut: Vor dem Löschen hat sie nachgefragt statt geraten, und sie hat die Kapitel-Dateien behalten, weil jedes Kapitel ein fortgeführtes KI-Protokoll verlangt. | Eine Doku soll den heutigen Stand zeigen und das, was verlangt ist. Die Geschichte steht im Git-Verlauf. |

**Selbstbewertung (B5):** Gut war die KI dort, wo sie bestehenden Code als Ausgangspunkt
hatte: Sie hat zuerst abgeglichen, was erfüllt ist, und die Vorgaben der Unterlagen
eingehalten. Korrigieren mussten wir vor allem den Ablauf (fehlender Branch, Eintrag 2)
und den Umfang: Die KI schreibt eher zu viel als zu wenig (Eintrag 5). Es lohnt sich,
ihre Ergebnisse zu hinterfragen, bevor man sie übernimmt.

## 4. K0-Z A1 - Analyse der eigenen App

- **Layoutelemente:** `Grid` (Grundraster, drei Spalten Fächer / Dokumente / Fristen),
  `StackPanel` (stapelt Feldtitel und Textfeld), `Border` (Karten), `ScrollViewer`
  (Fristenliste).
- **Steuerelemente:** `ListBox` (`LstSubjects`), `DataGrid` (`GrdDocuments`), `TextBox`,
  `Button`, `ProgressBar` (`PrgSubmission`), `Menu`; im UserControl `ComboBox` und
  `DatePicker`.

| Ereignis | Registrierung | Handler |
|----------|---------------|---------|
| Klick auf "Fach anlegen" | XAML-Attribut `Click="BtnAddSubject_Click"` | `BtnAddSubject_Click` in `MainWindow.xaml.cs` |
| Auswahl in der Fächerliste | XAML-Attribut `SelectionChanged="LstSubjects_SelectionChanged"` | lädt die Dokumente des gewählten Fachs |

**Start des Fensters:** `App.xaml.cs` erzeugt in `OnStartup` Repositories und Services,
übergibt sie dem Konstruktor von `MainWindow` und ruft `Show()` auf. Der Konstruktor ruft
`InitializeComponent()` auf; danach stehen alle Steuerelemente mit `x:Name` als Felder
zur Verfügung. In `Window_Loaded` wird die Datenbank vorbereitet
(`StartupService.Initialize()`), dann `LoadSubjects()` und `LoadDueDates()`.

**Zugriff über `x:Name`:** `LstSubjects.ItemsSource = subjects;` in `LoadSubjects()`.

**Erkenntnisse:** Bekannt waren uns die Steuerelemente und dass ein Button über `Click`
eine Methode im Code-Behind aufruft. Neu war, wie viel im XAML ohne eigenen Code
passiert: Die Farbe einer Zeile setzt ein `DataTrigger`, und der Text eines Buttons
wechselt über einen Style-Trigger zwischen "Abgeben" und "Zurücknehmen". Neu war auch,
woher ein Handler in einer Tabellenzeile weiss, welches Dokument gemeint ist: über den
`DataContext` des angeklickten Buttons. Das Fenster ändert nie einzelne Zeilen, sondern
lädt nach jeder Aktion die Listen neu. Überrascht hat uns, dass ein UserControl die
Styles des Fensters nicht findet und sie deshalb in `App.xaml` liegen müssen.

## 5. K0-Z A2 - Weitere Steuerelemente

| Steuerelement | Wo | Daten / Aktion |
|---------------|----|----------------|
| `ProgressBar` (`PrgSubmission`) | Kopf der Dokumente-Karte | Anteil abgegebener Dokumente des gewählten Fachs; reagiert sofort auf "Abgeben", Hinzufügen und Löschen |
| `Menu` | oberster Fensterrand | Datei (Aktualisieren, Beenden), Fach (Neu, Bearbeiten, Löschen), Dokument (Neu, Bearbeiten, Datei öffnen, Alle Dokumente), Auswertung, Hilfe |
| `ComboBox`, `DatePicker` | Eingabemaske Dokument | Typ und Abgabefrist, werden gespeichert |

## 6. K0-Z A3 - Eigenes UserControl

Die Eingabemaske für Dokumente liegt in `UI/Controls/DocumentInput.xaml` und wird im
Hauptfenster und im Dialog "Dokument bearbeiten" verwendet:

```xml
<controls:DocumentInput x:Name="InputForm" SubmitRequested="InputForm_SubmitRequested"/>
```

Was sich gegenüber einem Fenster ändert:

- **Klassendeklaration:** `public partial class DocumentInput : UserControl` statt `: Window`.
- **XAML-Wurzelelement:** `<UserControl x:Class="SchulApp.UI.Controls.DocumentInput">`
  statt `<Window>`; `Title`, `Height` und `Width` entfallen.
- **Einbindung:** Namespace `xmlns:controls="clr-namespace:SchulApp.UI.Controls"`.
- **Kommunikation:** Das Fenster verwendet Eigenschaften (`DocumentTitle`, `DueDate`,
  `IsSubmitEnabled`, ...), Methoden (`SetTypes()`, `ShowValues()`, `Clear()`) und das
  Ereignis `SubmitRequested`. Gespeichert wird im Fenster über `DocumentService`; das
  UserControl enthält nur UI-Logik.
