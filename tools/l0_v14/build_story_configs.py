"""Split the v1.4 story text into per-story ScriptableObject assets.

For every story (lesson1/lesson2/story3) two assets are written under
`Assets/Level 0 Assets/Resources/L0V14/StoryConfigs`:

* `<Story>Lines.asset`  - every beat line (en/zh/audio) + title/ending copy
* `<Story>Popups.asset` - choice/speech popup copy (instructions, labels, feedback, prompts)

After the split the story beats in `stories.json` are stripped down to structure
only (ids, kinds, scenes, targets, modes, answers, art keys), so the assets are the
single source of story text at runtime.
"""
import argparse
import json
import os
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ASSETS = os.path.join(ROOT, "Assets", "Level 0 Assets")
DATA = os.path.join(ASSETS, "Data", "FromV14", "stories.json")
RES = os.path.join(ASSETS, "Resources", "L0V14", "stories.json")
CONFIG_DIR = os.path.join(ASSETS, "Resources", "L0V14", "StoryConfigs")
LINES_SCRIPT_META = os.path.join(ASSETS, "Scripts", "Runtime", "V14", "L0V14StoryLinesConfig.cs.meta")
POPUPS_SCRIPT_META = os.path.join(ASSETS, "Scripts", "Runtime", "V14", "L0V14StoryPopupsConfig.cs.meta")

STORIES = [("lesson1", "Lesson1"), ("lesson2", "Lesson2"), ("story3", "Story3")]

HEADER_TITLES = {
    "lesson1": ("LUNA'S ROOM", "LUNA 的房间"),
    "lesson2": ("LUNA, LET'S PLAY!", "LUNA，一起来玩吧！"),
    "story3": ("GOOD NIGHT, LUNA!", "晚安，LUNA！"),
}

POPUP_DEFAULTS = {
    "instructionEn": "Choose the right one",
    "instructionZh": "选一张图",
    "audioToTextInstructionEn": "Choose the right word",
    "audioToTextInstructionZh": "选出对应的词",
    "matchInstructionEn": "Tap the matching picture",
    "matchInstructionZh": "点出对应的图",
    "speechGoalEn": "Say it",
    "speechGoalZh": "说出来",
    "endingHomeEn": "Back to lessons",
    "endingHomeZh": "返回书架",
    "endingReplayEn": "Play again",
    "endingReplayZh": "再玩一次",
}

STRIPPED_BEAT_KEYS = (
    "en", "zh", "speaker", "audioEn", "audioZh",
    "correctEn", "correctZh", "correctAudioEn", "correctAudioZh",
    "promptEn", "promptZh", "promptAudioEn", "promptAudioZh", "pairs",
)
STRIPPED_STORY_KEYS = ("titleEn", "titleZh", "endingEn", "endingZh")
STRIPPED_CHOICE_KEYS = ("label", "labelEn", "labelZh", "audioEn", "audioZh")


# ---------------------------------------------------------------- yaml output
def _plain_ok(text):
    if text == "":
        return True
    if any(ord(ch) < 32 or ord(ch) > 126 for ch in text):
        return False
    if text != text.strip():
        return False
    if text[0] in "-?:,[]{}#&*!|>'\"%@`":
        return False
    if ": " in text or text.endswith(":") or " #" in text:
        return False
    return True


def scalar(value):
    """Emit a string the way Unity's YAML writer does (non-ASCII as \\uXXXX)."""
    text = "" if value is None else str(value)
    if _plain_ok(text):
        return text
    out = ['"']
    for ch in text:
        code = ord(ch)
        if ch == '"':
            out.append('\\"')
        elif ch == "\\":
            out.append("\\\\")
        elif ch == "\n":
            out.append("\\n")
        elif ch == "\r":
            out.append("\\r")
        elif ch == "\t":
            out.append("\\t")
        elif 32 <= code <= 126:
            out.append(ch)
        else:
            out.append("\\u%04X" % code)
    out.append('"')
    return "".join(out)


def _field(lines, indent, key, value):
    lines.append("%s%s: %s" % (" " * indent, key, scalar(value)))


def _read_guid(path):
    with open(path, encoding="utf-8") as f:
        for line in f:
            if line.startswith("guid: "):
                return line[6:].strip()
    raise RuntimeError("no guid in " + path)


