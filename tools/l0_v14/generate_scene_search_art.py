"""Generate one continuous Seedream illustration per approved L0 scene."""

import argparse
import base64
import io
import json
import re
import sys
import time
from pathlib import Path
import xml.etree.ElementTree as ET
import zipfile

import requests
from PIL import Image

from build_word_cards_pipeline import load_seedream_config


ROOT = Path(__file__).resolve().parents[2]
BRIEFS = Path(__file__).with_name("scene_search_briefs.json")
OUTPUT = ROOT / "Assets/Level0Assets/Art/Lesson/L0Texture/SceneSearch"
ENUM = ROOT / "Assets/Deer/Scripts/Hotfix/L0Scripts/Runtime/V14/Modular/L0SceneSearchAnswer.cs"
NS = {"s": "http://schemas.openxmlformats.org/spreadsheetml/2006/main"}

STYLE = (
    "Make ONE full-bleed, wide landscape 16:10 scene illustration for a children's "
    "English picture book, eye-level camera, clean rounded 2D silhouettes, soft pencil "
    "texture, warm daylight colors, subtle grounded shadows, foreground/midground/background "
    "in one continuous unified view. Use a generous safe margin, enough space between the "
    "target subjects to point to each one, and place each subject completely in frame and "
    "fully recognizable. No printed words, letters, numbers, UI, spotlights, magnifier, "
    "labels, clue circles, panels, tiles, borders, sprite sheets, or watermarks. "
    "Keep all specified targets in the scene and do not replace a target with an icon."
)


def load_briefs():
    data = json.loads(BRIEFS.read_text(encoding="utf-8"))
    ids = [scene["id"] for scene in data]
    words = [word for scene in data for word in scene["targets"]]
    if len(ids) != len(set(ids)) or len(words) != len(set(words)):
        raise ValueError("Scene IDs and targets must be unique")
    return data


def verify_workbook(scenes, workbook):
    """Use current card type I, not the alternative classifications in L:N."""
    with zipfile.ZipFile(workbook) as package:
        strings = ET.fromstring(package.read("xl/sharedStrings.xml"))
        shared = ["".join(node.text or "" for node in item.findall(".//s:t", NS))
                  for item in strings.findall("s:si", NS)]
        root = ET.fromstring(package.read("xl/worksheets/sheet3.xml"))
    rows = {}
    categories = set()
    for row in root.findall("s:sheetData/s:row", NS):
        cells = {}
        for cell in row.findall("s:c", NS):
            val = cell.find("s:v", NS)
            if val is not None and val.text is not None:
                s = shared[int(val.text)] if cell.get("t") == "s" else val.text
            else:
                s = "".join(node.text or "" for node in cell.findall("s:is//s:t", NS))
            cells[re.match(r"[A-Z]+", cell.attrib["r"]).group()] = s.strip()
        category = cells.get("I", "")
        if category.startswith("\u70b9\u9009\u00b7") or category == "\u996e\u54c1\u70b9\u9009\u00b7\u5012\u5165\u676f\u4e2d":
            rows[cells["A"]] = int(row.attrib["r"])
            categories.add(category)
    words = {word for scene in scenes for word in scene["targets"]}
    if words != rows.keys():
        raise ValueError(f"Workbook coverage differs: missing={rows.keys() - words}, extra={words - rows.keys()}")
    enum = dict(re.findall(r"^\s*(\w+) = (\d+),$", ENUM.read_text(encoding="utf-8"), flags=re.M))
    enum.pop("None")
    expected = {re.sub(r"[^a-zA-Z]+", "", word.title()): str(row) for word, row in rows.items()}
    if enum != expected:
        raise ValueError(f"Enum mapping differs: {enum.items() ^ expected.items()}")
    print(f"Workbook covers {len(rows)} words in {len(categories)} groups; {len(scenes)} distinct scenes.")


def make_prompt(scene):
    details = "; ".join(scene["targets"].values())
    return f"{STYLE}\nComposition: {scene['setting']}\nVisible targets: {details}."


def generate(scene, cfg):
    target = OUTPUT / f"{scene['id']}.png"
    if target.is_file():
        with Image.open(target) as old:
            old.verify()
        return scene["id"], "existing (no request)"

    # Exactly one generation request per missing scene. Do not recycle the word-card
    # generator: it automatically retries and splits/crops a four-frame atlas.
    try:
        response = requests.post(
            cfg["apiUrl"],
            headers={"Authorization": f"Bearer {cfg['apiKey']}"},
            json={
                "model": cfg["model"],
                "prompt": make_prompt(scene),
                "size": cfg.get("size") or "2K",
                "output_format": cfg.get("outputFormat") or "png",
                "background": cfg.get("background") or "transparent",
                "response_format": "b64_json",
                "watermark": False,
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
            return scene["id"], f"failed (HTTP {response.status_code}) {message[:220]}"
        item = response.json()["data"][0]
        if item.get("b64_json"):
            raw = base64.b64decode(item["b64_json"])
        else:
            image_response = requests.get(item["url"], timeout=60)
            image_response.raise_for_status()
            raw = image_response.content
        with Image.open(io.BytesIO(raw)) as image:
            image.load()
            size = image.size
            temp = target.with_suffix(".tmp")
            rgba = image.convert("RGBA")
            opaque = Image.new("RGBA", size, "white")
            Image.alpha_composite(opaque, rgba).convert("RGB").save(temp, format="PNG")
            temp.replace(target)
        return scene["id"], f"generated {size[0]}x{size[1]}"
    except (OSError, requests.RequestException, ValueError, KeyError, IndexError) as exc:
        return scene["id"], f"failed ({type(exc).__name__})"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check-workbook", type=Path)
    parser.add_argument("--generate", action="store_true")
    parser.add_argument("--ids", nargs="+")
    args = parser.parse_args()
    scenes = load_briefs()
    if args.check_workbook:
        verify_workbook(scenes, args.check_workbook)
    if not args.generate:
        return 0
    if not args.ids:
        parser.error("--generate requires explicit --ids to avoid accidental requests")
    selected = set(args.ids)
    if selected - {scene["id"] for scene in scenes}:
        parser.error("unknown scene ID")
    cfg = load_seedream_config()
    if not cfg["apiKey"]:
        parser.error("no Seedream credentials configured")
    OUTPUT.mkdir(exist_ok=True)
    failures = 0
    attempted = False
    for scene in scenes:
        if scene["id"] not in selected:
            continue
        is_new_request = not (OUTPUT / f"{scene['id']}.png").is_file()
        if is_new_request and attempted:
            time.sleep(10)
        ident, status = generate(scene, cfg)
        attempted |= is_new_request
        print(f"{ident}: {status}", flush=True)
        failures += status.startswith("failed")
        if "HTTP 429" in status or "HTTP 401" in status or "HTTP 403" in status:
            print("Stopping remaining requests after service rate limit or authentication failure.", flush=True)
            return 1
    return bool(failures)


if __name__ == "__main__":
    sys.exit(main())
