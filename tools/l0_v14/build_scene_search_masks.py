"""Bake authored silhouettes over the frozen scene-art composition.

Pass the workbook to populate the Chinese glosses from its teaching-meaning
column. Polygon source coordinates are in the four-up 1120x730 art proofs.
A shape can have multiple islands separated by '|', holes with '!', and
ellipses specified as 'e:x0,y0 x1,y1'.
"""

import argparse
import json
import math
import re
import zipfile
from pathlib import Path
from xml.etree import ElementTree as ET

from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Assets/Level0Assets/Art/Lesson/L0Texture/SceneSearch"
HOTSPOTS = ROOT / "Assets/Level0Assets/Data/SceneSearch/scene_search_hotspots.json"
SILHOUETTES = Path(__file__).with_name("scene_search_silhouettes.json")
FONT = ROOT / "Assets/_Art/Font/ChillRoundGothic_Medium.ttf"
NS = {"s": "http://schemas.openxmlformats.org/spreadsheetml/2006/main"}
TILE_W, TILE_H = 384, 240


def teaching_names(workbook):
    with zipfile.ZipFile(workbook) as package:
        strings = ET.fromstring(package.read("xl/sharedStrings.xml"))
        shared = ["".join(node.text or "" for node in item.findall(".//s:t", NS))
                  for item in strings.findall("s:si", NS)]
        sheet = ET.fromstring(package.read("xl/worksheets/sheet3.xml"))
    result = {}
    for row in sheet.findall("s:sheetData/s:row", NS):
        cells = {}
        for node in row.findall("s:c", NS):
            column = re.match(r"[A-Z]+", node.get("r")).group()
            if column not in {"A", "C", "I"}:
                continue
            value = node.findtext("s:v", default="", namespaces=NS)
            if value and node.get("t") == "s":
                value = shared[int(value)]
            if node.get("t") == "inlineStr":
                value = "".join(text.text or "" for text in node.findall("s:is//s:t", NS))
            cells[column] = value.strip()
        category = cells.get("I", "")
        if category.startswith("\u70b9\u9009\u00b7") or category == "\u996e\u54c1\u70b9\u9009\u00b7\u5012\u5165\u676f\u4e2d":
            name, meaning = cells["A"], cells["C"]
            if not meaning or name in result:
                raise ValueError(f"Missing or duplicate workbook entry: {name}")
            result[name] = meaning
    return result


def smooth_corners(points, corner=0.14):
    for idx, end in enumerate(points):
        start = points[idx - 1]
        yield (start[0] + (end[0] - start[0]) * corner,
               start[1] + (end[1] - start[1]) * corner)
        yield (end[0] + (start[0] - end[0]) * corner,
               end[1] + (start[1] - end[1]) * corner)


def mask_from_paths(lines, origin, proof_size, size):
    scale = 3
    w, h = size
    out = Image.new("L", (w * scale, h * scale))
    draw = ImageDraw.Draw(out)
    for path in lines.split("|"):
        remove = path.startswith("!")
        path = path.removeprefix("!")
        oval = path.startswith("e:")
        knots = [tuple(map(int, p.split(","))) for p in path.removeprefix("e:").split()]
        points = [((x - origin[0]) / proof_size[0] * w * scale,
                   (y - origin[1]) / proof_size[1] * h * scale) for x, y in knots]
        if oval:
            draw.ellipse((*points[0], *points[1]), fill=0 if remove else 255)
        else:
            draw.polygon(list(smooth_corners(points)), fill=0 if remove else 255)
    return out.resize(size, Image.Resampling.LANCZOS)


