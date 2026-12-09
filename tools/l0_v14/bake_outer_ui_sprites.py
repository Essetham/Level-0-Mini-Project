"""Bake/extract outer Level 0 UI sprites from the HTML 1.4 reference.

Outputs 2x transparent PNGs to Assets/Level 0 Assets/Art/HtmlSprites/outer
and replaces the three Unit 1 story posters with the exact images embedded in
Vala L0 1.4.html.
"""
import base64
import io
import json
import math
import os
import re
import subprocess
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "Assets" / "Level 0 Assets"
OUT = ASSETS / "Art" / "HtmlSprites" / "outer"
POSTERS = ASSETS / "Art" / "Generated" / "Posters"
V14 = ASSETS / "Art" / "FromV14"
HTML = Path(r"C:/Users/wo4su/Downloads/L0 Demo HTML/Vala L0 1.4.html")
BOOK_SHOT = ROOT / "Logs" / "book_diff" / "html_book.png"
S = 2


def rgba(c):
    return c if len(c) == 4 else (*c, 255)


def hexcol(s, a=255):
    s = s.lstrip('#')
    return tuple(int(s[i:i+2], 16) for i in (0, 2, 4)) + (a,)


def gradient(size, top, bottom):
    w, h = size
    im = Image.new('RGBA', size)
    d = ImageDraw.Draw(im)
    for y in range(h):
        t = y / max(1, h - 1)
        d.line([(0, y), (w, y)], fill=tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(4)))
    return im


def rounded_mask(size, radius):
    m = Image.new('L', size, 0)
    d = ImageDraw.Draw(m)
    d.rounded_rectangle([0, 0, size[0]-1, size[1]-1], radius=radius, fill=255)
    return m


