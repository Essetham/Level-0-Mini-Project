"""Request a board/item art plate per word. Keep raw output separate for review."""

import argparse
import base64
import io
import re
import time
from pathlib import Path

import requests
from PIL import Image

from build_word_cards_pipeline import load_seedream_config

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Level0Assets/Art/Lesson/L0Texture/Counter"
PROOFS = ROOT / "Logs/counter_seedream"
DESIGNS = {
    "one": "A deep indigo night-sky display tray with one centered star-shaped recess; a single golden five-point star.",
    "two": "A mint-green wooden fruit crate with two horizontally arranged apple-shaped wells; a single bright red apple.",
    "three": "A berry-pink bakery tray with three evenly spaced circular wells in one row; a single strawberry cream cupcake.",
    "four": "A turquoise pond tray with exactly four lily-pad berths arranged in a 2x2 grid; a single sunny yellow rubber duck.",
    "five": "A lavender woven berry basket with five strawberry wells, three in the upper row and two centered below; a single strawberry.",
    "six": "An open kraft molded-paper egg carton, viewed nearly straight down; exactly six empty cup-shaped egg wells in a 3-column by 2-row grid, and a single warm ivory egg.",
}
STYLE = (
    "Make one professional 2D game-sprite concept sheet for a premium preschool picture book. "
    "Soft gouache paint with subtle paper grain, restrained rich colors, warmly lit with light from upper left, "
    "crisp readable silhouettes, rounded playful forms, and soft bevel depth. All assets must be isolated on "
    "real transparent background. No text, numbers, legends, arrows, stickers, border or watermark."
)


def as_data_uri(image):
    out = io.BytesIO()
    image.save(out, format="PNG")
    return "data:image/png;base64," + base64.b64encode(out.getvalue()).decode("ascii")


def layout_reference(word):
    board = Image.open(ART / f"{word}_board.png").convert("RGBA")
    item = Image.open(ART / f"{word}_item.png").convert("RGBA")
    plate = Image.new("RGBA", (1600, 750))
    plate.alpha_composite(board, (70, 165))
    plate.alpha_composite(item, (1165, 227))
    return plate


def request_plate(word, cfg):
    reference = [as_data_uri(layout_reference(word))]
    if word != "six" and (PROOFS / "six_raw.png").exists():
        with Image.open(PROOFS / "six_raw.png") as style_ref:
            image = style_ref.convert("RGBA")
            image.thumbnail((1600, 900), Image.Resampling.LANCZOS)
            reference.append(as_data_uri(image))
    prompt = (
        f"{STYLE}\n{DESIGNS[word]}\n"
        "Use image 1 as the composition and exact slot-count guide. If image 2 is present it is the style "
        "reference only, not the subject. Two completely separate sprite silhouettes: wide EMPTY tray on "
        "left 67% of canvas (do NOT fill any well), ONE unmounted loose item on the far right. "
        "Leave generous transparent space between the two and around all edges. Follow the layout of "
        "image 1. Do not attach the item to the tray. Keep all empty wells individually recognizable."
    )
    response = requests.post(
        cfg["apiUrl"],
        headers={"Authorization": f"Bearer {cfg['apiKey']}"},
        json={
            "model": cfg["model"], "prompt": prompt, "image": reference if len(reference) > 1 else reference[0],
            "size": "2K", "output_format": "png", "background": "transparent",
            "response_format": "b64_json", "watermark": False,
        },
        timeout=150,
    )
    if not response.ok:
        try:
            error = response.json().get("error", {})
            message = str(error.get("message", "")).replace(cfg["apiKey"], "[redacted]")
            message = re.sub(r"https?://\S+", "[url]", message)
        except (ValueError, AttributeError):
            message = ""
        raise ValueError(f"HTTP {response.status_code}: {message[:200]}")
    item = response.json()["data"][0]
    if item.get("b64_json"):
        raw = base64.b64decode(item["b64_json"])
    else:
        download = requests.get(item["url"], timeout=60)
        download.raise_for_status()
        raw = download.content
    with Image.open(io.BytesIO(raw)) as image:
        image.load()
        image.convert("RGBA").save(PROOFS / f"{word}_raw.png")
        return image.size


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("words", nargs="+", choices=tuple(DESIGNS))
    args = parser.parse_args()
    cfg = load_seedream_config()
    if not cfg["apiKey"]:
        parser.error("no Seedream credentials configured")
    if len(args.words) != len(set(args.words)):
        parser.error("each word may only be requested once")
    PROOFS.mkdir(exist_ok=True)
    for idx, word in enumerate(args.words):
        if idx:
            time.sleep(10)
        if (PROOFS / f"{word}_raw.png").exists():
            parser.error(f"proof for {word} already exists; will not request it again")
        try:
            print(f"{word}: requesting", flush=True)
            print(f"{word}: generated {request_plate(word, cfg)}", flush=True)
        except ValueError as exc:
            parser.exit(1, f"{word}: {exc}\n")
        except (OSError, requests.RequestException, KeyError, IndexError) as exc:
            parser.exit(1, f"{word}: request failed ({type(exc).__name__}); not retried\n")


if __name__ == "__main__":
    main()
