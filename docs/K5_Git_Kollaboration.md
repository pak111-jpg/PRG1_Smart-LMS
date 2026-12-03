# K5 - Git und Kollaboration

> Hinweis: Nach K5 wurde der Code auf englische Bezeichner umgestellt; dieses Dokument verwendet
> die heutigen Namen. Die Zuordnung steht in [Englische_Bezeichner.md](Englische_Bezeichner.md).

K5 macht den Weg von K0 bis K4 im Git-Verlauf sichtbar. An der App selbst ändert sich
nur eine Kleinigkeit (Einstellungsdatei, siehe B2) - sie dient gleichzeitig als "kleine,
echte Anpassung" für den Pull-Request-Workflow (B3).

## B1 - Git-Verlauf

Stand von `main` am Ende von K5 (nur Merge-Commits, `git log --first-parent main`):

| Merge-Commit | Datum | Pull Request | Branch | K-Schritt |
|--------------|-------|--------------|--------|-----------|
| `a2d888d` | 21.08.2026 | - | erster Upload | K0 |
| `a29f9d4` | 21.09.2026 | #1 | `feature/k1-schichten` | K1 Basis |
| `eab3d2b` | 23.10.2026 | #2 | `feature/k2-efcore` | K2 Basis |
| `37716b2` | 13.11.2026 | #3 | `feature/k0-wpf-vertiefung` | K0-Z |
| `5578c06` | 13.11.2026 | #4 | `feature/k1-schichten-abschluss` | K1 Challenge |
| `ba07f34` | 13.11.2026 | #5 | `feature/k2-efcore-abschluss` | K2 Challenge |
| `0f081b4` | 13.11.2026 | #6 | `feature/k3-interfaces-repository` | K3 |
| `d469e8f` | 13.11.2026 | #7 | `feature/k4-cleancode-testing` | K4 |
| `af3b6cf` | 13.11.2026 | #8 | `feature/k5-git-workflow` | K5 |
| `959102b` | 13.11.2026 | #9 | `feature/k5-konflikt-a` | K5 Merge-Konflikt (B4) |

Nach K5 kamen dazu:

| Merge-Commit | Datum | Pull Request | Branch | Inhalt |
|--------------|-------|--------------|--------|--------|
| `feac47b` | 03.12.2026 | #10 | `refactor/english-naming` | Code auf englische Bezeichner umgestellt |
| `09f7105` | 03.12.2026 | #12 | `revert-10-refactor/english-naming` | Revert von #10 |
| `c57cb05` | 03.12.2026 | #13 | `refactor/english-naming-v2` | englische Bezeichner erneut, mit Review |