def _asset_guid(path):
    meta = path + ".meta"
    if os.path.exists(meta):
        return _read_guid(meta)
    import uuid
    return uuid.uuid4().hex


def _write_meta(path, guid, importer):
    body = ["fileFormatVersion: 2", "guid: " + guid]
    if importer == "folder":
        body += ["folderAsset: yes", "DefaultImporter:", "  externalObjects: {}"]
    else:
        body += ["NativeFormatImporter:", "  externalObjects: {}", "  mainObjectFileID: 11400000"]
    body += ["  userData: ", "  assetBundleName: ", "  assetBundleVariant: ", ""]
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(body))


def _write_asset(path, script_guid, name, fields, list_key, list_items):
    lines = [
        "%YAML 1.1",
        "%TAG !u! tag:unity3d.com,2011:",
        "--- !u!114 &11400000",
        "MonoBehaviour:",
        "  m_ObjectHideFlags: 0",
        "  m_CorrespondingSourceObject: {fileID: 0}",
        "  m_PrefabInstance: {fileID: 0}",
        "  m_PrefabAsset: {fileID: 0}",
        "  m_GameObject: {fileID: 0}",
        "  m_Enabled: 1",
        "  m_EditorHideFlags: 0",
        "  m_Script: {fileID: 11500000, guid: %s, type: 3}" % script_guid,
        "  m_Name: " + name,
        "  m_EditorClassIdentifier: ",
    ]
    for key, value in fields:
        _field(lines, 2, key, value)
    if list_items:
        lines.append("  %s:" % list_key)
        for item in list_items:
            first = True
            for key, value in item:
                prefix = "  - " if first else "    "
                lines.append("%s%s: %s" % (prefix, key, scalar(value)))
                first = False
    else:
        lines.append("  %s: []" % list_key)
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")


# ---------------------------------------------------------------- asset build
def _lines_asset(story_id, story):
    header_en, header_zh = HEADER_TITLES.get(story_id, ("", ""))
    fields = [
        ("storyId", story_id),
        ("headerTitleEn", header_en),
        ("headerTitleZh", header_zh),
        ("titleEn", story.get("titleEn", "")),
        ("titleZh", story.get("titleZh", "")),
        ("endingEn", story.get("endingEn", "")),
        ("endingZh", story.get("endingZh", "")),
    ]
    items = []
    for beat in story.get("beats", []):
        items.append([
            ("beatId", beat.get("id", "")),
            ("en", beat.get("en", "")),
            ("zh", beat.get("zh", "")),
            ("audioEn", beat.get("audioEn", "")),
            ("audioZh", beat.get("audioZh", "")),
            ("speaker", beat.get("speaker", "")),
        ])
    return fields, items


def _popups_asset(story_id, story):
    fields = [("storyId", story_id)]
    for key, value in POPUP_DEFAULTS.items():
        fields.append((key, value))

    items = []
    for beat in story.get("beats", []):
        kind = beat.get("kind")
        if kind not in ("choose", "speak"):
            continue
        entry = [
            ("beatId", beat.get("id", "")),
            ("instructionEn", ""),
            ("instructionZh", ""),
            ("promptEn", beat.get("promptEn", "")),
            ("promptZh", beat.get("promptZh", "")),
            ("promptAudioEn", beat.get("promptAudioEn", "")),
            ("promptAudioZh", beat.get("promptAudioZh", "")),
            ("speechGoalEn", ""),
            ("speechGoalZh", ""),
            ("correctEn", beat.get("correctEn", "")),
            ("correctZh", beat.get("correctZh", "")),
            ("correctAudioEn", beat.get("correctAudioEn", "")),
            ("correctAudioZh", beat.get("correctAudioZh", "")),
        ]
        choices = []
        for choice in beat.get("choices", []):
            choices.append([
                ("id", choice.get("id", "")),
                ("labelEn", choice.get("labelEn") or choice.get("label") or choice.get("id", "")),
                ("labelZh", choice.get("labelZh") or choice.get("label") or choice.get("id", "")),
                ("audioEn", choice.get("audioEn", "")),
                ("audioZh", choice.get("audioZh", "")),
            ])
        items.append((entry, choices))
    return fields, items


