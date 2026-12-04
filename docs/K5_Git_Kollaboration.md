# K5 - Git und Kollaboration

K5 macht den Weg von K0 bis K4 im Git-Verlauf sichtbar. An der App ändert sich nur die
Einstellungsdatei (B2); sie dient als "kleine, echte Anpassung" für den
Pull-Request-Workflow (B3).

## B1 - Git-Verlauf

Merge-Commits auf `main` (`git log --first-parent main`):

| Merge-Commit | Datum | Pull Request | Branch | Inhalt |
|--------------|-------|--------------|--------|--------|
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
| `feac47b`, `09f7105`, `c57cb05` | 03.12.2026 | #10, #12, #13 | `refactor/english-naming` (-v2) | englische Bezeichner: gemergt, zurückgenommen, mit Review erneut gemergt |
| `3d3a7f7` bis `d0dd5e6` | 03./04.12.2026 | #14 bis #20 | `feature/lb1-abgabe`, `feature/datei-oeffnen-typen` u. a. | LB1: Bearbeiten, Validierung, Datei öffnen, mehr Tests, Doku |

Jeder Umbauschritt K1-K5 ist als eigener Branch und Pull Request sichtbar. K0 ist ein
einzelner Upload-Commit. Die Pull Requests #11 und #21 wurden ohne Merge geschlossen.

## B2 - .gitignore und Secrets

- Suche in allen Diffs aller Branches nach `password`, `pwd=`, `api key`, `secret`,
  `token`, `Server=`, `User Id=`: keine Treffer.
- Suche nach versehentlich versionierten Dateien (`bin/`, `obj/`, `.vs/`, `*.db`,
  `*.user`, `appsettings*.json`): keine Treffer.
- Die einzige Verbindungszeichenfolge im Code ist `Data Source=schulapp.db` - ein lokaler
  Dateiname ohne Zugangsdaten.

Umgesetzt: `appsettings.Example.json` als Vorlage mit Platzhalter;
`DataAccess/DatabaseSettings.cs` liest eine lokale `appsettings.json`, falls vorhanden;
`.gitignore` schliesst `appsettings.json`, Datenbankdateien und Testresultate aus. Eine
echte Verbindungszeichenfolge mit Passwort stünde damit nur lokal.

## B3 - Pull-Request-Workflow

