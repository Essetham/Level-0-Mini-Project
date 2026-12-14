#!/usr/bin/env python3
"""Generate counter word-card art: 6 boards (960x420) + 6 square items (296x296),
hand-illustrated rounded storybook style, offline Pillow supersampling.
Frozen slot centers are embedded here (top-origin pixel centers on the 960x420 board);
the builder rect formula lives in the manifest, kept in sync by the exact same tuple set.
Writes 12 PNGs to Assets/Level0Assets/Art/Lesson/L0Texture/Counter plus a 27-combination
gallery contact sheet in Logs/. No network.
"""
import math
import os
from PIL import Image, ImageDraw, ImageFilter

S = 2  # supersample
BW, BH = 960, 420
ITEM = 296
SLOT = 148  # item composition size inside board

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "Assets", "Level0Assets", "Art", "Lesson", "L0Texture", "Counter")
OUT = os.path.abspath(OUT)
LOGS = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", "Logs"))
os.makedirs(OUT, exist_ok=True)
os.makedirs(LOGS, exist_ok=True)

# frozen spec: word -> (theme, centers)
CENTERS = {
    "one":   [(480, 210)],
    "two":   [(326, 210), (634, 210)],
    "three": [(270, 210), (480, 210), (690, 210)],
    "four":  [(350, 122), (610, 122), (350, 292), (610, 292)],
    "five":  [(272, 122), (480, 122), (688, 122), (376, 292), (584, 292)],
    "six":   [(272, 122), (480, 122), (688, 122), (272, 292), (480, 292), (688, 292)],
}

def slot_rect(x, y):
    """exact normalized rect spec (bottom-left origin): xMin,yMin,width,height"""
    return ((x - 74) / 960.0, (420 - y - 74) / 420.0, 148 / 960.0, 148 / 420.0)

# ---------- small drawing helpers (all coords in supersampled space) ----------

def vgrad(size, top, bottom):
    w, h = size
    img = Image.new("RGB", (w, h))
    for yy in range(h):
        t = yy / max(1, h - 1)
        c = tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3))
        for xx in range(w):
            img.putpixel((xx, yy), c)
    return img

def rrect(d, box, r, fill, outline=None, width=0):
    d.rounded_rectangle(box, radius=r, fill=fill, outline=outline, width=width)

def shadow(base, box, r, blur=8, alpha=90):
    sh = Image.new("RGBA", base.size, (0, 0, 0, 0))
    ds = ImageDraw.Draw(sh)
    ds.rounded_rectangle(box, radius=r, fill=(40, 30, 20, alpha))
    sh = sh.filter(ImageFilter.GaussianBlur(blur))
    base.alpha_composite(sh, (0, int(3 * S)))

# ---------- item painters: draw centered in box (cx,cy,size) ----------

def paint_star(d, cx, cy, s):
    pts = []
    for i in range(10):
        ang = -math.pi / 2 + i * math.pi / 5
        r = s * 0.5 if i % 2 == 0 else s * 0.22
        pts.append((cx + r * math.cos(ang), cy + r * math.sin(ang)))
    d.polygon(pts, fill=(252, 196, 60, 255), outline=(190, 130, 30, 255))
    pts2 = []
    for i in range(10):
        ang = -math.pi / 2 + i * math.pi / 5
        r = s * 0.34 if i % 2 == 0 else s * 0.16
        pts2.append((cx - s * 0.04 + r * math.cos(ang), cy - s * 0.06 + r * math.sin(ang)))
    d.polygon(pts2, fill=(255, 226, 120, 255))

def paint_apple(d, cx, cy, s):
    r = s * 0.42
    d.ellipse([cx - r, cy - r * 0.9, cx + r, cy + r], fill=(228, 64, 54, 255))
    d.ellipse([cx - r * 0.55, cy - r * 0.55, cx + r * 0.1, cy + r * 0.05], fill=(255, 130, 110, 255))
    d.line([cx, cy - r * 0.9, cx + s * 0.05, cy - r * 1.25], fill=(110, 70, 40, 255), width=int(5 * S))
    d.ellipse([cx + s * 0.03, cy - r * 1.3, cx + s * 0.3, cy - r * 0.95], fill=(90, 170, 80, 255))

def paint_cupcake(d, cx, cy, s):
    w = s * 0.7
    d.polygon([(cx - w * 0.42, cy), (cx + w * 0.42, cy), (cx + w * 0.3, cy + s * 0.42), (cx - w * 0.3, cy + s * 0.42)], fill=(210, 150, 90, 255))
    for i in range(4):
        x = cx - w * 0.36 + i * w * 0.24
        d.line([x, cy + s * 0.02, x + w * 0.06, cy + s * 0.4], fill=(180, 120, 70, 255), width=int(2 * S))
    d.ellipse([cx - w * 0.5, cy - s * 0.32, cx + w * 0.5, cy + s * 0.1], fill=(250, 170, 200, 255))
    d.ellipse([cx - w * 0.3, cy - s * 0.42, cx + w * 0.1, cy - s * 0.12], fill=(255, 205, 225, 255))
    d.ellipse([cx - s * 0.05, cy - s * 0.48, cx + s * 0.09, cy - s * 0.34], fill=(220, 50, 60, 255))