def atlas_mask(sprites):
    count = len(sprites)
    cols = math.ceil(math.sqrt(count))
    rows = math.ceil(count / cols)
    alpha = Image.new("L", (cols * TILE_W, rows * TILE_H))
    for idx, mask in enumerate(sprites):
        alpha.paste(mask, ((idx % cols) * TILE_W, (rows - 1 - idx // cols) * TILE_H))
    out = Image.new("RGBA", alpha.size, "white")
    out.putalpha(alpha)
    return out


def render_scene_board(scene, image, masks, output):
    title_font = ImageFont.truetype(str(FONT), 30)
    label_font = ImageFont.truetype(str(FONT), 16)
    cols = 4
    art_x, art_y = 20, 64
    art_w, art_h = image.size
    rows = math.ceil(len(masks) / cols)
    width, height = 1110, art_y + art_h + 30 + rows * 151
    card = Image.new("RGB", (width, height), "#f4ecd9")
    marks = Image.new("L", image.size)
    for mask in masks:
        mask = mask.resize(image.size, Image.Resampling.BILINEAR)
        edge = ImageChops.subtract(mask.filter(ImageFilter.MaxFilter(5)), mask.filter(ImageFilter.MinFilter(3)))
        marks = ImageChops.lighter(marks, edge)
    photo = image.copy()
    photo.paste("#ffe360", (0, 0, art_w, art_h), marks)
    card.paste(photo, (art_x, art_y))
    draw = ImageDraw.Draw(card)
    draw.text((art_x, 22), scene["title"], font=title_font, fill="#322614")
    for index, target in enumerate(scene["targets"]):
        tx = art_x + target["x"] * art_w
        ty = art_y + (1 - target["y"]) * art_h
        draw.ellipse((tx - 9, ty - 9, tx + 9, ty + 9), fill="#3e2914", outline="#fff0a3", width=1)
        draw.text((tx, ty), str(index + 1), font=label_font, fill="#fff2bb", anchor="mm")
        x = art_x + art_w + 24
        draw.text((x, art_y + 25 * index), f'{index + 1:02d}  {target["label"]} / {target["zh"]}',
                  font=label_font, fill="#412b18")
        x = (index % cols) * 270 + 20
        y = art_y + art_h + 25 + (index // cols) * 151
        draw.rounded_rectangle((x, y, x + 255, y + 137), radius=12, fill="#e4d6bc")
        alpha = masks[index].resize(image.size, Image.Resampling.BILINEAR)
        cutout = image.copy().convert("RGBA")
        cutout.putalpha(alpha)
        cutout = cutout.crop(alpha.getbbox())
        cutout.thumbnail((224, 104), Image.Resampling.LANCZOS)
        card.paste(cutout, (x + (255 - cutout.width) // 2, y + (104 - cutout.height) // 2), cutout)
        draw.text((x + 127, y + 120), f'{index + 1:02d}  {target["label"]} / {target["zh"]}',
                  font=label_font, fill="#412b18", anchor="mm")
    card.save(output / f'{scene["id"]}.png')
    return card


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--workbook", type=Path)
    parser.add_argument("--review", type=Path, required=True)
    args = parser.parse_args()
    original = HOTSPOTS.read_text(encoding="utf-8")
    data = json.loads(original)
    shapes = json.loads(SILHOUETTES.read_text(encoding="utf-8"))
    names = teaching_names(args.workbook) if args.workbook else {}
    targets = {target["label"] for scene in data["scenes"] for target in scene["targets"]}
    if args.workbook and set(names) != targets:
        raise ValueError(f"Workbook coverage differs: {set(names) ^ targets}")
    if {scene["id"] for scene in data["scenes"]} != set(shapes):
        raise ValueError("Silhouette scene list does not match hotspots")
    args.review.mkdir(exist_ok=True)
    (ART / "Masks").mkdir(exist_ok=True)
    atlas_count = 0
    bounds_issues = []
    gallery = []
    for idx, scene in enumerate(data["scenes"]):
        name = scene["id"]
        paths = shapes[name]
        if {target["label"] for target in scene["targets"]} != set(paths):
            raise ValueError(f"{name}: one silhouette is required for each target")
        with Image.open(ART / f"{name}.png") as source:
            image = source.convert("RGB")
            image.thumbnail((544, 335), Image.Resampling.LANCZOS)
        origin = ((idx % 2) * 560 + 8, ((idx // 2) % 2) * 365 + 22)
        masks = []
        combined = Image.new("L", (TILE_W, TILE_H))
        for target in scene["targets"]:
            label = target["label"]
            if label in names:
                target["zh"] = names[label]
            if not target.get("zh"):
                raise ValueError(f"{name}/{label}: missing Chinese gloss")
            mask = mask_from_paths(paths[label], origin, image.size, (TILE_W, TILE_H))
            if not mask.getbbox():
                raise ValueError(f"{name}/{label}: empty silhouette")
            x = int(target["x"] * TILE_W)
            y = int((1 - target["y"]) * TILE_H)
            if mask.getpixel((x, y)) < 100:
                bounds_issues.append(f"{name}/{label}")
            combined = ImageChops.lighter(combined, mask)
            masks.append(mask)
        atlas_mask([combined, *masks]).save(ART / "Masks" / f"{name}.png", optimize=True)
        gallery.append(render_scene_board(scene, image, masks, args.review))
        atlas_count += 1
    for start in range(0, len(gallery), 6):
        tiles = gallery[start:start + 6]
        for tile in tiles:
            tile.thumbnail((740, 570))
        cols = 2
        board = Image.new("RGB", (cols * 760, math.ceil(len(tiles) / cols) * 588), "#fcf7eb")
        for i, tile in enumerate(tiles):
            board.paste(tile, (i % cols * 760 + 10, i // cols * 588 + 10))
        board.save(args.review / f"overview_{start // 6 + 1:02d}.png")
    if names:
        lines = iter(
            json.dumps(target, ensure_ascii=False, separators=(", ", ": "))
            for scene in data["scenes"] for target in scene["targets"]
        )
        edited, count = re.subn(r'\{"answer": [^\r\n}]+\}', lambda _: next(lines), original)
        if count != len(targets) or json.loads(edited) != data:
            raise ValueError("Unable to update bilingual glosses without changing unrelated JSON")
        HOTSPOTS.write_text(edited, encoding="utf-8", newline="\n")
    print(f"{atlas_count} mask atlases, {len(targets)} individual silhouettes.")
    if bounds_issues:
        print("Review hotspot center outside silhouette:", ", ".join(bounds_issues))


if __name__ == "__main__":
    main()
