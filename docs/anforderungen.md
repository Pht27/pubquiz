# Pubquiz: Anforderungen

Stand: 23.12.2026, Entwurf.
**[fest]** = entschieden, **[Vorschlag]** = noch zu bestätigen.

## Ziel

Web-App für einen Quizabend unter `pubquiz.phtanywhere.org`. Sie ersetzt PowerPoint, Zettel und Punktetabelle.

Rahmen: 2 bis 3 Teams, wenig Vorlaufzeit. Ein durchgängig spielbarer Ablauf geht vor Vollständigkeit.

## Ansichten

| Ansicht | Gerät | Aufgabe |
|---|---|---|
| Quizmaster [fest] | Laptop oder Handy | Quiz anlegen, Kategorien wählen und sortieren, Timer, „Weiter“, bewerten; sieht Lösungen und Antworten |
| Kapitän [fest] | Handy | Teamnamen angeben, Antworten eingeben |
| Leinwand [fest] | Beamer | Regeln, Frage, Medien, Timer, Auflösung, Punktestand; keine Bedienung |

## Grundsätze

- [fest] Kein Login. Ein Button „Kapitän werden“ genügt, die Rollenverteilung klären die Leute unter sich.
- [fest] Einfachheit vor Cheat-Schutz.
- [fest] Fragen werden im Repo gepflegt, es gibt keinen Editor in der App.
- [fest] Quizmaster wird man ebenso per Button, ohne Passwort.
- [Vorschlag] Ein Gerät findet nach dem Neuladen von selbst in seine Rolle zurück. Ein neues Gerät kann ein bestehendes Team übernehmen.
- [Vorschlag] Der Spielstand übersteht einen Neustart des Servers.
- [fest] Mehrere Quizze können gleichzeitig laufen. Jedes hat einen Code und eigene Links.

## Ablauf

1. [fest] Der Quizmaster startet ein Quiz und wählt Kategorien samt Reihenfolge.
   Wahlweise wählt stattdessen das jeweils letzte Team die nächste Kategorie, und zwar aus drei zufällig ausgelosten, die noch nicht dran waren [fest]. Der Quizmaster legt fest, was zur Wahl steht und wie viele Kategorien aus diesem Pool gespielt werden, beides auch noch zwischendurch. [fest] Nach jeder Kategorie kann er auslosen lassen, die nächste ohne Auslosung selbst festlegen oder verlängern und verkürzen; Letzteres geht auch bei fester Reihenfolge. [fest] Die erste Kategorie bestimmt der Quizmaster oder das Los, da wählt kein Team. [Vorschlag] Bei Gleichstand entscheidet das Los, wer wählt. Der Quizmaster kann jederzeit selbst wählen oder zur Siegerehrung gehen.
   [fest] Pro Kategorie legt der Quizmaster fest, welche Fragen drankommen. Kategorien, Reihenfolge und Fragen lassen sich als Vorlage speichern und in ein neues Quiz laden.
2. [fest] Kapitäne treten bei und geben einen Teamnamen an. [Vorschlag] Die Leinwand zeigt dafür einen QR-Code.
3. [Vorschlag] Je Kategorie: Regeln → alle Fragen → Bewertung → Auflösung → Zwischenstand. [fest] Aufgelöst wird gesammelt am Ende der Kategorie. [fest] Den Zwischenstand kann der Quizmaster auch sonst jederzeit auf der Leinwand einblenden, dann ohne die Punkte der laufenden Kategorie.
4. [Vorschlag] Je Frage: Frage zeigen → Timer starten → Eingabe gesperrt. Bei Ablauf zählt der letzte Stand. Der Quizmaster kann verlängern oder früher beenden.
5. [fest] Am Ende Siegerehrung. Danach sieht jedes Team auf dem Handy seine genaue Auswertung: alle Fragen mit eigener Antwort, Lösung und Punkten. [Vorschlag] Die Antworten der anderen Teams sieht es dort nicht.
   [fest] Außerdem gibt es eine Zusammenfassung (Punkte aller Teams je Kategorie) und für jedes Team eine Urkunde, beides zum Drucken oder als PDF. [Vorschlag] Der Quizmaster und die Teams können sie öffnen, solange die Siegerehrung läuft.
