"""Extract Level 0 v1.4 content (audio, images, story text) from the single-file HTML build.

Outputs:
  Assets/Level 0 Assets/Audio/FromV14/*.mp3|wav
  Assets/Level 0 Assets/Art/FromV14/*.webp|png|jpg|mp4
  Assets/Level 0 Assets/Data/FromV14/*.json
"""
import base64
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ASSETS = os.path.join(ROOT, "Assets", "Level 0 Assets")
AUDIO_DIR = os.path.join(ASSETS, "Audio", "FromV14")
ART_DIR = os.path.join(ASSETS, "Art", "FromV14")
DATA_DIR = os.path.join(ASSETS, "Data", "FromV14")

DEFAULT_HTML = r"C:/Users/wo4su/Downloads/L0 Demo HTML/Vala L0 1.4.html"


def safe(name):
    return re.sub(r"[^A-Za-z0-9_.:-]+", "_", name).replace(":", "_")


def read_html(path):
    with open(path, encoding="utf-8", errors="replace") as f:
        return f.read()


# ---------------------------------------------------------------- JS literal
def parse_js_literal(src, start):
    """Parse a JS object/array literal starting at src[start]. Returns (value, end)."""
    i = start
    n = len(src)

    def ws():
        nonlocal i
        while i < n and src[i] in " \t\r\n":
            i += 1

    def string():
        nonlocal i
        quote = src[i]
        i += 1
        out = []
        while i < n:
            c = src[i]
            if c == "\\":
                nxt = src[i + 1]
                mapping = {"n": "\n", "t": "\t", "r": "\r", "b": "\b", "f": "\f",
                           "u": None, "\\": "\\", "/": "/", "'": "'", '"': '"'}
                if nxt == "u":
                    out.append(chr(int(src[i + 2:i + 6], 16)))
                    i += 6
                    continue
                out.append(mapping.get(nxt, nxt))
                i += 2
                continue
            if c == quote:
                i += 1
                return "".join(out)
            out.append(c)
            i += 1
        raise ValueError("unterminated string")

    def value():
        nonlocal i
        ws()
        c = src[i]
        if c == "{":
            i += 1
            obj = {}
            while True:
                ws()
                if src[i] == "}":
                    i += 1
                    return obj
                if src[i] in "'\"":
                    key = string()
                else:
                    m = re.match(r"[A-Za-z_$][\w$]*", src[i:])
                    key = m.group(0)
                    i += len(key)
                ws()
                assert src[i] == ":"
                i += 1
                obj[key] = value()
                ws()
                if src[i] == ",":
                    i += 1
                elif src[i] == "}":
                    i += 1
                    return obj
                else:
                    raise ValueError("bad object at %d" % i)
        if c == "[":
            i += 1
            arr = []
            while True:
                ws()
                if src[i] == "]":
                    i += 1
                    return arr
                arr.append(value())
                ws()
                if src[i] == ",":
                    i += 1
                elif src[i] == "]":
                    i += 1
                    return arr
                else:
                    raise ValueError("bad array at %d" % i)
        if c in "'\"":
            return string()
        m = re.match(r"-?\d+(\.\d+)?([eE][+-]?\d+)?", src[i:])
        if m:
            i += len(m.group(0))
            txt = m.group(0)
            return float(txt) if ("." in txt or "e" in txt.lower()) else int(txt)
        for word, val in (("true", True), ("false", False), ("null", None), ("undefined", None)):
            if src.startswith(word, i):
                i += len(word)
                return val
        raise ValueError("bad value at %d: %r" % (i, src[i:i + 30]))

    return value(), i


# ---------------------------------------------------------------- story text
HELPERS = {
    "WB": (0, 0, 1),   # id, en, zh
    "W2": (0, 0, 1),   # id, en, zh
    "FI": (0, None, 0),  # id, zh
    "MC": (0, None, 0),  # id, zh
    "_C": (0, 0, None),  # id, en
    "wg": (0, 0, None),  # id, en
    "zV": (0, None, None),
    "vQ": (0, 0, 1),   # id, en, zh (relay lines; runtime prefixes relay-)
}