def panel(name, logical, radius, fill, border=None, border_w=1, bottom=None, bottom_h=0,
          shadow=(0, 3, 7, (66, 78, 52, 40)), pad=12, border9=None):
    """Rasterise a rounded panel at 2x, including a transparent shadow pad."""
    w, h = int(logical[0]*S), int(logical[1]*S)
    r = int(radius*S)
    if isinstance(fill, tuple) and len(fill) == 2 and isinstance(fill[0], tuple):
        base = gradient((w, h), fill[0], fill[1])
    else:
        base = Image.new('RGBA', (w, h), rgba(fill))
    d = ImageDraw.Draw(base)
    if bottom and bottom_h:
        bh = int(bottom_h*S)
        d.rounded_rectangle([0, h-bh, w-1, h-1], radius=r, fill=rgba(bottom))
        d.rectangle([0, h-bh, w-1, h-bh//2], fill=rgba(bottom))
    if border:
        bw = max(1, int(round(border_w*S)))
        d.rounded_rectangle([bw//2, bw//2, w-1-bw//2, h-1-bw//2], radius=max(1, r-bw//2), outline=rgba(border), width=bw)
    clipped = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    clipped.paste(base, (0, 0), rounded_mask((w, h), r))

    pp = int(pad*S)
    canvas = Image.new('RGBA', (w+pp*2, h+pp*2), (0, 0, 0, 0))
    if shadow:
        dx, dy, blur, col = shadow
        sh = Image.new('RGBA', canvas.size, (0, 0, 0, 0))
        sd = ImageDraw.Draw(sh)
        sd.rounded_rectangle([pp+int(dx*S), pp+int(dy*S), pp+w-1+int(dx*S), pp+h-1+int(dy*S)], radius=r, fill=rgba(col))
        sh = sh.filter(ImageFilter.GaussianBlur(max(1, int(blur*S))))
        canvas.alpha_composite(sh)
    canvas.alpha_composite(clipped, (pp, pp))
    canvas.save(OUT / name)
    entry = {'file': name, 'w': canvas.width, 'h': canvas.height, 'pad': pp}
    if border9:
        entry['border'] = [int(v*S)+pp for v in border9]
    return entry


def circle_button():
    logical = 66
    pad = int(2*S)
    w = logical*S
    canvas = Image.new('RGBA', (w+pad*2, w+pad*2), (0, 0, 0, 0))
    sh = Image.new('RGBA', canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(sh)
    d.ellipse([pad+3, pad+9, pad+w-1+3, pad+w-1+9], fill=(92, 78, 43, 55))
    canvas.alpha_composite(sh.filter(ImageFilter.GaussianBlur(10)))
    d = ImageDraw.Draw(canvas)
    box = [pad+2, pad+2, pad+w-3, pad+w-3]
    d.ellipse(box, fill=hexcol('#fffdf4'), outline=hexcol('#d8b948'), width=5)
    ib = 9
    d.ellipse([box[0]+ib, box[1]+ib, box[2]-ib, box[3]-ib], outline=hexcol('#f0d47a', 210), width=3)
    canvas.save(OUT / 'back_circle.png')
    return {'file': 'back_circle.png', 'w': canvas.width, 'h': canvas.height, 'pad': pad}


def page_tab(name, flip=False):
    logical = (48, 66)
    pad = int(2*S)
    w, h = logical[0]*S, logical[1]*S
    canvas = Image.new('RGBA', (w+pad*2, h+pad*2), (0, 0, 0, 0))
    sh = Image.new('RGBA', canvas.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(sh)
    x0 = pad + (-12 if not flip else 0)
    d.rounded_rectangle([x0, pad+5, x0+w, pad+h+5], radius=32*S//2, fill=(70, 72, 48, 42))
    canvas.alpha_composite(sh.filter(ImageFilter.GaussianBlur(8)))
    body = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    bd = ImageDraw.Draw(body)
    # A wide rounded capsule clipped by the screen edge reads as the HTML half-disc tab.
    bd.rounded_rectangle([-34*S if not flip else 0, 0, w-1 + (34*S if flip else 0), h-1], radius=32*S//2,
                         fill=hexcol('#fffdf4'), outline=hexcol('#dfe4d1'), width=2*S)
    canvas.alpha_composite(body, (pad, pad))
    canvas.save(OUT / name)
    return {'file': name, 'w': canvas.width, 'h': canvas.height, 'pad': pad}


def extract_inline_data_url(var):
    src = HTML.read_text(encoding='utf-8', errors='replace')
    m = re.search(r'[,\s]%s\s*=\s*"data:image/[a-z0-9.+-]+;base64,([A-Za-z0-9+/=]+)"' % re.escape(var), src)
    if not m:
        raise RuntimeError('inline data url not found for ' + var)
    return base64.b64decode(m.group(1))


def extract_story_posters():
    """Use the exact v1.4 Unit 1 card artwork variables p_, N_, Z_."""
    mapping = [
        ('p_', 'story_luna_01.png'),
        ('N_', 'story_luna_02.png'),
        ('Z_', 'story_luna_03.png'),
    ]
    for src, dst in mapping:
        im = Image.open(io.BytesIO(extract_inline_data_url(src))).convert('RGB')
        if im.size != (480, 720):
            im = im.resize((480, 720), Image.Resampling.LANCZOS)
        im.save(POSTERS / dst)
        print('poster', dst, '<-', src)


def extract_data_url(var):
    src = HTML.read_text(encoding='utf-8', errors='replace')
    m = re.search(r'\b%s\s*=\s*new URL\("data:image/([a-z0-9.+-]+);base64,([A-Za-z0-9+/=\s]+?)"' % re.escape(var), src)
    if not m:
        raise RuntimeError('data url not found for ' + var)
    return base64.b64decode(re.sub(r'\s+', '', m.group(2)))


def draw_lockplate(im):
    """Approximate the HTML parcel-star-slot SVG on the native 1429x1101 shell."""
    out = im.convert('RGBA').copy()
    # Work in an oversized local layer, then rotate/skew imperceptibly like the SVG matrix.
    layer = Image.new('RGBA', out.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    cx, cy = 778, 785
    def rect(x, y, w, h, r, fill, outline=None, width=1):
        d.rounded_rectangle([cx+x, cy+y, cx+x+w, cy+y+h], radius=r, fill=fill, outline=outline, width=width)
    # contact shadow
    sh = Image.new('RGBA', out.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    sd.rounded_rectangle([cx-36, cy-72, cx+43, cy+82], radius=20, fill=(76, 45, 27, 82))
    sh = sh.filter(ImageFilter.GaussianBlur(6))
    out.alpha_composite(sh, (5, 8))
    rect(-40, -77, 79, 153, 19, (188, 111, 75, 255), (151, 94, 67, 255), 3)
    rect(-32, -69, 63, 137, 13, (177, 82, 63, 255), (152, 75, 58, 255), 2)
    # highlight lip
    d.line([(cx-34, cy-57), (cx-34, cy-64), (cx-28, cy-71), (cx+17, cy-71)], fill=(255, 238, 203, 220), width=3)
    rect(-17, -51, 34, 103, 10, (208, 144, 98, 255), (135, 73, 52, 255), 2)
    rect(-10, -45, 20, 91, 5, (41, 25, 23, 255), None, 1)
    d.line([(cx+13, cy-38), (cx+13, cy+40)], fill=(255, 213, 162, 190), width=3)
    d.ellipse([cx-4, cy-65, cx+5, cy-56], fill=(233, 183, 136, 255), outline=(139, 72, 53, 255), width=2)
    d.ellipse([cx-4, cy+55, cx+5, cy+64], fill=(233, 183, 136, 255), outline=(139, 72, 53, 255), width=2)
    out.alpha_composite(layer)
    return out


def extract_parcels(entries):
    data = extract_data_url('pl')
    tmp = OUT / '_parcel_shell_source.png'
    tmp.write_bytes(data)
    shell = Image.open(tmp).convert('RGBA')
    shell.save(OUT / 'parcel_sealed_box.png')
    entries['parcel_sealed_box'] = {'file': 'parcel_sealed_box.png', 'w': shell.width, 'h': shell.height, 'pad': 0}
    locked = draw_lockplate(shell)
    locked.save(OUT / 'parcel_locked_box.png')
    entries['parcel_locked_box'] = {'file': 'parcel_locked_box.png', 'w': locked.width, 'h': locked.height, 'pad': 0}
    tmp.unlink(missing_ok=True)
    print('parcel boxes', shell.size)


def crop_feature(name, box):
    """Crop a transparent HTML inline-SVG feature illustration and remove only the flat card backdrop."""
    im = Image.open(BOOK_SHOT).convert('RGBA').crop(tuple(map(round, box)))
    pix = im.load()
    w, h = im.size
    # Edge backdrop is the warm card colour. Key only colours very close to the corners,
    # preserving the stronger illustration strokes and fills inside.
    samples = [pix[0, 0], pix[w-1, 0], pix[0, h-1], pix[w-1, h-1]]
    bg = tuple(sum(c[i] for c in samples)//4 for i in range(3))
    alpha = Image.new('L', im.size, 255)
    ap = alpha.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = pix[x, y]
            dist = math.sqrt((r-bg[0])**2 + (g-bg[1])**2 + (b-bg[2])**2)
            if dist < 7:
                ap[x, y] = 0
            elif dist < 18:
                ap[x, y] = int(255 * (dist-7) / 11)
    alpha = alpha.filter(ImageFilter.GaussianBlur(0.7))
    im.putalpha(Image.composite(alpha, im.getchannel('A'), alpha))
    bbox = im.getchannel('A').getbbox()
    if bbox:
        margin = 4
        bbox = (max(0, bbox[0]-margin), max(0, bbox[1]-margin), min(w, bbox[2]+margin), min(h, bbox[3]+margin))
        im = im.crop(bbox)
        w, h = im.size
    im = im.resize((w*S, h*S), Image.Resampling.LANCZOS)
    im.save(OUT / name)
    return {'file': name, 'w': im.width, 'h': im.height, 'pad': 0}


def capture_feature_art():
    """Render the two inline SVG scenes with transparent backgrounds through Edge CDP."""
    script = Path(__file__).with_name('capture_outer_vector_art.mjs')
    if not script.exists():
        return False
    try:
        result = subprocess.run(['node', str(script)], cwd=str(ROOT), timeout=45,
                                stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True)
        print(result.stdout.strip())
        return result.returncode == 0 and (OUT / 'mini_world_art.png').exists() and (OUT / 'theater_art.png').exists()
    except Exception as exc:
        print('vector capture failed, falling back to screenshot crop:', exc)
        return False


def png_entry(name):
    im = Image.open(OUT / name)
    return {'file': name, 'w': im.width, 'h': im.height, 'pad': 0}


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    POSTERS.mkdir(parents=True, exist_ok=True)
    extract_story_posters()

    entries = {}
    entries['back_circle'] = circle_button()
    entries['stat_pill'] = panel('stat_pill.png', (156, 66), 33,
        ((255, 247, 218, 255), (242, 226, 174, 255)), hexcol('#d9ba4c'), 1.4,
        shadow=(0, 3, 7, (104, 83, 39, 48)), pad=2, border9=(42, 26, 42, 26))
    entries['card_frame'] = panel('card_frame.png', (140, 140), 16,
        hexcol('#f3efdc'), hexcol('#dce2cf'), 1.5, hexcol('#cdd6bc'), 3.2,
        shadow=(0, 3.6, 5, (98, 116, 82, 55)), pad=12, border9=(28, 24, 28, 24))
    entries['card_frame_gold'] = panel('card_frame_gold.png', (140, 140), 16,
        ((255, 253, 242, 255), (252, 246, 226, 255)), hexcol('#d9ba4c'), 2.2, hexcol('#d9ba4c', 170), 2.3,
        shadow=(0, 4, 8, (149, 114, 33, 62)), pad=13, border9=(28, 24, 28, 24))
    entries['lock_pill'] = panel('lock_pill.png', (76, 32), 16,
        hexcol('#fffef5'), hexcol('#dde2d1'), 1.2,
        shadow=(0, 2, 3, (83, 93, 66, 35)), pad=2, border9=(20, 14, 20, 14))
    entries['lang_track'] = panel('lang_track.png', (144, 44), 22,
        ((232, 235, 219, 255), (214, 222, 202, 255)), hexcol('#f9f8ec'), 1.1,
        shadow=(0, 2, 3, (80, 95, 68, 28)), pad=2, border9=(24, 16, 24, 16))
    entries['lang_thumb'] = panel('lang_thumb.png', (70, 34), 17,
        ((255, 254, 246, 255), (246, 241, 222, 255)), hexcol('#fffef8'), 1,
        bottom=hexcol('#d7decb'), bottom_h=1.8,
        shadow=(0, 2.5, 3, (67, 83, 59, 58)), pad=2, border9=(20, 14, 20, 14))
    entries['go_btn'] = panel('go_btn.png', (164, 58), 18,
        ((143, 174, 111, 255), (105, 143, 83, 255)), hexcol('#78965f'), 1.2,
        bottom=hexcol('#587453'), bottom_h=5,
        shadow=(0, 5, 7, (52, 80, 50, 70)), pad=2, border9=(30, 20, 30, 20))
    entries['page_tab_left'] = page_tab('page_tab_left.png', False)
    entries['page_tab_right'] = page_tab('page_tab_right.png', True)

    extract_parcels(entries)
    if capture_feature_art():
        entries['mini_world_art'] = png_entry('mini_world_art.png')
        entries['theater_art'] = png_entry('theater_art.png')
    else:
        entries['mini_world_art'] = crop_feature('mini_world_art.png', (63.4, 569.7, 503.1, 700.5))
        entries['theater_art'] = crop_feature('theater_art.png', (520.9, 569.7, 960.6, 700.5))

    manifest = {'entries': [dict(name=k, **v) for k, v in entries.items()]}
    with open(OUT / 'manifest.json', 'w', encoding='utf-8') as f:
        json.dump(manifest, f, ensure_ascii=False, indent=1)
    print('baked', len(entries), 'outer sprites to', OUT)


if __name__ == '__main__':
    main()