def paint_duck(d, cx, cy, s):
    d.ellipse([cx - s * 0.42, cy - s * 0.1, cx + s * 0.32, cy + s * 0.4], fill=(255, 214, 80, 255))
    d.ellipse([cx - s * 0.1, cy - s * 0.44, cx + s * 0.4, cy + s * 0.05], fill=(255, 222, 100, 255))
    d.polygon([(cx + s * 0.38, cy - s * 0.24), (cx + s * 0.58, cy - s * 0.16), (cx + s * 0.38, cy - s * 0.08)], fill=(240, 140, 40, 255))
    d.ellipse([cx + s * 0.16, cy - s * 0.3, cx + s * 0.24, cy - s * 0.22], fill=(40, 30, 30, 255))
    d.ellipse([cx - s * 0.34, cy + s * 0.02, cx + s * 0.02, cy + s * 0.3], fill=(245, 200, 70, 255))

def paint_strawberry(d, cx, cy, s):
    pts = [(cx, cy + s * 0.48), (cx - s * 0.4, cy - s * 0.05), (cx + s * 0.4, cy - s * 0.05)]
    d.polygon(pts, fill=(226, 60, 70, 255))
    d.ellipse([cx - s * 0.4, cy - s * 0.28, cx + s * 0.4, cy + s * 0.08], fill=(226, 60, 70, 255))
    for i in range(5):
        ang = -math.pi / 2 + (i - 2) * 0.5
        lx = cx + math.cos(ang) * s * 0.22
        ly = cy - s * 0.28 + abs(math.sin(ang)) * s * 0.05
        d.ellipse([lx - s * 0.09, ly - s * 0.05, lx + s * 0.09, ly + s * 0.1], fill=(80, 170, 90, 255))
    for gy in range(3):
        for gx in range(4):
            sx = cx - s * 0.22 + gx * s * 0.14 + (gy % 2) * s * 0.06
            sy = cy + gy * s * 0.13
            d.ellipse([sx - 2 * S, sy - 2 * S, sx + 2 * S, sy + 2 * S], fill=(255, 220, 130, 255))
    d.ellipse([cx - s * 0.24, cy - s * 0.14, cx - s * 0.06, cy + s * 0.06], fill=(245, 120, 125, 255))

def paint_egg(d, cx, cy, s):
    d.ellipse([cx - s * 0.32, cy - s * 0.42, cx + s * 0.32, cy + s * 0.44], fill=(250, 240, 218, 255))
    d.ellipse([cx - s * 0.2, cy - s * 0.3, cx + s * 0.02, cy - s * 0.02], fill=(255, 250, 238, 255))
    for i, yoff in enumerate([-0.05, 0.12, 0.28]):
        col = [(240, 180, 200), (170, 200, 240), (190, 220, 170)][i]
        d.arc([cx - s * 0.32, cy + s * yoff - s * 0.1, cx + s * 0.32, cy + s * yoff + s * 0.1], 0, 180, fill=col + (255,), width=int(4 * S))

PAINTERS = {
    "one": paint_star, "two": paint_apple, "three": paint_cupcake,
    "four": paint_duck, "five": paint_strawberry, "six": paint_egg,
}

# ---------- board themes: background + container + empty nests ----------

def theme_board(word, centers):
    img = Image.new("RGBA", (BW * S, BH * S), (0, 0, 0, 0))
    # full-bleed rounded board
    bg = vgrad((BW * S, BH * S), *THEME_GRAD[word]).convert("RGBA")
    mask = Image.new("L", (BW * S, BH * S), 0)
    dm = ImageDraw.Draw(mask)
    dm.rounded_rectangle([4 * S, 4 * S, BW * S - 4 * S, BH * S - 4 * S], radius=34 * S, fill=255)
    img = Image.composite(bg, img, mask)
    d = ImageDraw.Draw(img)
    tray = THEME_TRAY[word]  # (fill, outline)
    # container tray behind slots: compute union band
    xs = [c[0] for c in centers]; ys = [c[1] for c in centers]
    pad = 96 * S
    x0 = min(xs) * S - pad; x1 = max(xs) * S + pad
    y0 = min(ys) * S - pad; y1 = max(ys) * S + pad
    shadow(img, [x0, y0, x1, y1], 40 * S)
    rrect(d, [x0, y0, x1, y1], 40 * S, tray[0], tray[1], int(5 * S))
    # empty nests: recessed darker ellipse-wells at exact centers
    for (cx, cy) in centers:
        cxx, cyy = cx * S, cy * S
        r = 74 * S
        d.ellipse([cxx - r, cyy - r * 0.86, cxx + r, cyy + r * 0.86], fill=THEME_NEST[word][1])
        d.ellipse([cxx - r, cyy - r * 0.86 + 5 * S, cxx + r, cyy + r * 0.86 + 5 * S], outline=THEME_NEST[word][0], width=int(4 * S))
        d.ellipse([cxx - r * 0.8, cyy - r * 0.62, cxx + r * 0.8, cyy + r * 0.62], fill=THEME_NEST[word][2])
    return img

