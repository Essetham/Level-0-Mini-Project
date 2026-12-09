"""Build runtime-friendly v1.4 stories.json from the real HTML node/step story graphs.

The heavy HTML parsing/evaluation lives in extract_story_graphs.mjs. This script keeps
miniworld/theater/words/art/audio sections from the existing stories.json intact and
upgrades only the three story graphs plus extracted BGM metadata.
"""
import base64
import collections
import json
import mmap
import os
import re
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ASSETS = os.path.join(ROOT, "Assets", "Level 0 Assets")
DATA = os.path.join(ASSETS, "Data", "FromV14")
RES = os.path.join(ASSETS, "Resources", "L0V14")
AUDIO_DIR = os.path.join(ASSETS, "Audio", "FromV14")
HTML = r"C:/Users/wo4su/Downloads/L0 Demo HTML/Vala L0 1.4.html"
RAW = os.path.join(DATA, "story_graphs_raw.json")
OUT_DATA = os.path.join(DATA, "stories.json")
OUT_RES = os.path.join(RES, "stories.json")
NODE_EXTRACTOR = os.path.join(ROOT, "tools", "l0_v14", "extract_story_graphs.mjs")

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_story_configs as story_configs

AUDIO_PREFIXES = ["wake-", "relay-", "bedtime-", "l1-", "l3-", "word-"]
MIME_EXT = {"audio/mpeg": ".mp3", "audio/mp3": ".mp3", "audio/wav": ".wav", "audio/x-wav": ".wav", "audio/ogg": ".ogg"}

ENDING = {
    "lesson1": ("Rise and shine!", "早安，太阳出来啦！", "sun"),
    "lesson2": ("One happy puppy!", "小狗玩得真开心！", "puppy"),
    "story3": ("Shh… quiet voices.", "嘘，小声点。", "moon"),
}


def extract_endings(html_path=HTML):
    """Parse the pure wIA ending metadata object from the HTML source."""
    with open(html_path, "rb") as f:
        mm = mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ)
        pos = mm.find(b"wIA={")
        if pos < 0:
            raise RuntimeError("wIA ending metadata not found")
        text = mm[pos + 3:pos + 1200].decode("utf-8", "strict")
    end = text.find("};")
    if end < 0:
        raise RuntimeError("wIA ending metadata terminator not found")
    obj = text[text.find("{"):end + 1]
    obj = re.sub(r'([{,])([A-Za-z0-9_]+):', r'\1"\2":', obj)
    return json.loads(obj)


def read_json(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def write_json(path, value):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(value, f, ensure_ascii=False, indent=1)


def extract_bgm(html_path=HTML):
    """Decode window.__LUNA_LESSON1_BGM__ data URI(s). Returns {key: filename}."""
    os.makedirs(AUDIO_DIR, exist_ok=True)
    out = {}
    with open(html_path, "rb") as f:
        mm = mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ)
        marker = b'window.__LUNA_LESSON1_BGM__="data:'
        pos = mm.rfind(marker)
        if pos >= 0:
            m = re.match(rb'window\.__LUNA_LESSON1_BGM__="data:([^;]+);base64,([^";]+)"', mm[pos:pos + 30_000_000])
            if m:
                mime = m.group(1).decode("ascii", "replace")
                ext = MIME_EXT.get(mime, ".bin")
                fn = "bgm_lesson1" + ext
                payload = base64.b64decode(m.group(2))
                with open(os.path.join(AUDIO_DIR, fn), "wb") as af:
                    af.write(payload)
                out["lesson1"] = fn
    return out


def run_node_extractor():
    subprocess.run(["node", NODE_EXTRACTOR, HTML, RAW], check=True)
    return read_json(RAW)


def audio_lookup(audio, lang, clip_id):
    if not clip_id:
        return ""
    candidates = [clip_id]
    for prefix in AUDIO_PREFIXES:
        if not clip_id.startswith(prefix):
            candidates.append(prefix + clip_id)
    for prefix in AUDIO_PREFIXES:
        if clip_id.startswith(prefix):
            candidates.append(clip_id[len(prefix):])
    seen = set()
    for cand in candidates:
        if cand in seen:
            continue
        seen.add(cand)
        value = audio.get(lang + ":" + cand)
        if value:
            return value
    return ""