def _write_popup_asset(path, script_guid, name, fields, entries):
    lines = [
        "%YAML 1.1",
        "%TAG !u! tag:unity3d.com,2011:",
        "--- !u!114 &11400000",
        "MonoBehaviour:",
        "  m_ObjectHideFlags: 0",
        "  m_CorrespondingSourceObject: {fileID: 0}",
        "  m_PrefabInstance: {fileID: 0}",
        "  m_PrefabAsset: {fileID: 0}",
        "  m_GameObject: {fileID: 0}",
        "  m_Enabled: 1",
        "  m_EditorHideFlags: 0",
        "  m_Script: {fileID: 11500000, guid: %s, type: 3}" % script_guid,
        "  m_Name: " + name,
        "  m_EditorClassIdentifier: ",
    ]
    for key, value in fields:
        _field(lines, 2, key, value)
    if entries:
        lines.append("  popups:")
        for entry, choices in entries:
            first = True
            for key, value in entry:
                prefix = "  - " if first else "    "
                lines.append("%s%s: %s" % (prefix, key, scalar(value)))
                first = False
            if choices:
                lines.append("    choices:")
                for choice in choices:
                    cfirst = True
                    for key, value in choice:
                        prefix = "    - " if cfirst else "      "
                        lines.append("%s%s: %s" % (prefix, key, scalar(value)))
                        cfirst = False
            else:
                lines.append("    choices: []")
    else:
        lines.append("  popups: []")
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")


def build_assets(content, config_dir=CONFIG_DIR):
    """Write the six per-story ScriptableObject assets from a full stories.json object."""
    if not os.path.exists(LINES_SCRIPT_META):
        raise RuntimeError("missing script meta: " + LINES_SCRIPT_META)
    if not os.path.exists(POPUPS_SCRIPT_META):
        raise RuntimeError("missing script meta: " + POPUPS_SCRIPT_META)
    lines_guid = _read_guid(LINES_SCRIPT_META)
    popups_guid = _read_guid(POPUPS_SCRIPT_META)
    os.makedirs(config_dir, exist_ok=True)

    folder_meta = config_dir + ".meta"
    if not os.path.exists(folder_meta):
        _write_meta(folder_meta, _asset_guid(config_dir), "folder")

    written = []
    for story_id, prefix in STORIES:
        story = content.get(story_id)
        if not story:
            raise RuntimeError("story missing from stories.json: " + story_id)

        lines_path = os.path.join(config_dir, prefix + "Lines.asset")
        fields, items = _lines_asset(story_id, story)
        _write_asset(lines_path, lines_guid, prefix + "Lines", fields, "lines", items)
        _write_meta(lines_path + ".meta", _asset_guid(lines_path), "asset")
        written.append(lines_path)

        popups_path = os.path.join(config_dir, prefix + "Popups.asset")
        pfields, entries = _popups_asset(story_id, story)
        _write_popup_asset(popups_path, popups_guid, prefix + "Popups", pfields, entries)
        _write_meta(popups_path + ".meta", _asset_guid(popups_path), "asset")
        written.append(popups_path)

    return written


# ---------------------------------------------------------------- json strip
def strip_story_text(content):
    """Remove all story dialogue/popup copy from stories.json, keeping graph structure."""
    for story_id, _ in STORIES:
        story = content.get(story_id)
        if not story:
            continue
        for key in STRIPPED_STORY_KEYS:
            story.pop(key, None)
        for beat in story.get("beats", []):
            for key in STRIPPED_BEAT_KEYS:
                beat.pop(key, None)
            for choice in beat.get("choices", []):
                for key in STRIPPED_CHOICE_KEYS:
                    choice.pop(key, None)
    return content


def has_story_text(content):
    for story_id, _ in STORIES:
        for beat in content.get(story_id, {}).get("beats", []):
            if beat.get("en") or beat.get("zh") or beat.get("audioEn"):
                return True
    return False


def read_json(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def write_json(path, value):
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        json.dump(value, f, ensure_ascii=False, indent=1)
        f.write("\n")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--strip", action="store_true",
                        help="rewrite stories.json without story text after writing the assets")
    args = parser.parse_args()

    content = read_json(DATA)
    if not has_story_text(content):
        raise SystemExit(
            "stories.json has no story text (already split). "
            "Re-run tools/l0_v14/build_v14_stories.py to rebuild from the HTML first."
        )

    for path in build_assets(content):
        print("wrote", path)

    if args.strip:
        strip_story_text(content)
        write_json(DATA, content)
        write_json(RES, content)
        print("stripped", DATA)
        print("stripped", RES)


if __name__ == "__main__":
    main()
