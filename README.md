# Pubquiz

Web-App für den Quizabend: Quizmaster steuern, Teams antworten per Handy, die Leinwand zeigt Fragen und Punkte.
Was sie können soll, steht in [docs/anforderungen.md](docs/anforderungen.md).

- `backend/`: .NET 10 mit SignalR. Mehrere Quizze können gleichzeitig laufen, jedes mit eigenem Code. Sie liegen im Speicher und je in einer JSON-Datei. Nach 30 Tagen ohne Änderung werden sie gelöscht. Was einen Fragetyp ausmacht, liegt gesammelt in einer Klasse unter `Pubquiz.Api/Questions/`.
- `frontend/`: React, Vite, Tailwind. Was einen Fragetyp ausmacht, liegt gesammelt in einem Ordner unter `src/questions/`.
- `content/`: Fragen und Medien
- `frontend/public/sounds/`: Sounds für den Ablauf; zum Austauschen einfach die Datei ersetzen
- `deploy/`: Dockerfile, Compose, Caddy-Config

## Lokal starten

```sh
dotnet run --project backend/Pubquiz.Api      # Terminal 1
cd frontend && npm install && npm run dev     # Terminal 2, http://localhost:5173
```

Handys im selben WLAN erreichen die Seite über die „Network“-Adresse, die Vite ausgibt.

Tests: `dotnet test backend/Pubquiz.Tests`, im Ordner `frontend/` außerdem `npm test` und `npm run lint`

## Fragen pflegen

Jede Kategorie ist ein Ordner in `content/` mit einer `category.json` und ihren Mediendateien.
Nach Änderungen das Backend neu starten. Fehler, etwa eine fehlende Datei, meldet es beim Start.

```jsonc
{
  "title": "Vogelperspektive",
  "subtitle": "Erratet die Stadt!",
  "rules": ["1 Punkt pro richtiger Stadt."],
  "seconds": 60,                       // Timer, pro Frage überschreibbar
  "questions": [
    {
      "text": "Optionaler Fragetext",
      "media": [{ "type": "image", "file": "1.jpg" }],         // image, audio oder video
      "solutionMedia": [{ "type": "image", "file": "1-loesung.jpg" }],
      // Läuft bei der Auflösung auf der Leinwand, neben dem Sound der Frage. Mit &end=280 hört es nach 280 Sekunden im Video auf
      "solutionVideo": "https://www.youtube.com/watch?v=ymtTUPqSFcM&t=4m10s",
      "solutionText": "Zusatzinfo, die erst die Auflösung zeigt",
      "anyOrder": true,                  // Bei mehreren Feldern ist die Reihenfolge egal
      "note": "Sieht nur der Quizmaster",
      "fields": [
        // points: Standard 1. accepted: weitere richtige Antworten. Kleine Tippfehler sind erlaubt.
        { "label": "Stadt", "solution": "Kairo", "accepted": ["Cairo"], "points": 1 }
      ]
    },
    // Text zum Erkennen. original: Textdatei, deren Inhalt die Auflösung daneben zeigt; solange sie leer ist, fehlt er einfach
    { "passage": "Zeile 1\nZeile 2", "original": "lied.txt", "fields": [{ "label": "Titel", "solution": "Imagine" }] },
    // Lückentext: ___ steht für das jeweils nächste Feld, ___1 für das erste (falls eine Lücke mehrmals vorkommt).
    // Felder ohne Lücke, etwa Titel und Autor/in, erscheinen unter dem Text.
    { "cloze": "Wer reitet so spät durch ___ und Wind?", "fields": [{ "label": "Lücke", "solution": "Nacht" }, { "label": "Titel", "solution": "Erlkönig" }] }
  ]
}
```

Mit `"unfinished": true` neben dem Titel lässt sich eine Kategorie nicht mehr auswählen. Quizze, in denen sie schon steckt, laufen weiter.

Welche Fragen drankommen, wählt der Quizmaster vor dem Start pro Kategorie. Ohne Auswahl sind es alle.
Den ganzen Aufbau kann er als Vorlage speichern; Vorlagen liegen in `templates.json` neben den Quizzen und überstehen ein Deployment.
Die App erkennt Fragen an dem, was die Teams sehen: Lösungen korrigieren, Fragen ergänzen oder umsortieren ist kein Problem.
Ändern sich aber Fragetext, Feldnamen, Dateinamen, Hinweise oder Elemente, gilt die Frage als neu und fehlt in Vorlagen mit eigener Auswahl.

Gespielte Quizze behalten ihre Punkte, auch wenn du Fragen ergänzt, umsortierst oder bei Textfragen umformulierst. Korrigierte Lösungen gelten rückwirkend.
Löschst du dagegen eine beantwortete Frage oder änderst Elemente zum Zuordnen, Gruppieren oder Sortieren, passt das Quiz nicht mehr zum Inhalt: Es verschwindet aus der App, die Datei bleibt mit der Endung `.bak` noch 30 Tage liegen.

Statt `fields` kann eine Frage auch `matching`, `grouping`, `ordering` oder `parliament` haben. Optionen und Felder mischt die App selbst.
Ein Element ist entweder nur ein Text oder ein Objekt mit `text`, `images` und `name`. Den Namen zeigt erst die Auflösung.
Bei Bildern ohne Text, etwa Logos, sagt `alt`, was darauf ist. Das erscheint nur dort, wo kein Platz für Bilder ist, etwa bei den Antworten der Teams.