6. [fest] Sounds auf der Leinwand: Intro beim Start, Denk-Musik während des Timers (nicht bei Fragen mit eigenem Ton), Lock In 1 beim Schließen der Eingabe, Lock In 2 bei der Bewertung, Sieger bei der Siegerehrung. Der Quizmaster kann sie auch selbst auslösen und stoppen.

## Bewertung [Vorschlag]

- Zuordnen und Gruppieren wertet die App aus.
- Bei Freitext schlägt die App richtig/falsch vor, der Quizmaster bestätigt oder ändert.
- Der Quizmaster kann Punkte jederzeit von Hand korrigieren.
- [fest] Jede Kategorie zählt gleich viel: Alles richtig ergibt 10 Punkte, sonst anteilig. Gerundet wird auf halbe Punkte. Die Punkte in der Tabelle unten bestimmen nur das Gewicht innerhalb der Kategorie.
- [fest] Joker: Einmal pro Quiz kann ein Team vor den Fragen einer Kategorie festlegen, dass sie für es doppelt zählt. [Vorschlag] Bis zur ersten Frage lässt er sich zurücknehmen, und die Leinwand zeigt, wer ihn gesetzt hat.

## Kategorien der ersten Version

Dabei zu sein ist [fest] (Exportnationen: vielleicht), Spielmodus und Punkte sind [Vorschlag], sofern nicht anders vermerkt.

| Kategorie | Aufgabe | Eingabe | Punkte | Inhalte |
|---|---|---|---|---|
| Flaggenwahnsinn | Flaggen der Menge ihrer Nachbarländer zuordnen | Zuordnen | 1 je Paar | fehlen |
| Geschichtsträchtige Grüppchen | 9 Daten, Orte oder Bilder in drei 3er-Gruppen teilen | Gruppieren, dazu je Gruppe ein Feld „Was verbindet sie?“ | 1 je Gruppe, 1 je Gemeinsamkeit | Themenideen da |
| Ich hör’ wohl nicht richtig! | Bekannte Clips rückwärts erkennen | Freitext | 1 je Clip | 3 Ideen, Audios fehlen |
| Statistik Tut | [fest] Grafik ohne Titel sehen, erraten, was sie zeigt (wie 2024-07) | Freitext | 1 je Grafik | Grafiken aus 2024-07 (evtl. schon bekannt), 1 Google-Trends-Link |
| Wortwahnsinn | [fest] Worthäufigkeit über die Zeit: Wörter den Kurven zuordnen | Zuordnen | 1 je Paar | 1 Link |
| Exportnationen | [fest] Länder ihren wichtigsten Exportgütern zuordnen | Zuordnen | 1 je Paar | fehlen |
| Gespaltene Staaten | [fest] Drei Länderumrisse in je drei Teilen: Teile zusammenfinden und das Land nennen | Gruppieren, dazu je Gruppe ein Feld „Land“ | 1 je Gruppe, 1 je Land | 3 Runden, die dritte ist schwer |
| Farbverlust | [fest] Logos und Figuren ohne Farben ausmalen | Farbwähler je Fläche | [Vorschlag] 1 je Fläche, 0,5 bei falschem Farbton | 7 Bilder |
| Markenmayhem | [fest] Wem gehört’s: neun Marken in drei Gruppen teilen und je Gruppe den Konzern aus vier auswählen | Gruppieren mit Auswahl | 1 je Gruppe, 1 je Konzern | 3 Runden, Stand Dezember 2026 |
| Börsenkurven | [fest] Drei Aktienkurse fünf Firmen zuordnen | Zuordnen | 1 je Kurve | 3 Runden |
| Lost in Translation | [fest] Lied an einem mehrfach übersetzten Text erkennen, die Auflösung zeigt das Original daneben | 2 Freitextfelder | 1 je Titel und Interpret | 9 Lieder aus 2023-07 und 2024-07, Originaltexte fügt der Quizmaster ein |
| Tortenschlacht | [fest] Sitzanteile eines Parlaments ohne Parteinamen: Parteien zuordnen, auch solche, die nicht drinsitzen | Parteien antippen, das Diagramm färbt sich mit | [Vorschlag] 1 je Partei | Bundestag und 4 Landesparlamente, Stand Dezember 2026 |
| Alles zu seiner Zeit | [fest] Fünf Ereignisse in die richtige Reihenfolge bringen | Sortieren | [fest] 4, minus 1 je Ereignis, das man herausnehmen müsste, damit der Rest stimmt | 3 Runden |
| Medaillenspiegelei | [fest] Sportler und Rekordländer ihrer Sportart zuordnen, Austragungsorte sortieren; Sommer und Winter gemischt | Zuordnen und Sortieren | 1 je Paar; Sortieren wie bei Alles zu seiner Zeit | 5 Runden, Medaillen laut Wikipedia, Stand nach den Spielen 2026 |
| Weltgeschehen | [fest] Jahr anhand von drei Bildern erraten, alle 60 Sekunden oder per Klick eines mehr | Jahreszahl | [fest] 3 minus 1 je weiterem Hinweis; bis 2 Jahre daneben 0,5 weniger, sonst 0 | 2011 und 1996 |
| Vogelperspektive | Stadt von oben erkennen | Freitext | 1 je Stadt | 6 Städte, 4 Bilder in der PowerPoint 2024-12 |
| Absolute Cinema | Szene in fremder Sprache: Film und Sprache nennen | 2 Freitextfelder | 1 je Feld | 3 YouTube-Links |
| Literaturlücken | [fest] Lücke in einer bekannten Textstelle, dazu Titel und Autor/in | 3 Freitextfelder | 1 je Feld | 3 Textstellen |
| Louvre at Home | [fest] Künstler/in an drei Ausschnitten eines Gemäldes erkennen, Ablauf wie Weltgeschehen | Freitext | 3 minus 1 je weiterem Ausschnitt | 12 Gemälde aus 2023-07, [fest] der Quizmaster wählt aus, welche drankommen |
| Botaniker benötigt! | [fest] Drei Bilder, fünf Pflanzennamen: Bilder zuordnen, zwei Namen sind Köder | Zuordnen | 1 je Pflanze | 4 Runden |
| Urzeitpokédex | [fest] Drei Zeichnungen von Urzeittieren, fünf Namen: Bilder zuordnen, zwei Namen sind Köder | Zuordnen | 1 je Tier | 3 Runden |

