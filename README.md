# Pubquiz

Web-App für den Quizabend: Quizmaster steuern, Teams antworten per Handy, die Leinwand zeigt Fragen und Punkte.
Was sie können soll, steht in [docs/anforderungen.md](docs/anforderungen.md).

- `backend/`: .NET 10 mit SignalR. Das laufende Quiz liegt im Speicher und in einer JSON-Datei.
- `frontend/`: React, Vite, Tailwind
- `content/`: Fragen und Medien
- `deploy/`: Dockerfile, Compose, Caddy-Config

## Lokal starten

```sh
dotnet run --project backend/Pubquiz.Api      # Terminal 1
cd frontend && npm install && npm run dev     # Terminal 2, http://localhost:5173
```

Handys im selben WLAN erreichen die Seite über die „Network“-Adresse, die Vite ausgibt.

Tests: `dotnet test backend/Pubquiz.Tests`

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
      "note": "Sieht nur der Quizmaster",
      "fields": [
        // points: Standard 1. accepted: weitere richtige Antworten. Kleine Tippfehler sind erlaubt.
        { "label": "Stadt", "solution": "Kairo", "accepted": ["Cairo"], "points": 1 }
      ]
    },
    // Lückentext: jedes ___ ist eine Lücke und braucht ein Feld
    { "cloze": "Wer reitet so spät durch ___ und Wind?", "fields": [{ "label": "Lücke 1", "solution": "Nacht" }] }
  ]
}
```

## Deployment

Ein Push auf `main` testet, lädt den Code auf den Server, baut dort das Image und bindet die Seite an Caddy an
(`caddy-site` aus dem Infra-Repo). Nötige Secrets im GitHub-Repo, Werte wie bei Doko:
`DEPLOY_HOST`, `DEPLOY_USER`, `DEPLOY_SSH_KEY`.

Ein Deploy startet die App neu. Das laufende Quiz bleibt erhalten, solange die gespielten Fragen noch zum Inhalt passen.