```jsonc
// Zuordnen: 1 Punkt pro richtiger Antwort, mehrere Antworten pro Paar sind möglich
{
  "matching": {
    "pairs": [{ "prompt": { "images": ["ch.svg"], "name": "Schweiz" }, "answers": [{ "images": ["de.svg", "fr.svg"] }] }],
    "distractors": ["bleibt übrig"]
  }
}

// Gruppieren: 1 Punkt pro richtiger Gruppe, 1 Punkt pro erkannter Gemeinsamkeit. Alle Gruppen müssen gleich groß sein
{
  "grouping": {
    "groups": [{ "title": "Kriegsenden", "accepted": ["Frieden"], "items": [{ "text": "11.11.1918", "name": "Erster Weltkrieg" }] }]
  }
}

// Sortieren: in der richtigen Reihenfolge angeben, die App mischt. Der Name, etwa das Datum, erscheint erst bei der Auflösung.
// Punkte: Anzahl der Elemente minus 1, abzüglich derer, die man herausnehmen müsste, damit der Rest stimmt
{ "ordering": [{ "text": "Mondlandung", "name": "1969" }, { "text": "Mauerfall", "name": "1989" }] }

// Mit nameItems müssen die Teams auch die Namen eintippen, 1 Punkt pro Name. Verwechseln sie zwei Elemente, zählt für die
// Reihenfolge der eingetippte Name. So kostet die Verwechslung nicht doppelt
{ "nameItems": true, "ordering": [{ "images": ["1.webp"], "name": "Merkur" }, { "images": ["2.webp"], "name": "Venus" }] }

// Stufenweise Hinweise: jede Stufe nach der ersten kostet einen Punkt
{ "hints": ["Eier, Zucker", "Mehl"], "fields": [{ "label": "Gericht", "solution": "Frankfurter Kranz", "points": 4 }] }

// Ausmalen: Lösungen sind Farben. Feld n gehört zu den Flächen mit data-area="n" im SVG, gefüllt mit var(--cN, einem Grau)
{ "text": "BMW", "coloring": "bmw.svg", "fields": [{ "label": "Ring", "solution": "#000000" }] }
```

Bei einem Parlament (`"parliament"`, Beispiel: `content/parlamente`) ordnen die Teams Parteien ihrem Anteil an den Sitzen zu, 1 Punkt pro Partei:

```jsonc
{
  "text": "Landtag",
  "parliament": {
    // Alle Parteien zur Auswahl mit ihrer Farbe. Wer unten keine Sitze hat, ist ein Köder
    "parties": { "CDU": "#000000", "SPD": "#e3000f", "FDP": "#ffed00" },
    // Von links nach rechts im Diagramm. Parteien mit gleich vielen Sitzen dürfen vertauscht werden
    "seats": { "CDU": 76, "SPD": 56 },
    "others": 1 // Fraktionslose und Kleinstparteien: stehen als „Andere“ dabei und nicht zur Auswahl
  }
}
```

Sitzzahlen zu korrigieren ist kein Problem. Stellst du bei einem schon gespielten Quiz die Reihenfolge der Sitze um, passen die alten Antworten nicht mehr dazu.

Beim Ausmalen vergleicht die App die Farben so, wie Menschen sie wahrnehmen (CIEDE2000). Die Grenzen für ganze und halbe Punkte stehen in `ColorMatcher.cs`.

Punkte an Fragen und Feldern bestimmen nur das Gewicht innerhalb der Kategorie. Für den Punktestand rechnet die App um:
Alles richtig ergibt immer 10 Punkte, egal wie viele Fragen gespielt werden.

Hinweise können wie andere Elemente auch Bilder haben. Mit `"autoHints": true` gilt der Timer pro Hinweis: Läuft er ab,
erscheint der nächste. Mit `"tolerance": 2` an einem Feld mit Zahl zählen auch Antworten, die um höchstens 2 abweichen,
mit einem halben Punkt weniger (anpassbar über `toleranceDeduction`). Beispiel: `content/weltgeschehen`.
Mit `"fullTolerance": 1` zusätzlich zu `tolerance` gibt es bis zu dieser Abweichung noch die volle Punktzahl. Beispiel: `content/pistengaudi`.

Beim Gruppieren kann `"titleLabel": "Land"` festlegen, was statt der Gemeinsamkeit gefragt ist, und jede Gruppe ein `image` für die Auflösung haben.
Mit `"titleDecoys": [{ "title": "Unilever", "image": "unilever.webp" }]` tippen die Teams das nicht ein, sondern wählen aus einer Liste mit diesen Ködern. Die Bilder stehen dann schon in der Auswahl. Beispiel: `content/markenmayhem`.
Die Länderteile für `content/gespaltene-staaten` erzeugt `tools/gespaltene-staaten.py`.
Die Aktienkurse für `content/boersenkurven` holt und zeichnet `tools/boersenkurven.py`.

Quellen: Umrisse aus [Natural Earth](https://www.naturalearthdata.com/) (gemeinfrei), Flaggen aus [flag-icons](https://github.com/lipis/flag-icons) (MIT), Wortkurven aus dem Google Books Ngram Viewer, Aktienkurse von Yahoo Finance, Exportgüter vom [OEC](https://oec.world/) (Daten: BACI), Firmenlogos aus Wikipedia und Wikimedia Commons (Marken ihrer Inhaber), Planeten von der NASA (gemeinfrei), Urzeittiere aus Wikimedia Commons (Urheber und Lizenzen in [QUELLEN.md](content/urzeitpokedex/QUELLEN.md)).

## Deployment

Ein Push auf `main` testet, lädt den Code auf den Server, baut dort das Image und bindet die Seite an Caddy an
(`caddy-site` aus dem Infra-Repo). Nötige Secrets im GitHub-Repo, Werte wie bei Doko:
`DEPLOY_HOST`, `DEPLOY_USER`, `DEPLOY_SSH_KEY`.

Ein Deploy startet die App neu. Laufende Quizze bleiben erhalten, solange ihre Fragen noch zum Inhalt passen.
