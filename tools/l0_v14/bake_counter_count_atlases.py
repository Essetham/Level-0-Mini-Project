"""Bake empty-to-full count states from the existing Seedream layers."""

import json

from PIL import Image

from bake_counter_seedream import ART, BOARD_H, BOARD_W, LAYOUT, slot_rects


def bake_atlas(word, slots):
    with Image.open(ART / f"{word}_board.png") as source:
        frame = source.convert("RGBA")
    with Image.open(ART / f"{word}_item.png") as source:
        item = source.convert("RGBA")
    assert frame.size == (BOARD_W, BOARD_H)
    width, height = BOARD_W // 2, BOARD_H // 2
    count = len(slots) + 1
    cols = min(4, count)
    rows = (count + cols - 1) // cols
    atlas = Image.new("RGBA", (width * cols, height * rows))
    for i in range(cols * rows):
        if 0 < i < count:
            r = slots[i - 1]
            position = (round(r["x"] * BOARD_W), round((1 - r["y"] - r["w"]) * BOARD_H))
            size = (round(r["z"] * BOARD_W), round(r["w"] * BOARD_H))
            frame.alpha_composite(item.resize(size, Image.Resampling.LANCZOS), position)
        atlas.paste(frame.resize((width, height), Image.Resampling.LANCZOS), (i % cols * width, i // cols * height))
    return atlas


def main():
    specs = json.loads(LAYOUT.read_text(encoding="utf-8"))
    for word, layout in specs.items():
        atlas = bake_atlas(word, slot_rects(layout))
        atlas.save(ART / f"{word}_count.png", optimize=True)
        print(f"{word}: {atlas.width}x{atlas.height}, {1 + len(layout['centers'])} count states")


if __name__ == "__main__":
    main()