Pull Request [#8](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/8) enthält die
Anpassung aus B2. Erstellt und gemergt hat ihn dieselbe Person, ohne Review. Der Ablauf
(Branch, Push, Pull Request, Merge) ist damit geübt, die Vorgabe "wer den Code
geschrieben hat, merged ihn nicht selbst" aber nicht erfüllt. Dasselbe gilt für #2 bis
#9.

Erfüllt ist die Vorgabe bei
[#13](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/13): erstellt von `parwarr`,
schriftlicher Review-Kommentar von `felixleifstalder`, gemergt von `pak111-jpg`. Der Weg
dahin:

| Zeitpunkt | Was passiert ist |
|-----------|------------------|
| 03.12.2026, 01:03 | [#10](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/10) vier Minuten nach dem Erstellen ohne Kommentar gemergt. |
| 03.12.2026, 12:47 | Merge mit [#12](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/12) zurückgenommen (Revert), damit ein Review stattfinden kann. |
| 03.12.2026, 15:10 | Neuer Branch mit dem Revert des Reverts, als #13 mit Review gemergt. |

Ein neuer Pull Request vom alten Branch war nicht möglich: Ein Revert entfernt die
Commits nicht aus der Historie von `main`, er setzt einen neuen Commit obendrauf. Um
denselben Inhalt nochmals zu stellen, braucht es den Revert des Reverts.

## B4 - Merge-Konflikt provozieren und lösen

Durchgeführt am 13.11.2026 am Untertitel in der Kopfleiste (`MainWindow.xaml`).
Ausgangstext auf `main`: `Text="Dokumente und Fristen"`.

| Schritt | Branch | Commit | Inhalt |
|---------|--------|--------|--------|
| Variante A | `feature/k5-konflikt-a` | `d3d1a70` | `Text="Dokumente &amp; Fristen"` |
| Variante B | `feature/k5-konflikt-b` | `1c30aa1` | dieselbe Zeile: `Text="Unterlagen und Fristen"` |
| Merge | `feature/k5-konflikt-a` | `62bf24c` | `git merge feature/k5-konflikt-b` meldete `CONFLICT (content)`; gelöst und committet |

```
<<<<<<< HEAD
                        <TextBlock Text="Dokumente &amp; Fristen" FontSize="15" FontWeight="SemiBold"
=======
                        <TextBlock Text="Unterlagen und Fristen" FontSize="15" FontWeight="SemiBold"
>>>>>>> feature/k5-konflikt-b
```

Oberhalb von `=======` steht die Version des aktuellen Branches (Variante A), unterhalb
die des hereingeholten (Variante B). Beide hatten dieselbe Zeile gegenüber `main`
unterschiedlich geändert, deshalb konnte Git nicht selbst entscheiden.

**Mergetool:** Merge-Editor von Visual Studio Code.

![Merge-Konflikt im Merge-Editor von VS Code](images/k5-merge-konflikt.png)

**Gewählt:** Variante A ("Accept Current"). **Begründung:** Die App verwendet überall
den Begriff "Dokumente"; Variante B hätte mit "Unterlagen" einen zweiten Begriff für
dieselbe Sache eingeführt.

**Nachweis:** `git log --graph --oneline feature/k5-konflikt-a` zeigt, dass `d3d1a70` und
`1c30aa1` vom selben Stand abzweigen und in `62bf24c` zusammenlaufen. Pull Request nach
`main`: [#9](https://github.com/pak111-jpg/PRG1_Smart-LMS/pull/9).

## Vertiefung und Challenge: Lernweg und Tags

Das `README.md` fasst den Lernweg mit Branches, Pull Requests und den wichtigsten
Commits zusammen. Sechs annotierte Tags markieren den Stand nach jedem K-Schritt:

| Tag | Commit | Stand |
|-----|--------|-------|
| `v1.0-k0` | `37716b2` | K0 mit WPF-Vertiefung und KI-Protokoll |
| `v1.0-k1` | `5578c06` | Schichtenarchitektur |
| `v1.0-k2` | `ba07f34` | EF Core |
| `v1.0-k3` | `0f081b4` | Interfaces, Repository, DTOs |
| `v1.0-k4` | `d469e8f` | Clean Code und Unit Tests |
| `v1.0-k5` | `af3b6cf` | Git-Workflow |

Eine Commit-Message beschreibt, was sich in einem Commit geändert hat; ein Tag gibt
einem Stand des ganzen Projekts einen festen Namen. Damit lässt sich der Stand "nach K2"
direkt auschecken (`git switch --detach v1.0-k2`) oder vergleichen
(`git diff v1.0-k2 v1.0-k3`). Anders als ein Branch verschiebt sich ein Tag nicht.

## Reflexion & KI-Protokoll (K5)

| Nr | Thema | Prompt (Kernfrage) | Was die KI geliefert hat | Gut / korrigiert | Gelernt |
|----|-------|--------------------|--------------------------|------------------|---------|
| K5-1 | Verlauf, Secrets, README, Tags (B1, B2, Vertiefung) | "Weiter mit K5" - K5-Unterlagen als Vorgabe. | Auswertung von `git log` über alle Branches, Suche nach Secrets (keine Treffer), `.gitignore`, Einstellungsdatei mit Vorlage, README mit Lernweg, Tag-Befehle. | Gut: Geprüft wurde die ganze Historie, nicht nur der aktuelle Stand. Korrigiert: Die Doku behauptete später noch "Tags nicht gesetzt"; das wurde beim Durchsehen nachgeführt. | Ein gelöschtes Secret bleibt in älteren Commits sichtbar; man muss die Historie durchsuchen. Ins Repository gehört nur die Vorlage mit Platzhalter. |
| K5-2 | Merge-Konflikt verstehen (B4) | "ist die konflikt übung pflicht?" (Antwort: ja, B4 gehört zur Basis), dann: "dann lass uns das kurz machen und auffweisbar machen im git" | Zwei Varianten derselben Zeile, die Git-Befehle und eine Erklärung der Konflikt-Marker. Welche Variante gilt, hat die KI uns gefragt. | Gut: Die Befehle haben wir selbst ausgeführt und den Konflikt selbst im Merge-Editor gelöst. | Ein Konflikt entsteht nur, wenn beide Branches dieselbe Zeile gegenüber dem gemeinsamen Ausgangsstand ändern. |
| K5-3 | Code auf Englisch umstellen (nach K5) | "ändere die basis auf englisch [...] mache es korrekt auf englisch der code bleibt ja der selber nur der text wird geändert" | Alle Bezeichner und Kommentare auf Englisch, eine Migration für Tabellen und Spalten. | Korrigiert: EF Core hatte "Tabellen löschen und neu anlegen" generiert; die KI hat das beim Lesen der Migration bemerkt und auf "Daten kopieren" umgeschrieben. Nachgebessert auf unsere Rückfrage: Die Doku war zuerst nur teilweise angepasst. | Generierte Migrations lesen. Nach einem grossen Umbau die Doku vollständig gegenlesen. |
| K5-4 | Finaler Check vor der Abgabe (04.12.2026, Claude Code) | "decken wir alle punkte ab. mach einen finalen check zu unserem projekt" und danach: "mach das auch und ja korrigere es" | Abgleich mit den Basis-Aufgaben K0 bis K5; Build, Tests und Git-Stand geprüft; die App gestartet und Anlegen, Bearbeiten, Abgeben und Löschen durchgeklickt. | Gut: Die KI hat getrennt, was sie geprüft hat und was nicht. Sie hat zwei Fehler in der Doku gefunden (das README passte an einer Stelle nicht mehr zum Code; dieses Dokument verschwieg das Review von #13). | Doku veraltet schneller als Code. "Fertig" heisst erst fertig, wenn es jemand in der laufenden App geprüft hat. |

- **Welche Prompts habt ihr verwendet, um Konflikte zu verstehen oder PR-Texte zu
  formulieren?** Für den Konflikt den Prompt aus K5-2; die Marker hat die KI erklärt,
  bevor wir gewählt haben. Die Pull Requests haben die von GitHub vorgeschlagenen Titel.
- **Wie ist der Pull-Request-Workflow gelaufen - was hat das Review gebracht?** Technisch
  lief er bei allen Pull Requests durch, das Review lange nicht: #2 bis #9 wurden von
  derselben Person erstellt und gemergt, #10 nach vier Minuten ungeprüft. Erst bei #13
  lief es wie verlangt: eine Person erstellt, eine zweite kommentiert, eine dritte mergt.
  Gebracht hat uns vor allem der Umweg davor: Ein Merge ohne Prüfung ist kein Review.
  Danach sind wir teilweise ins alte Muster zurückgefallen (#14, #16 bis #20). Das bleibt
  die grösste Lücke in unserer Zusammenarbeit.
- **Was war die grösste Hürde beim Merge-Konflikt?** Zu verstehen, was der Merge-Editor
  zeigt: links die hereinkommende Variante, rechts die eigene, unten ein Resultat, das
  zunächst keiner der beiden entsprach. Man muss sich aktiv für eine Seite entscheiden.
- **Zeigt der Git-Verlauf euren Lernweg nachvollziehbar? Was würdet ihr anders machen?**
  Die Reihenfolge ist nachvollziehbar: ein Branch, ein Pull Request und ein Tag pro
  Schritt. Nicht sichtbar ist der zeitliche Verlauf: K0 ist ein einziger Upload, und K3
  bis K5 wurden alle am 13.11.2026 gemergt. Anders machen würden wir vier Dinge: den
  Branch vor der Arbeit anlegen, jeden Pull Request von einer zweiten Person prüfen
  lassen, das KI-Protokoll laufend führen und die Schritte über die Wochen verteilen.