def audio_fields(audio, clip_id, prefix=""):
    en_key = (prefix + "AudioEn") if prefix else "audioEn"
    zh_key = (prefix + "AudioZh") if prefix else "audioZh"
    return {
        en_key: audio_lookup(audio, "en", clip_id),
        zh_key: audio_lookup(audio, "zh", clip_id),
    }


def base_beat(node, state):
    return {
        "act": node.get("id", ""),
        "actTitleEn": node.get("titleEn") or "",
        "actTitleZh": node.get("titleZh") or "",
        "scene": state.get("scene", ""),
        # sceneTitle/sceneTitleZh retain the human act titles; scene is the exact visual state key.
        "sceneTitle": node.get("titleEn") or "",
        "sceneTitleZh": node.get("titleZh") or "",
    }


def line_text(line):
    if not isinstance(line, dict):
        return "", "", ""
    return line.get("id") or "", line.get("en") or "", line.get("zh") or ""


def convert_choice(choice, audio):
    out = dict(choice)
    if "labelEn" not in out and "label" in out:
        out["labelEn"] = out.get("label", "")
    if "labelZh" not in out:
        out["labelZh"] = out.get("labelEn", "")
    return out


def convert_match_pair(pair, audio):
    model = pair.get("model") or {}
    mid = model.get("id", "")
    af = audio_fields(audio, mid)
    label = pair.get("label") or pair.get("labelEn") or pair.get("id", "")
    return {
        "id": pair.get("id", ""),
        "art": pair.get("art", ""),
        "label": label,
        "labelEn": label,
        "labelZh": pair.get("zh") or pair.get("labelZh") or label,
        "audioEn": af["audioEn"],
        "audioZh": af["audioZh"],
    }


def flatten_story(graph, audio):
    beats = []
    state = {"scene": ""}

    def emit_line(line, node):
        lid, en, zh = line_text(line)
        beat = base_beat(node, state)
        beat.update({
            "id": lid,
            "kind": "line",
            "en": en,
            "zh": zh,
            "speaker": line.get("speaker", ""),
        })
        beat.update(audio_fields(audio, lid))
        if line.get("words") is not None:
            beat["words"] = line.get("words") or []
        beats.append(beat)

    def walk(step, node):
        if not isinstance(step, dict):
            return
        typ = step.get("type", "line")
        if typ == "wait":
            return
        if typ == "shot":
            state["scene"] = step.get("target", state.get("scene", ""))
            return
        if typ == "scene":
            state["scene"] = step.get("name", state.get("scene", ""))
            for child in step.get("lines", []):
                walk(child, node)
            return
        if typ == "line":
            emit_line(step, node)
            return

        beat = base_beat(node, state)
        if typ == "click":
            prompt = step.get("prompt") or {}
            pid = step.get("guideId") or ("click-" + step.get("target", ""))
            beat.update({
                "id": pid,
                "kind": "click",
                "target": step.get("target", ""),
                "en": step.get("hintEn") or prompt.get("en") or "",
                "zh": step.get("hintZh") or prompt.get("zh") or "",
            })
            beat.update(audio_fields(audio, pid))
            beats.append(beat)
            return

        if typ == "choose":
            model = step.get("model") or {}
            correct = step.get("correct") or {}
            mode = step.get("mode") or "picture"
            if mode == "match":
                choices = [convert_match_pair(p, audio) for p in step.get("pairs", [])]
            else:
                choices = [convert_choice(c, audio) for c in step.get("choices", [])]
            caf = audio_fields(audio, correct.get("id", ""), "correct")
            beat.update({
                "id": step.get("target", ""),
                "kind": "choose",
                "target": step.get("target", ""),
                "mode": mode,
                "answer": step.get("answer", ""),
                "en": model.get("en") or "",
                "zh": model.get("zh") or "",
                "correctId": correct.get("id", ""),
                "correctEn": correct.get("en") or "",
                "correctZh": correct.get("zh") or "",
                "choices": choices,
            })
            beat.update(audio_fields(audio, model.get("id", "")))
            beat.update(caf)
            if step.get("pairs") is not None:
                beat["pairs"] = step.get("pairs") or []
            beats.append(beat)
            return

        if typ == "speak":
            model = step.get("model") or {}
            prompt = step.get("prompt") or {}
            bid = prompt.get("id") or model.get("id") or step.get("target", "")
            paf = audio_fields(audio, prompt.get("id", ""), "prompt")
            beat.update({
                "id": bid,
                "kind": "speak",
                "target": step.get("target", ""),
                "mode": step.get("mode") or "",
                "art": step.get("art") or "",
                "en": model.get("en") or "",
                "zh": model.get("zh") or "",
                "promptId": prompt.get("id", ""),
                "promptEn": prompt.get("en") or "",
                "promptZh": prompt.get("zh") or "",
            })
            beat.update(audio_fields(audio, model.get("id", "")))
            beat.update(paf)
            beats.append(beat)
            return

    for node in graph.get("nodes", []):
        for step in node.get("steps", []):
            walk(step, node)
    return beats