Pull Request #11 (`feature/lb1-feedback`) wurde am 03.12.2026 ohne Merge geschlossen.
Derselbe Inhalt kam am 03.12.2026 über `feature/lb1-abgabe` (Pull Request #14) auf den
aktuellen Stand von `main`; der einzige Konflikt lag in der Lernweg-Tabelle des README.

Befund:

- Jeder Umbauschritt K1-K4 ist als eigener Branch nach dem Schema `feature/kN-thema`
  und als Pull Request sichtbar. Rückwirkende Branches waren nicht nötig.
- K0 ist nur als einzelner Upload-Commit ("Add files via upload") vorhanden - der
  K0-Stand ist damit nachvollziehbar, aber ohne Zwischenschritte.
- Die Branch-Namen weichen bei K3 bis K5 leicht von den Vorschlägen der Unterlagen ab
  (`feature/k3-interfaces-repository` statt `feature/k3-repository-dto`), folgen aber
  demselben Schema.
- K3 bis K5 und die Nachträge zu K0 bis K2 wurden alle am 13.11.2026 gemergt.

## B2 - .gitignore und Secrets

**Kontrolle der gesamten Historie** (alle Branches, alle Commits):

- Suche nach `password`, `pwd=`, `api key`, `secret`, `token`, `Server=`, `User Id=`
  in allen Diffs: keine Treffer.
- Suche nach versehentlich versionierten Dateien (`bin/`, `obj/`, `.vs/`, `*.db`,
  `*.user`, `appsettings*.json`): keine Treffer.
- Die einzige Verbindungszeichenfolge im Code ist `Data Source=schulapp.db` - ein
  lokaler Dateiname ohne Zugangsdaten, also kein Secret.

**Umgesetzt:**

- `appsettings.Example.json` mit Platzhalter angelegt.
- `DataAccess/DatabaseSettings.cs`: Liegt neben der App eine `appsettings.json`,
  gilt deren Wert `ConnectionStrings:SchulApp`; sonst die lokale SQLite-Datei wie bisher.
  Der feste Text in `DbInitializer` ist entfallen.
- `.gitignore` ergänzt: `appsettings.json` und `appsettings.*.json` (ausser der
  Vorlage), `*.db-journal`, `TestResults/`, Coverage-Dateien, `*.rsuser`.

Sollte die App später eine Server-Datenbank mit Passwort verwenden, steht die echte
Verbindungszeichenfolge nur in der lokalen `appsettings.json`.

## B3 - Pull-Request-Workflow

Der Branch `feature/k5-git-workflow` enthält eine kleine, echte Anpassung (B2) und wird
wie die vorherigen Schritte als Pull Request nach `main` gestellt.

- Pull Request: [#8](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/8)
- Erstellt von: `parwarr`
- Review durch: kein Review durch eine zweite Person. Der Pull Request hat keine Kommentare.
- Gemergt von: `parwarr`, also von derselben Person, die ihn erstellt hat.

Damit ist der Ablauf (Branch, Push, Pull Request, Merge) geübt, die Vorgabe "wer den Code
geschrieben hat, merged ihn nicht selbst" aber nicht erfüllt. Dasselbe gilt für die Pull
Requests #2 bis #9 und #12. Näher an der Vorgabe war [#1](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/1): erstellt am 18.09.2026 von
`felixleifstalder` mit einer ausführlichen Beschreibung (Was, Kontrolle, Test, "Bitte
gegenlesen"), gemergt am 21.09.2026 von `pak111-jpg`. Schriftliche Review-Kommentare gibt
es aber auch dort nicht.

Vorschlag für die Pull-Request-Beschreibung:

> **Was:** Verbindungszeichenfolge über optionale `appsettings.json` (Vorlage
> `appsettings.Example.json`), `.gitignore` ergänzt, README mit Lernweg K0-K5, K5-Doku.
> **Warum:** K5 B2 - echte Einstellungen gehören nicht ins Repository; ohne Datei
> verhält sich die App wie bisher.
> **Bitte prüfen:** Startet die App ohne `appsettings.json` unverändert? Wird eine
> lokale `appsettings.json` von Git ignoriert (`git status`)?

### Nachtrag: Pull Request #10 und der Revert

Bei der Umstellung auf englische Bezeichner sollte das Review nachgeholt werden. Das ist
beim ersten Versuch nicht gelungen:

| Zeitpunkt | Was passiert ist |
|-----------|------------------|
| 03.12.2026, 00:59 | Letzter Push auf `refactor/english-naming`, Pull Request [#10](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/10) erstellt von `parwarr`. |
| 03.12.2026, 01:03 | [#10](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/10) gemergt über das Konto `pak111-jpg`, vier Minuten später und ohne Kommentar. |
| 03.12.2026, 12:47 | Merge mit [#12](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/12) zurückgenommen (Revert), damit ein Review stattfinden kann. |
| danach | Neuer Branch `refactor/english-naming-v2`: Der Revert wird dort rückgängig gemacht (`git revert 0f2cf27`), der Inhalt ist identisch mit #10. |

Ein neuer Pull Request vom alten Branch war nicht möglich. GitHub meldete "There isn't
anything to compare", weil die Commits von `refactor/english-naming` seit dem Merge von
#10 in der Historie von `main` stehen. Der Revert entfernt sie nicht, er setzt einen
neuen Commit obendrauf, der ihre Änderungen umkehrt. Um denselben Inhalt nochmals als
Pull Request zu stellen, braucht es deshalb einen neuen Commit: den Revert des Reverts.

## B4 - Merge-Konflikt provozieren und lösen

Durchgeführt am 13.11.2026 an der Zeile mit dem Untertitel in der Kopfleiste
(`MainWindow.xaml`, Zeile 82). Ausgangstext auf `main`: `Text="Dokumente und Fristen"`.

| Schritt | Branch | Commit | Inhalt |
|---------|--------|--------|--------|
| Variante A | `feature/k5-konflikt-a` | `d3d1a70` | Zeile geändert auf `Text="Dokumente &amp; Fristen"` (angezeigt: "Dokumente & Fristen") |
| Variante B | `feature/k5-konflikt-b` | `1c30aa1` | dieselbe Zeile geändert auf `Text="Unterlagen und Fristen"` |
| Merge | `feature/k5-konflikt-a` | `62bf24c` | `git merge feature/k5-konflikt-b` meldete `CONFLICT (content)` in `MainWindow.xaml`; Konflikt gelöst und Merge committet |

**Konfliktstelle:**

```
<<<<<<< HEAD
                        <TextBlock Text="Dokumente &amp; Fristen" FontSize="15" FontWeight="SemiBold"
=======
                        <TextBlock Text="Unterlagen und Fristen" FontSize="15" FontWeight="SemiBold"
>>>>>>> feature/k5-konflikt-b
```

Oberhalb von `=======` steht die Version des aktuellen Branches (`HEAD`, Variante A),
unterhalb die Version des hereingeholten Branches (Variante B). Beide Branches hatten
dieselbe Zeile gegenüber `main` unterschiedlich geändert - deshalb konnte Git nicht
selbst entscheiden.

**Mergetool:** Merge-Editor von Visual Studio Code. Der Screenshot zeigt den offenen
Konflikt vor der Entscheidung: oben links "Incoming" (Variante B, Commit `1c30aa1`),
oben rechts "Current" (Variante A, Commit `d3d1a70`), unten das Resultat, in dem zu
diesem Zeitpunkt noch der alte Text von `main` steht ("1 Conflict Remaining").

![Merge-Konflikt im Merge-Editor von VS Code](images/k5-merge-konflikt.png)

**Gewählte Version:** Variante A, "Dokumente & Fristen" ("Accept Current").

**Begründung:** Die App verwendet überall den Begriff "Dokumente" (Menü, Tabelle,
Schaltfläche "Dokument ablegen"). Variante B hätte mit "Unterlagen" einen zweiten
Begriff für dieselbe Sache eingeführt; Variante A bleibt beim eingeführten Begriff und
ist nur kürzer.

**Nachweis im Git-Verlauf:**

```
git log --graph --oneline feature/k5-konflikt-a
git show d3d1a70 -- MainWindow.xaml
git show 1c30aa1 -- MainWindow.xaml
```

Der Graph zeigt, dass `d3d1a70` und `1c30aa1` vom selben Stand von `main` abzweigen und
im Merge-Commit `62bf24c` wieder zusammenlaufen; die beiden `git show` zeigen, dass
beide dieselbe Zeile ändern.

- Pull Request nach `main`: [#9](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/9)
- Auffällig beim Lösen: Im Merge-Editor stand im Resultat zunächst weder Variante A noch
  B, sondern der alte Text von `main` (siehe Screenshot). Erst "Accept Current" hat
  Variante A übernommen. Man muss sich also aktiv für eine Seite entscheiden; der Editor
  wählt nichts von selbst.

## Vertiefung: Lernweg dokumentieren

`README.md` im Wurzelverzeichnis fasst den Lernweg K0-K5 mit Branches, wichtigsten
Commits und Links auf die Pull Requests #1 bis #10 und #12 zusammen.

## Challenge: Versionen taggen

Gesetzt und gepusht: sechs annotierte Tags auf den Merge-Commits von `main`.

| Tag | Commit | Stand |
|-----|--------|-------|
| `v1.0-k0` | `37716b2` | K0 mit WPF-Vertiefung und KI-Protokoll |
| `v1.0-k1` | `5578c06` | Schichtenarchitektur |
| `v1.0-k2` | `ba07f34` | EF Core |
| `v1.0-k3` | `0f081b4` | Interfaces, Repository, DTOs |
| `v1.0-k4` | `d469e8f` | Clean Code und Unit Tests |
| `v1.0-k5` | `af3b6cf` | Git-Workflow |

Verwendete Befehle:

```
git tag -a v1.0-k0 37716b2 -m "K0 abgeschlossen: App, WPF-Vertiefung, KI-Protokoll"
git tag -a v1.0-k1 5578c06 -m "K1 abgeschlossen: Schichtenarchitektur"
git tag -a v1.0-k2 ba07f34 -m "K2 abgeschlossen: EF Core"
git tag -a v1.0-k3 0f081b4 -m "K3 abgeschlossen: Interfaces, Repository, DTOs"
git tag -a v1.0-k4 d469e8f -m "K4 abgeschlossen: Clean Code und Unit Tests"
git tag -a v1.0-k5 af3b6cf -m "K5 abgeschlossen: Git-Workflow"
git push origin --tags
```

Die Merge-Konflikt-Übung (#9) und die Umstellung auf englische Bezeichner liegen nach
`v1.0-k5` und haben keinen eigenen Tag.

**Wofür Tags nützlich sind:** Eine Commit-Message beschreibt, was sich in genau diesem
Commit geändert hat. Ein Tag gibt einem bestimmten Stand des ganzen Projekts einen
festen, sprechenden Namen. Damit lässt sich z. B. der Stand "nach K2" direkt auschecken
(`git switch --detach v1.0-k2`) oder mit einem anderen vergleichen
(`git diff v1.0-k2 v1.0-k3`), ohne Commit-Hashes heraussuchen zu müssen. Tags
verschieben sich nicht, wenn weitere Commits dazukommen - im Unterschied zu einem Branch.

## Git-Verlauf als Leistungsnachweis - Checkliste

| Punkt | Stand |
|-------|-------|
| `main` ist stabil, die App startet fehlerfrei | erfüllt: am 02.12.2026 mit .NET 10 gebaut, App startet, 39 Tests grün; nach der LB1-Überarbeitung am 03.12.2026 erneut geprüft: 0 Warnungen, 75 von 75 Tests grün (nur noch Unit Tests); mit `feature/datei-oeffnen-typen`: 83 von 83 |
| Für K1-K4 ist je ein Branch/Commit sichtbar | erfüllt, siehe B1 |
| Keine Secrets im Verlauf | erfüllt, siehe B2 |
| Verlauf ohne Erklärung verständlich | Branch-Namen und Commit-Messages sprechend; README als Einstieg |

## Reflexion & KI-Protokoll (K5)

Abschluss des Protokolls aus K0-K4.

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| K5-1 | Verlauf und Secrets prüfen (B1, B2) | "Weiter mit K5" - K5-Unterlagen als Vorgabe. | Auswertung von `git log` über alle Branches, Suche nach Secrets und versehentlich versionierten Dateien: keine Treffer. | Gut: Geprüft wurde die ganze Historie über alle Branches, nicht nur der aktuelle Stand. Korrigiert werden musste nichts, es gab keine Treffer. | Ein gelöschtes Secret bleibt in älteren Commits sichtbar; deshalb muss man die Historie durchsuchen und nicht nur die Dateien. |
| K5-2 | .gitignore und Einstellungsdatei (B2, Prompt 3) | Teil von K5-1. | Ergänzungen in `.gitignore`, `appsettings.Example.json`, Klasse `DatabaseSettings` mit vier Tests. | Gut: Ohne `appsettings.json` verhält sich die App wie vorher. Einordnung: Die App hat kein echtes Secret; die Einstellungsdatei zeigt das Prinzip für den Fall einer Server-Datenbank. | Ins Repository gehört nur die Vorlage mit Platzhalter; die echte Datei steht in `.gitignore`. |
| K5-3 | README, PR-Beschreibung, Tags (Vertiefung, Challenge, Prompt 2) | Teil von K5-1. | `README.md` mit Lernweg, Vorschlag für die PR-Beschreibung, Tag-Befehle. | Gut: Der Lernweg ist im README mit Branch, Pull Request und Tag pro Schritt verlinkt. Korrigiert: Die Doku behauptete noch "Tags nicht gesetzt" und hatte keine Links auf #8 und #9; das wurde beim Durchsehen am 03.12.2026 nachgeführt. | Ein Tag gibt einem Stand einen festen Namen; anders als ein Branch verschiebt er sich nicht. |
| K5-4 | Merge-Konflikt verstehen (Prompt 1) | "dann lass uns das kurz machen und auffweisbar machen im git" | Zwei Varianten derselben Zeile, die Git-Befehle für beide Branches und eine Erklärung der Konflikt-Marker, bevor wir eine Seite gewählt haben. Welche Variante gilt, hat die KI uns gefragt und nicht selbst entschieden. | Gut: Die Befehle haben wir selbst ausgeführt und den Konflikt selbst im Merge-Editor gelöst. Abweichung: Die KI wollte eine eigene Merge-Message vorschlagen, der Merge war aber über "Complete Merge" schon mit der Standard-Message committet. | Ein Konflikt entsteht nur, wenn beide Branches dieselbe Zeile gegenüber dem gemeinsamen Ausgangsstand ändern. |
| K5-5 | Code auf Englisch umstellen (nach K5) | "ändere die basis auf englisch [...] mache es korrekt auf englisch der code bleibt ja der selber nur der text wird geändert" - mit der Vorgabe, zuerst einen Branch anzulegen. | Alle Bezeichner und Kommentare auf Englisch, eine Migration für Tabellen und Spalten, nachgeführte Doku (siehe `Englische_Bezeichner.md`). | Korrigiert: EF Core hatte für die Umbenennung "Tabellen löschen und neu anlegen" generiert; die KI hat das beim Lesen der Migration bemerkt und auf "Daten kopieren" umgeschrieben. Nachgebessert auf unsere Rückfrage: Die Doku war zuerst nur teilweise angepasst. | Nach einem grossen Umbau die Doku vollständig gegenlesen - veraltete Aussagen fallen sonst nicht auf. |

Fragen aus Kapitel 7 - bitte aus eigener Erfahrung beantworten:

- **Welche Prompts habt ihr verwendet, um Konflikte zu verstehen oder PR-Texte zu formulieren?** Für den Konflikt den Prompt aus K5-4; die Marker hat die KI erklärt, bevor wir gewählt haben. Den Vorschlag für die PR-Beschreibung (Abschnitt B3) hat die KI ohne eigenen Prompt mitgeliefert; die Pull Requests selbst haben die von GitHub vorgeschlagenen Titel.
- **Wie ist der Pull-Request-Workflow in der Gruppe gelaufen - was hat das Review gebracht?** Technisch lief er bei allen Pull Requests durch. Von einer zweiten Person gemergt wurden nur #1, drei Tage nach dem Erstellen, und #10 - dort aber nach vier Minuten und ohne Prüfung, weshalb wir den Merge mit #12 zurückgenommen haben. #2 bis #9 und #12 wurden von derselben Person erstellt und gemergt. Schriftliche Review-Kommentare gibt es bei keinem. Einen Nutzen aus dem Review können wir deshalb nicht belegen. Das ist die grösste Lücke in unserer Zusammenarbeit.
- **Was war die grösste Hürde beim Merge-Konflikt - und wie habt ihr sie gelöst?** Zu verstehen, was der Merge-Editor zeigt: links die hereinkommende Variante, rechts die eigene, unten ein Resultat, das zunächst keiner der beiden entsprach. Gelöst mit "Accept Current" für Variante A und "Complete Merge". Der Konflikt selbst war absichtlich klein gehalten, eine einzige Zeile.
- **Zeigt der gesamte Git-Verlauf von K0 bis K5 euren Lernweg nachvollziehbar? Was würdet ihr rückblickend anders machen?** Die Reihenfolge der Schritte ist nachvollziehbar: ein Branch, ein Pull Request und ein Tag pro Schritt. Nicht sichtbar ist der zeitliche Verlauf: K0 ist ein einziger Upload, K1 und K2 wurden am selben Tag committet, und K3 bis K5 samt den Nachträgen wurden alle am 13.11.2026 gemergt. Anders machen würden wir vier Dinge: den Branch vor der Arbeit anlegen, jeden Pull Request von einer zweiten Person prüfen und mergen lassen, das KI-Protokoll laufend führen statt nachträglich (die Prompts von K0 bis K2 sind verloren), und die Schritte über die Wochen verteilt abschliessen statt am Ende.
