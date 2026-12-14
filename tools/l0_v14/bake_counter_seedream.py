"""Register reviewed transparent board/item plates and generate a count gallery."""

import argparse
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Level0Assets/Art/Lesson/L0Texture/Counter"
PROOFS = ROOT / "Logs/counter_seedream"
LAYOUT = Path(__file__).with_name("counter_seedream_layout.json")
BOARD_W, BOARD_H = 960, 420


def board_transform(layout):
    x0, y0, x1, y1 = layout["board"]
    sw, sh = x1 - x0, y1 - y0
    scale = min((BOARD_W - 24) / sw, (BOARD_H - 24) / sh)
    w, h = round(sw * scale), round(sh * scale)
    return w, h, (BOARD_W - w) // 2, (BOARD_H - h) // 2


def slot_rects(layout):
    w, h, left, top = board_transform(layout)
    x0, y0, x1, y1 = layout["board"]
    size = layout["size"] * min(w / (x1 - x0), h / (y1 - y0))
    return [
        {"x": (left + (x - x0) * w / (x1 - x0) - size / 2) / BOARD_W,
         "y": 1 - (top + (y - y0) * h / (y1 - y0) + size / 2) / BOARD_H,
         "z": size / BOARD_W, "w": size / BOARD_H}
        for x, y in layout["centers"]
    ]


def bake(word, layout):
    with Image.open(PROOFS / f"{word}_raw.png") as source:
        plate = source.convert("RGBA")
    w, h, left, top = board_transform(layout)
    board = Image.new("RGBA", (BOARD_W, BOARD_H))
    board.alpha_composite(plate.crop(tuple(layout["board"])).resize((w, h), Image.Resampling.LANCZOS), (left, top))
    item = ImageOps.pad(plate.crop(tuple(layout["item"])), (296, 296), method=Image.Resampling.LANCZOS)
    for image in (board, item):
        if image.getchannel("A").getextrema() != (0, 255):
            raise ValueError(f"{word}: missing alpha or opaque artwork")
    return board, item


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--install", action="store_true", help="Replace the six generated board and item PNG pairs")
    args = parser.parse_args()
    specs = json.loads(LAYOUT.read_text(encoding="utf-8"))
    rendered = {word: bake(word, data) for word, data in specs.items()}
    thumb_w, thumb_h, pitch = 270, 118, 164
    gallery = Image.new("RGB", (7 * (thumb_w + 10) + 10, len(specs) * pitch + 10), "#f2ebdc")
    font = ImageFont.truetype(str(ROOT / "Assets/_Art/Font/ChillRoundGothic_Medium.ttf"), 14)
    draw = ImageDraw.Draw(gallery)
    for row, (word, layout) in enumerate(specs.items()):
        board, item = rendered[word]
        rects = slot_rects(layout)
        for count in range(len(rects) + 1):
            frame = board.copy()
            for r in rects[:count]:
                d = round(r["z"] * BOARD_W)
                sprite = item.resize((d, d), Image.Resampling.LANCZOS)
                frame.alpha_composite(sprite, (round(r["x"] * BOARD_W), round((1 - r["y"] - r["w"]) * BOARD_H)))
            frame.thumbnail((thumb_w, thumb_h), Image.Resampling.LANCZOS)
            x, y = 10 + count * (thumb_w + 10), 10 + row * pitch
            draw.rounded_rectangle((x, y, x + thumb_w, y + pitch - 10), 10, fill="#fffaf1")
            gallery.paste(frame, (x, y + 21), frame)
            draw.text((x + 12, y + 7), f"{word}    {count} / {len(rects)}", font=font, fill="#45362a")
    gallery.save(PROOFS / "overview.png")
    if args.install:
        for word, (board, item) in rendered.items():
            board.save(ART / f"{word}_board.png", optimize=True)
            item.save(ART / f"{word}_item.png", optimize=True)
    print("Validated 6 transparent boards, 6 items, and 27 preview states.")


if __name__ == "__main__":
    main()
