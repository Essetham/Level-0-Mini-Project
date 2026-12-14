"""Generate reviewed 2x2 animation sheets as a throttled, explicit Seedream batch."""

import argparse
import base64
import io
import json
import re
import time
from pathlib import Path

import requests
from PIL import Image, ImageDraw, ImageFilter, ImageOps

ROOT = Path(__file__).resolve().parents[2]
BRIEFS = Path(__file__).with_name("parallel_word_cards.json")
PROOFS = ROOT / "Logs/parallel_word_cards"
ART = ROOT / "Assets/Level0Assets/Art/Lesson/L0Texture/Parallel"
STYLE = (
    "Create an animation SPRITE SHEET for a premium preschool English picture book. "
    "Soft gouache with subtle paper grain, warm light, clean readable silhouettes and simple rounded forms. "
    "Square canvas in exactly FOUR equal square quadrants in a strict 2-column by 2-row grid. "
    "Chronological order top-left, top-right, bottom-left, bottom-right. "
    "Exactly one full independent frame per quadrant; no fifth panel, lines, decorative borders, labels, "
    "words, letters, drawings over the grid, or watermarks. Give each quadrant at least 8% internal padding. "
    "The unchanged environment and scale must align across the four frames. Animate only the described action. "
    "Use separate framed vignettes on transparent background, each retaining a small readable setting. "
    "Never crop off heads, equipment, hands, or feet or position them at a quadrant edge."
)


def parallel_fields(word, specs):
    source = "open" if word == "close" else word
    if source not in specs:
        return {}
    return {
        "parallelImageAssetPaths": [
            (ART / f"{source}_{variant}.png").relative_to(ROOT).as_posix()
            for variant, _ in specs[source]
        ],
        "reverseParallelFrames": word == "close",
    }


def make_payload(description, cfg):
    return {
        "model": cfg["model"],
        "prompt": f"{STYLE}\n{description}",
        "size": "2K",
        "output_format": "png",
        "background": "transparent",
        "response_format": "b64_json",
        "watermark": False,
    }


def request_sheet(description, cfg):
    response = requests.post(
        cfg["apiUrl"],
        headers={"Authorization": f"Bearer {cfg['apiKey']}"},
        json=make_payload(description, cfg), timeout=150,
    )
    if not response.ok:
        error = response.json().get("error", {}) if response.content else {}
        message = str(error.get("message", "")).replace(cfg["apiKey"], "[redacted]")
        message = re.sub(r"https?://\S+", "[url]", message)
        raise ValueError(f"HTTP {response.status_code}: {message[:180]}")
    data = response.json()["data"][0]
    if data.get("b64_json"):
        return base64.b64decode(data["b64_json"])
    with requests.get(data["url"], timeout=60) as download:
        download.raise_for_status()
        return download.content