Weihnachtswahnsinn ist nicht dabei [fest].

### Evtl. dabei, als Vorschlag umgesetzt

**Jeder kann kochen!** [fest] Eine Runde Gruppieren: neun Kernzutaten in drei Gruppen teilen und das Gericht nennen.
Dann zwei Runden Zuordnen: drei Gerichte ihrem Herkunftsland zuordnen, drei Länder sind Köder.

**Eltern gesucht.** Bisher: Mischbild zweier Promis, 90 Sekunden, 1 Punkt je Elternteil.
[fest] Pro Baby zwei Textfelder für die Namen der Eltern, die Reihenfolge ist egal. Die Auflösung zeigt die Fotos.

## Bausteine, die sich daraus ergeben

- Eingaben: Freitext mit 1 bis n Feldern, Zuordnen, Gruppieren, Ausmalen, Parteien zuordnen
- Medien auf der Leinwand: Bild, Audio, Video, Text
- Stufenweises Aufdecken: Weltgeschehen, Louvre at Home

## Nicht in der ersten Version

Frageneditor, Benutzerkonten, Statistiken über mehrere Abende.

## Stand der Umsetzung

- Fertig: kompletter Ablauf, mehrere Quizze gleichzeitig, alle Eingabetypen und alle Kategorien als Blaupause.
- Offen: endgültige Inhalte. Vieles in `content/` ist Filler; die Angaben bei Exportnationen sind ungeprüft.

## Offene Fragen

1. Videos und Sounds: YouTube einbetten oder als Datei ablegen? Dateien laufen auch bei schlechtem WLAN und ohne Werbung und verraten keinen Titel.
2. Wer erstellt die fehlenden Inhalte?