def extract_lines(src):
    lines = {}

    def add(pid, en=None, zh=None, pos=0):
        rec = lines.setdefault(pid, {"id": pid, "en": "", "zh": "", "pos": pos})
        if en and not rec["en"]:
            rec["en"] = en
        if zh and not rec["zh"]:
            rec["zh"] = zh
        rec["pos"] = min(rec["pos"], pos) if rec["pos"] else pos

    # literal {id:"x",en:"..",zh:".."}
    for m in re.finditer(r'\{id:"([^"]+)"((?:,(?:en|zh|title|titleEn|titleZh):"[^"]*")*)\}', src):
        pid = m.group(1)
        fields = dict(re.findall(r'(en|zh|title|titleEn|titleZh):"([^"]*)"', m.group(2)))
        add(pid, fields.get("en") or fields.get("titleEn"), fields.get("zh") or fields.get("titleZh"), m.start())

    for name, (i_id, i_en, i_zh) in HELPERS.items():
        pat = re.compile(r'\b%s\(\s*"([^"]+)"' % name)
        for m in pat.finditer(src):
            pid = m.group(1)
            if not re.search(r'^[A-Za-z][A-Za-z0-9_\-:]{1,40}$', pid):
                continue
            i = m.end()
            args = []
            for _ in range(3):
                mm = re.match(r'\s*,\s*"((?:[^"\\]|\\.)*)"', src[i:])
                if not mm:
                    break
                args.append(mm.group(1).replace('\\"', '"'))
                i += mm.end()
            en = args[i_en] if i_en is not None and i_en < len(args) else None
            zh = args[i_zh] if i_zh is not None and i_zh < len(args) else None
            add(pid, en, zh, m.start())
    return lines


PREFIX_GROUPS = [
    ("lesson1", ("wake-", "s0", "s1")),
    ("lesson2", ("bedtime-",)),
    ("story3", ("relay-",)),
    ("miniworld", ("l3-",)),
    ("words", ("word",)),
]


def group_lines(lines):
    out = {"lesson1": [], "lesson2": [], "story3": [], "miniworld": [], "words": [], "other": []}
    for rec in sorted(lines.values(), key=lambda r: r["pos"]):
        pid = rec["id"]
        placed = False
        for group, prefixes in PREFIX_GROUPS:
            if pid.startswith(prefixes):
                out[group].append({"id": pid, "en": rec["en"], "zh": rec["zh"]})
                placed = True
                break
        if not placed:
            out["other"].append({"id": pid, "en": rec["en"], "zh": rec["zh"]})
    return out