def coverage(beats, field):
    return sum(1 for b in beats if b.get(field))


def story_metrics(story):
    beats = story["beats"]
    kinds = collections.Counter(b.get("kind", "") for b in beats)
    modes = sorted({b.get("mode", "picture") for b in beats if b.get("kind") == "choose"})
    scenes = []
    for b in beats:
        sc = b.get("scene", "")
        if sc and (not scenes or scenes[-1] != sc):
            scenes.append(sc)
    return {
        "beats": len(beats),
        "kinds": dict(kinds),
        "chooseModes": modes,
        "enCoverage": f"{coverage(beats, 'en')}/{len(beats)}",
        "zhCoverage": f"{coverage(beats, 'zh')}/{len(beats)}",
        "audioEnCoverage": f"{coverage(beats, 'audioEn')}/{len(beats)}",
        "audioZhCoverage": f"{coverage(beats, 'audioZh')}/{len(beats)}",
        "scenes": scenes,
    }


def main():
    bgm = extract_bgm()
    endings = extract_endings()
    graphs = run_node_extractor()
    content = read_json(os.path.join(DATA, "v14_content.json"))
    audio = content.get("audio", {})

    previous = {}
    if os.path.exists(OUT_DATA):
        previous = read_json(OUT_DATA)

    mapping = [("lesson1", "kU"), ("lesson2", "mc"), ("story3", "CW")]
    out = dict(previous) if previous else {"version": "1.4"}
    out["version"] = "1.4"
    for story_id, graph_key in mapping:
        graph = graphs[graph_key]
        ending = endings[story_id]
        en, zh, art = ending.get("en", ""), ending.get("zh", ""), ending.get("art", "")
        story = {
            "id": story_id,
            "titleEn": graph.get("title", {}).get("en", ""),
            "titleZh": graph.get("title", {}).get("zh", ""),
            "words": graph.get("words", []),
            "endingEn": en,
            "endingZh": zh,
            "endingArt": art,
            "bgm": bgm.get("lesson1", ""),
            "beats": flatten_story(graph, audio),
        }
        out[story_id] = story

    # Required compatibility sections remain exactly as semantic JSON copies from the prior build.
    for key in ("miniworld", "theater", "words"):
        if key in previous:
            out[key] = previous[key]
    for key in ("audio", "art"):
        if key in previous:
            out[key] = previous[key]
        elif key in content:
            out[key] = content[key]

    # Story dialogue / popup copy lives in per-story ScriptableObjects; stories.json keeps
    # only the graph structure so the assets are the single source of text.
    for path in story_configs.build_assets(out):
        print("wrote", path)
    story_configs.strip_story_text(out)

    write_json(OUT_DATA, out)
    write_json(OUT_RES, out)

    print("bgm:", {k: {"file": v, "bytes": os.path.getsize(os.path.join(AUDIO_DIR, v))} for k, v in bgm.items()})
    for story_id, _ in mapping:
        print(story_id, json.dumps(story_metrics(out[story_id]), ensure_ascii=False))
    print("preserved:", {k: k in out for k in ("miniworld", "theater", "words")})
    print("wrote", OUT_DATA)
    print("wrote", OUT_RES)


if __name__ == "__main__":
    main()