def bake(raw):
    with Image.open(io.BytesIO(raw)) as image:
        sheet = image.convert("RGBA")
    out = Image.new("RGBA", (1024, 1024))
    for index in range(4):
        x, y = index % 2, index // 2
        cell = sheet.crop((x * sheet.width // 2, y * sheet.height // 2,
                           (x + 1) * sheet.width // 2, (y + 1) * sheet.height // 2))
        if not cell.getchannel("A").getbbox():
            raise ValueError(f"empty atlas frame {index + 1}")
        out.alpha_composite(ImageOps.pad(cell, (512, 512), Image.Resampling.LANCZOS), (x * 512, y * 512))
    return out


def bake_local_jump_rabbit():
    # The existing rabbit poses face left. Flip them to match the child's jump;
    # place the crouch and landing on the same ground line and raise only the leap.
    with Image.open(ART.parent / "wc_rabbit.png") as source:
        sheet = source.convert("RGBA")
    out = Image.new("RGBA", (1024, 1024))
    sw, sh = sheet.width // 2, sheet.height // 2
    for index, (pose, cx, y, w, h) in enumerate((
        (0, 140, 431, 178, 247), (0, 140, 431, 193, 208),
        (1, 264, 263, 226, 208), (3, 382, 431, 178, 247),
    )):
        x0, y0 = pose % 2 * sw, pose // 2 * sh
        rabbit = ImageOps.mirror(sheet.crop((x0, y0, x0 + sw, y0 + sh)))
        rabbit = rabbit.crop(rabbit.getchannel("A").getbbox()).resize((w, h), Image.Resampling.LANCZOS)
        floor = Image.new("RGBA", (512, 512))
        draw = ImageDraw.Draw(floor)
        draw.ellipse((29, 379, 483, 466), fill="#d9dda9")
        draw.ellipse((42, 385, 470, 452), fill="#e5e8b9")
        floor = floor.filter(ImageFilter.GaussianBlur(4))
        draw = ImageDraw.Draw(floor)
        shade = 46 if index == 2 else 76
        draw.ellipse((cx - 63, 423, cx + 63, 443), fill=(107, 103, 56, shade))
        draw.rounded_rectangle((224, 405, 286, 430), radius=12, fill="#a56f47")
        draw.line((234, 412, 271, 412), fill="#cc9a6e", width=3)
        draw.ellipse((273, 407, 287, 429), fill="#d6ab83")
        floor.alpha_composite(rabbit, (cx - w // 2, y - h))
        out.alpha_composite(floor, (index % 2 * 512, index // 2 * 512))
    return out


def install_reviewed(specs, local_rabbit):
    PROOFS.mkdir(exist_ok=True)
    items = {}
    for word, variants in specs.items():
        for variant, _ in variants:
            name = f"{word}_{variant}"
            if name == "jump_rabbit" and local_rabbit:
                items[name] = bake_local_jump_rabbit()
            else:
                with Image.open(PROOFS / f"{name}.png") as image:
                    items[name] = image.convert("RGBA")
    ART.mkdir(exist_ok=True)
    gallery = Image.new("RGB", (1180, ((len(items) + 3) // 4) * 310), "#f3eadc")
    draw = ImageDraw.Draw(gallery)
    for index, (name, image) in enumerate(items.items()):
        image.save(ART / f"{name}.png")
        thumb = image.resize((279, 279), Image.Resampling.LANCZOS)
        x, y = index % 4 * 295 + 8, index // 4 * 310 + 7
        draw.text((x, y), name, fill="#33281d")
        gallery.paste(thumb, (x, y + 19), thumb)
    gallery.save(PROOFS / "review.png")


def main():
    specs = json.loads(BRIEFS.read_text(encoding="utf-8"))
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("words", nargs="*")
    parser.add_argument("--install", action="store_true")
    parser.add_argument("--local-rabbit", action="store_true")
    args = parser.parse_args()
    if args.install:
        if args.words:
            parser.error("--install does not take words")
        install_reviewed(specs, args.local_rabbit)
        return
    if not args.words or any(word not in specs for word in args.words):
        parser.error(f"select at least one word from: {', '.join(specs)}")
    from build_word_cards_pipeline import load_seedream_config

    cfg = load_seedream_config()
    if not cfg["apiKey"]:
        parser.error("no Seedream credentials configured")
    PROOFS.mkdir(exist_ok=True)
    attempted = False
    for word in dict.fromkeys(args.words):
        for variant, desc in specs[word]:
            target = PROOFS / f"{word}_{variant}.png"
            if target.exists():
                print(f"{target.stem}: exists; skipped", flush=True)
                continue
            if attempted:
                time.sleep(10)
            attempted = True
            try:
                print(f"{target.stem}: requesting", flush=True)
                raw = request_sheet(desc, cfg)
                raw_path = target.with_name(target.stem + "_raw.png")
                raw_path.write_bytes(raw)
                baked = bake(raw)
                temp = target.with_suffix(".tmp")
                baked.save(temp, format="PNG")
                temp.replace(target)
                print(f"{target.stem}: prepared", flush=True)
            except ValueError as exc:
                parser.exit(1, f"{target.stem}: {exc}\n")
            except (OSError, requests.RequestException, KeyError, IndexError) as exc:
                parser.exit(1, f"{target.stem}: {type(exc).__name__}; no retry\n")


if __name__ == "__main__":
    main()