# ---------------------------------------------------------------- main
def main():
    html = sys.argv[1] if len(sys.argv) > 1 else DEFAULT_HTML
    os.makedirs(AUDIO_DIR, exist_ok=True)
    os.makedirs(ART_DIR, exist_ok=True)
    os.makedirs(DATA_DIR, exist_ok=True)
    src = read_html(html)
    print("html chars:", len(src))

    # ---- globals (audio maps)
    globals_out = {}
    for m in re.finditer(r"window\.(__[A-Z0-9_]+__)\s*=", src):
        name = m.group(1)
        start = m.end()
        try:
            val, _ = parse_js_literal(src, start)
        except Exception as e:
            print("skip", name, e)
            continue
        globals_out[name] = val

    # ---- named data URIs
    named = re.findall(r'"([^"]{2,80})":"data:([a-z]+/[a-z0-9.+-]+);base64,([A-Za-z0-9+/=\s]+?)"', src)
    print("named data uris:", len(named))
    audio_index = {}
    art_index = {}
    for key, mime, payload in named:
        data = base64.b64decode(re.sub(r"\s+", "", payload))
        if mime.startswith("audio/"):
            ext = "mp3" if "mpeg" in mime else ("wav" if "wav" in mime else "ogg")
            fn = safe(key) if safe(key).lower().endswith("." + ext) else safe(key) + "." + ext
            with open(os.path.join(AUDIO_DIR, fn), "wb") as f:
                f.write(data)
            audio_index[key] = fn
        elif mime.startswith("image/") or mime.startswith("video/"):
            ext = mime.split("/")[1].split("+")[0]
            fn = safe(key) if safe(key).lower().endswith("." + ext) else safe(key) + "." + ext
            with open(os.path.join(ART_DIR, fn), "wb") as f:
                f.write(data)
            art_index[key] = fn

    # ---- unnamed image/video variables
    for m in re.finditer(r'([A-Za-z_$][\w$]{1,20})="data:(image/[a-z0-9.+-]+|video/[a-z0-9.+-]+);base64,([A-Za-z0-9+/=\s]+?)"', src):
        var, mime, payload = m.groups()
        if var in art_index:
            continue
        data = base64.b64decode(re.sub(r"\s+", "", payload))
        ext = mime.split("/")[1].split("+")[0]
        fn = "var_" + safe(var) + "." + ext
        with open(os.path.join(ART_DIR, fn), "wb") as f:
            f.write(data)
        art_index[var] = fn

    # ---- shorthanded sfx (wood1: "data:audio/wav...")
    for m in re.finditer(r'([A-Za-z_$][\w$]{1,20}):"data:(audio/[a-z0-9.+-]+);base64,([A-Za-z0-9+/=\s]+?)"', src):
        var, mime, payload = m.groups()
        data = base64.b64decode(re.sub(r"\s+", "", payload))
        fn = "sfx_" + safe(var) + ".wav"
        with open(os.path.join(AUDIO_DIR, fn), "wb") as f:
            f.write(data)
        audio_index[var] = fn

    # ---- story text
    lines = extract_lines(src)
    grouped = group_lines(lines)
    print("line ids:", len(lines), {k: len(v) for k, v in grouped.items()})

    # ---- lesson1 structured scenes
    lesson1 = None
    i = src.find("const Nm={scenes:[")
    if i > 0:
        try:
            lesson1, _ = parse_js_literal(src, src.index("{", i))
        except Exception as e:
            print("lesson1 parse failed:", e)

    # ---- small theater
    theater = None
    i = src.find('FqA=Object.freeze({title:"Five More Minutes"')
    if i > 0:
        try:
            s_arr = src.index("scenes:[", i)
            scenes, _ = parse_js_literal(src, src.index("[", s_arr))
            art = re.search(r"art:([A-Za-z_$][\w$]*)", src[i:i + 400])
            aud = re.search(r"audio:([A-Za-z_$][\w$]*)", src[i:i + 400])
            theater = {
                "title": "Five More Minutes",
                "duration": 15000,
                "scenes": scenes,
                "art": art_index.get(art.group(1), "") if art else "",
                "audio": audio_index.get(aud.group(1), "") if aud else "",
            }
        except Exception as e:
            print("theater parse failed:", e)

    # attach audio filenames
    def with_audio(items):
        for it in items:
            pid = it["id"]
            it["audioEn"] = audio_index.get("en:" + pid, "")
            it["audioZh"] = audio_index.get("zh:" + pid, "")
        return items

    for k in grouped:
        with_audio(grouped[k])

    data = {
        "version": "1.4",
        "source": os.path.basename(html),
        "lesson1": lesson1,
        "theater": theater,
        "lines": grouped,
        "audio": audio_index,
        "art": art_index,
        "globals": {k: v for k, v in globals_out.items() if isinstance(v, dict)},
    }
    with open(os.path.join(DATA_DIR, "v14_content.json"), "w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, indent=1)

    print("audio files:", len(audio_index), "art files:", len(art_index))
    print("wrote", os.path.join(DATA_DIR, "v14_content.json"))


if __name__ == "__main__":
    main()
