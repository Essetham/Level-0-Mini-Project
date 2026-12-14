"""Bake aligned colour-card covers. Only the part to be coloured changes."""

import argparse
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageOps


ART = Path(__file__).resolve().parents[2] / "Assets/Level0Assets/Art/Lesson/L0Texture"
WORDS = ("colour", "red", "blue", "green", "yellow", "white", "pink", "purple", "black", "brown")


def ramp(value, lo, hi):
    return np.clip((value - lo) / (hi - lo), 0.0, 1.0)


def colour_mask(final, word):
    pixels = np.asarray(final, dtype=np.float32)
    hue, sat, value = np.asarray(final.convert("RGB").convert("HSV"), dtype=np.float32).transpose(2, 0, 1) / 255
    hi, wi = hue.shape
    y, x = np.mgrid[:hi, :wi].astype(np.float32)
    y /= hi
    x /= wi
    # Hue bands exclude the accents and background belonging to a different colour.
    if word == "red":
        mask = ((hue < .055) | (hue > .96)) * ramp(sat, .35, .55) * (y > .16)
    elif word == "blue":
        mask = ramp(hue, .44, .48) * (1 - ramp(hue, .66, .71)) * ramp(sat, .12, .32)
    elif word == "green":
        mask = ramp(hue, .16, .21) * (1 - ramp(hue, .42, .49)) * ramp(sat, .16, .36)
    elif word == "yellow":
        mask = ramp(hue, .085, .113) * (1 - ramp(hue, .19, .23)) * ramp(sat, .23, .40)
    elif word == "pink":
        mask = ((hue > .87) | (hue < .012)) * ramp(sat, .10, .27) * ramp(y, .41, .52)
    elif word == "purple":
        mask = ramp(hue, .67, .74) * (1 - ramp(hue, .92, .97)) * ramp(sat, .11, .29)
    elif word == "black":
        mask = (1 - ramp(value, .25, .47)) * (1 - ramp(sat, .50, .78)) * (x > .18) * (x < .87)
    elif word == "brown":
        mask = ramp(hue, .02, .043) * (1 - ramp(hue, .096, .123)) * ramp(sat, .26, .46)
    elif word == "white":
        # Cream highlights and cold shadows belong to the two snowy characters.
        # Saturated clothes, ribbons, stars and carrot keep their colours.
        mask = ramp(value, .54, .75) * (1 - ramp(sat, .13, .33)) * (x > .07) * (x < .91) * (y > .14)
    else:
        # For "colour", show the rainbow itself changing, not the brush,
        # clouds, palette or decorations around it.
        shape = Image.new("L", final.size)
        ImageDraw.Draw(shape).polygon(
            [(int(wi * a), int(hi * b)) for a, b in
             [(0.19, .54), (.24, .30), (.37, .19), (.55, .19), (.69, .26), (.79, .44),
              (.79, .55), (.68, .60), (.59, .42), (.44, .39), (.33, .59)]], fill=255
        )
        mask = np.asarray(shape) / 255 * ramp(sat, .31, .53)
    mask = Image.fromarray(np.uint8(np.clip(mask, 0, 1) * 255)).filter(ImageFilter.GaussianBlur(0.65))
    return (np.asarray(mask, dtype=np.float32) / 255) * (pixels[..., 3] > 8)


def blend_neutral(final, word, mask):
    original = np.asarray(final, dtype=np.float32)
    luma = np.asarray(ImageOps.grayscale(final), dtype=np.float32)
    if word == "white":
        depth = 38 + .18 * luma
        neutral = np.stack((depth - 2, depth, depth + 6), axis=-1)
    elif word == "black":
        depth = 138 + .27 * luma
        neutral = np.stack((depth + 5, depth + 3, depth - 1), axis=-1)
    else:
        depth = .72 * luma + 48
        neutral = np.stack((depth + 7, depth + 4, depth), axis=-1)
    changed = original.copy()
    changed[..., :3] += (neutral - original[..., :3]) * mask[..., None]
    return Image.fromarray(np.uint8(np.clip(np.rint(changed), 0, 255)), "RGBA")


def dark_panel(size):
    width, height = size
    y, x = np.mgrid[:height, :width].astype(np.float32)
    glow = np.clip(1 - np.hypot(x / width - .5, y / height - .4) * 1.7, 0, 1)
    grain = np.random.default_rng(0).normal(0, .85, (height, width))
    base = 37 + 15 * glow + grain
    rgb = np.uint8(np.clip(np.stack((base - 2, base, base + 5), axis=-1), 0, 255))
    panel = Image.fromarray(rgb, "RGB").convert("RGBA")
    alpha = Image.new("L", size)
    padding = round(min(size) * .023)
    ImageDraw.Draw(alpha).rounded_rectangle(
        (padding, padding, width - padding - 1, height - padding - 1), radius=width // 10, fill=255
    )
    panel.putalpha(alpha.filter(ImageFilter.GaussianBlur(1.5)))
    return panel


def bake_colour_sheet(atlas, word):
    w, h = atlas.width // 2, atlas.height // 2
    final = atlas.crop((w, h, 2 * w, 2 * h)).convert("RGBA")
    mask = colour_mask(final, word)
    if word != "white":
        atlas.paste(blend_neutral(final, word, mask), (0, 0))
        return atlas

    # White's four stages use the same charcoal ground and aligned silhouettes.
    # Reveal the rabbit before the snowman; leave the ground unchanged.
    snowy = blend_neutral(final, word, mask)
    x = np.arange(w, dtype=np.float32)[None, :] / w
    reveal_left = 1 - ramp(x, .43, .53)
    stages = (
        snowy,
        blend_neutral(final, word, mask * (1 - reveal_left)),
        blend_neutral(final, word, mask * (1 - (.70 + .30 * reveal_left))),
        final,
    )
    background = dark_panel((w, h))
    for index, art in enumerate(stages):
        frame = Image.alpha_composite(background, art)
        atlas.paste(frame, (index % 2 * w, index // 2 * h))
    return atlas


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True, help="Original atlas directory (before the White change)")
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    args.output.mkdir(exist_ok=True)
    for word in WORDS:
        with Image.open(args.source / f"wc_{word}.png") as original:
            baked = bake_colour_sheet(original.convert("RGBA"), word)
        baked.save(args.output / f"wc_{word}.png", optimize=True)


if __name__ == "__main__":
    main()
