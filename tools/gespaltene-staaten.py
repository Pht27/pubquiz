#!/usr/bin/env python3
"""Schneidet Länderumrisse für die Kategorie „Gespaltene Staaten“ in Teile.

Aufruf (braucht Pillow und NumPy):
    curl -LO https://raw.githubusercontent.com/nvkelso/natural-earth-vector/master/geojson/ne_10m_admin_0_countries_deu.geojson
    python3 tools/gespaltene-staaten.py ne_10m_admin_0_countries_deu.geojson

Die Fassung aus deutscher Sicht (_deu) zeigt die Krim als Teil der Ukraine, die normale nicht.

Neues Land: unten eine Zeile ergänzen, Skript ausführen, Bilder in category.json eintragen.
"""
import json
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

# Datei -> Ländercode (ADM0_A3) und ein Winkel pro Schnitt: 0 schneidet senkrecht, 90 waagerecht. n Winkel ergeben n + 1 Teile.
COUNTRIES = {
    "italien": ("ITA", (55, 40)),
    "deutschland": ("DEU", (80, 105)),
    "grossbritannien": ("GBR", (85, 100)),
    "mexiko": ("MEX", (35, 20)),
    "aegypten": ("EGY", (75, 100)),
    "chile": ("CHL", (85, 95)),
    "japan": ("JPN", (110, 150)),
    "ukraine": ("UKR", (20, 146)),
    "china": ("CHN", (15, 60)),
}
# Inseln, die trotz ihrer Größe wegfallen: je Land ein Punkt (Länge, Breite) darauf.
WITHOUT = {"GBR": (-6.7, 54.6)}  # Nordirland gehört nicht zu Großbritannien.
OUT = Path(__file__).parent.parent / "content" / "gespaltene-staaten"
SIZE = 500  # Kantenlänge der fertigen Bilder
RASTER = 1600  # Es wird größer gezeichnet und dann verkleinert, damit die Kanten glatt sind.
MIN_ISLAND = 0.008  # Inseln unter diesem Anteil an der größten Fläche fallen weg.
CREAM = (245, 236, 215)


def area(ring):
    return abs(sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(ring, ring[1:]))) / 2


def contains(ring, point):
    x, y = point
    crossings = [(b[0] - a[0]) * (y - a[1]) / (b[1] - a[1]) + a[0] for a, b in zip(ring, ring[1:]) if (a[1] > y) != (b[1] > y)]
    return sum(x < crossing for crossing in crossings) % 2 == 1


def draw(geometry, without=None):
    """Der Umriss als Maske, in der Breite passend zur geografischen Lage gestaucht."""
    polygons = geometry["coordinates"] if geometry["type"] == "MultiPolygon" else [geometry["coordinates"]]
    if without:
        polygons = [p for p in polygons if not contains(p[0], without)]
    biggest = max(area(p[0]) for p in polygons)
    polygons = [p for p in polygons if area(p[0]) > biggest * MIN_ISLAND]
    lats = [y for p in polygons for _, y in p[0]]
    squeeze = math.cos(math.radians((min(lats) + max(lats)) / 2))
    left, top = min(x for p in polygons for x, _ in p[0]), max(lats)
    width = (max(x for p in polygons for x, _ in p[0]) - left) * squeeze
    scale = (RASTER - 1) / max(width, top - min(lats))
    image = Image.new("1", (int(width * scale) + 1, int((top - min(lats)) * scale) + 1))
    pen = ImageDraw.Draw(image)
    for outline, *holes in polygons:
        for ring, fill in [(outline, 1), *((hole, 0) for hole in holes)]:
            pen.polygon([((x - left) * squeeze * scale, (top - y) * scale) for x, y in ring], fill=fill)
    return np.asarray(image)


def cut(mask, angles):
    """Gleich große Teile und das ganze Land mit Lücken an den Schnitten."""
    pieces, rest, whole = [], mask.copy(), mask.copy()
    ys, xs = np.indices(mask.shape)
    for left, angle in zip(range(len(angles) + 1, 1, -1), angles):
        distance = xs * math.cos(math.radians(angle)) + ys * math.sin(math.radians(angle))
        border = np.quantile(distance[rest], 1 / left)
        whole &= ~(rest & (abs(distance - border) < RASTER / 130))
        pieces.append(rest & (distance <= border))
        rest &= distance > border
    return [*pieces, rest], whole


def crop(mask):
    ys, xs = np.where(mask)
    return mask[ys.min():ys.max() + 1, xs.min():xs.max() + 1]


def save(mask, side, file):
    """Mittig auf einem quadratischen, durchsichtigen Bild, das side Rasterpunkte zeigt."""
    alpha = Image.new("L", (side, side))
    alpha.paste(Image.fromarray(mask.astype(np.uint8) * 255), ((side - mask.shape[1]) // 2, (side - mask.shape[0]) // 2))
    image = Image.new("RGBA", (SIZE, SIZE), CREAM)
    image.putalpha(alpha.resize((SIZE, SIZE), Image.Resampling.LANCZOS))
    image.save(OUT / file, optimize=True)


shapes = {f["properties"]["ADM0_A3"]: f["geometry"] for f in json.loads(Path(sys.argv[1]).read_text())["features"]}
OUT.mkdir(exist_ok=True)
for name, (code, angles) in COUNTRIES.items():
    pieces, whole = cut(draw(shapes[code], WITHOUT.get(code)), angles)
    save(whole, max(whole.shape), f"{name}.png")
    pieces = [crop(piece) for piece in pieces]
    # Alle Teile eines Landes behalten denselben Maßstab.
    side = max(max(piece.shape) for piece in pieces)
    for i, piece in enumerate(pieces, 1):
        save(piece, side, f"{name}-{i}.png")
