#!/usr/bin/env python3
"""Zeichnet die Aktienkurse für die Kategorie „Börsenkurven“.

Aufruf (braucht nur Python und Internet):
    python3 tools/boersenkurven.py

Die Monatsschlusskurse kommen von Yahoo Finance und sind um Aktiensplits bereinigt.
Neue Aktie: unten eine Zeile ergänzen, Skript ausführen, Bild in category.json eintragen.
Die Dateinamen sind nummeriert, damit sie die Firma nicht verraten.
"""
import json
import time
import urllib.request
from pathlib import Path

STOCKS = {
    "kurve-1": "DTE.DE",  # Deutsche Telekom
    "kurve-2": "DBK.DE",  # Deutsche Bank
    "kurve-3": "ZM",  # Zoom
    "kurve-4": "WDI.HM",  # Wirecard, nur noch über die Börse Hamburg abrufbar
    "kurve-5": "NOK",  # Nokia
    "kurve-6": "RHM.DE",  # Rheinmetall
    "kurve-7": "NVDA",  # Nvidia
    "kurve-8": "BNTX",  # BioNTech
    "kurve-9": "HFG.DE",  # HelloFresh
}
OUT = Path(__file__).parent.parent / "content" / "boersenkurven"
START = 852076800  # 1. Januar 1997
WIDTH, HEIGHT = 800, 440
LEFT, RIGHT, TOP, BOTTOM = 20, 780, 20, 390


def load(symbol):
    """Paare aus Zeitpunkt (als Jahr mit Nachkommastellen) und Kurs."""
    url = f"https://query1.finance.yahoo.com/v8/finance/chart/{symbol}?period1={START}&period2={int(time.time())}&interval=1mo"
    request = urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"})
    with urllib.request.urlopen(request, timeout=20) as response:
        result = json.load(response)["chart"]["result"][0]
    prices = result["indicators"]["quote"][0]["close"]
    return [(1970 + t / 31556952, price) for t, price in zip(result["timestamp"], prices) if price]


def draw(points):
    first, last = points[0][0], points[-1][0]
    highest = max(price for _, price in points)
    x = lambda year: LEFT + (year - first) / (last - first) * (RIGHT - LEFT)
    y = lambda price: BOTTOM - price / highest * (BOTTOM - TOP)

    step = 5 if last - first > 12 else 2 if last - first > 8 else 1
    parts = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {WIDTH} {HEIGHT}"><rect width="{WIDTH}" height="{HEIGHT}" fill="#f5ecd7"/>']
    for year in range(int(first) + 1, int(last) + 1):
        if year % step or not LEFT + 25 < x(year) < RIGHT - 25:
            continue
        parts.append(
            f'<line x1="{x(year):.0f}" x2="{x(year):.0f}" y1="{TOP}" y2="{BOTTOM}" stroke="#d8ccb0"/>'
            f'<text x="{x(year):.0f}" y="426" font-family="sans-serif" font-size="30" text-anchor="middle" fill="#0f2a22">{year}</text>')
    line = " ".join(f"{x(year):.1f},{y(price):.1f}" for year, price in points)
    parts.append(f'<line x1="{LEFT}" x2="{RIGHT}" y1="{BOTTOM}" y2="{BOTTOM}" stroke="#0f2a22" stroke-width="2"/>')
    parts.append(f'<polyline points="{line}" fill="none" stroke="#b3261e" stroke-width="5" stroke-linejoin="round"/></svg>\n')
    return "".join(parts)


OUT.mkdir(exist_ok=True)
for name, symbol in STOCKS.items():
    (OUT / f"{name}.svg").write_text(draw(load(symbol)))
    print(name, symbol)