THEME_GRAD = {
    "one":   ((28, 32, 74), (70, 60, 120)),
    "two":   ((200, 240, 220), (150, 214, 180)),
    "three": ((252, 220, 230), (240, 180, 205)),
    "four":  ((160, 225, 235), (100, 190, 215)),
    "five":  ((225, 200, 245), (190, 150, 225)),
    "six":   ((232, 210, 175), (205, 175, 130)),
}
THEME_TRAY = {
    "one":   ((50, 55, 105, 255), (150, 150, 210, 255)),
    "two":   ((170, 130, 80, 255), (130, 95, 55, 255)),
    "three": ((230, 140, 165, 255), (195, 100, 130, 255)),
    "four":  ((110, 200, 190, 255), (70, 160, 155, 255)),
    "five":  ((150, 100, 190, 255), (110, 70, 150, 255)),
    "six":   ((190, 150, 100, 255), (150, 115, 70, 255)),
}
THEME_NEST = {
    "one":   ((20, 22, 55, 255), (35, 38, 85, 255), (42, 46, 100, 255)),
    "two":   ((120, 85, 45, 255), (140, 100, 60, 255), (160, 120, 75, 255)),
    "three": ((170, 80, 110, 255), (195, 105, 130, 255), (215, 130, 155, 255)),
    "four":  ((60, 150, 145, 255), (80, 175, 168, 255), (95, 190, 180, 255)),
    "five":  ((100, 60, 140, 255), (120, 80, 165, 255), (140, 100, 185, 255)),
    "six":   ((130, 95, 55, 255), (150, 118, 75, 255), (168, 135, 90, 255)),
}

def make_item(word):
    img = Image.new("RGBA", (ITEM * S, ITEM * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # soft contact shadow
    sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ds = ImageDraw.Draw(sh)
    ds.ellipse([ITEM * S * 0.2, ITEM * S * 0.72, ITEM * S * 0.8, ITEM * S * 0.9], fill=(40, 30, 20, 70))
    sh = sh.filter(ImageFilter.GaussianBlur(6 * S))
    img.alpha_composite(sh)
    PAINTERS[word](ImageDraw.Draw(img), ITEM * S / 2, ITEM * S / 2 - 8 * S, ITEM * S * 0.72)
    return img.resize((ITEM, ITEM), Image.LANCZOS)

def paste_item(board, item148, cx, cy):
    board.alpha_composite(item148, (int(cx * S - 74 * S), int(cy * S - 74 * S)))

def main():
    for word, centers in CENTERS.items():
        item = make_item(word)
        item.save(os.path.join(OUT, f"{word}_item.png"))
        board = theme_board(word, centers)
        board.resize((BW, BH), Image.LANCZOS).save(os.path.join(OUT, f"{word}_board.png"))
        print(f"{word}: board+item written, {len(centers)} slots")

    # gallery: every count combination per word (27 states)
    cell_w, cell_h = BW // 2, BH // 2 + 26
    rows = []
    total_states = sum(len(c) + 1 for c in CENTERS.values())
    cols = 7
    gallery = Image.new("RGB", (cols * cell_w, math.ceil(total_states / cols) * cell_h), (245, 240, 232))
    gd = ImageDraw.Draw(gallery)
    idx = 0
    for word, centers in CENTERS.items():
        item = make_item(word)
        item148 = item.resize((148 * S, 148 * S), Image.LANCZOS)
        for count in range(len(centers) + 1):
            board = theme_board(word, centers)
            for k in range(count):
                paste_item(board, item148, *centers[k])
            thumb = board.resize((BW, BH), Image.LANCZOS).resize((cell_w - 8, int((cell_w - 8) * BH / BW)), Image.LANCZOS).convert("RGB")
            gx = (idx % cols) * cell_w
            gy = (idx // cols) * cell_h
            gallery.paste(thumb, (gx + 4, gy + 20))
            gd.text((gx + 8, gy + 4), f"{word} {count}/{len(centers)}", fill=(60, 50, 40))
            idx += 1
    gal_path = os.path.join(LOGS, "counter_gallery.png")
    gallery.save(gal_path)
    print("gallery:", gal_path, f"{total_states} states")

if __name__ == "__main__":
    main()
