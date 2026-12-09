# Level 0 Demo (L0 Framework)

A self-contained Unity reproduction of the non-story Level 0 screens from
`Vala L0 v1.3.3.html`. Story playback and Mini World remain out of scope.

## Play

1. Open `Assets/Level 0 Assets/Scenes/L0Demo.unity`.
2. Press **Play**.

The scene needs no launcher, login, Config table, server or HybridCLR bootstrap.
It builds its UI at runtime from `L0DemoConfig` + `L0ArtMap` and saves its state
in `PlayerPrefs` under `l0demo.state.v1`.

## Edit Mode Layouts

Open `L0Demo.unity`, then run `Tools/Level 0/3. Add Editable Screen Layouts`.
The six screen prefabs are added beneath `L0Demo/L0 Canvas/Screens` and saved
into the scene without replacing existing scene objects. Use
`Tools/Level 0/Layout Preview/*` to show a screen while editing, then adjust
its `RectTransform` values or child hierarchy. Play Mode reuses these scene
objects; existing layout transforms are not reset by the runtime bind step.
If a screen is absent, Play Mode still creates a runtime fallback for it.
Use `Tools/Level 0/4. Rebake Screen Prefabs (overwrites layouts)` to regenerate
the six screen prefabs and replace scene instances; this overwrites manual
layout edits. Component classes must live in files named after their class,
or prefabs can show Missing Script.

Reference resolution is **4:3 (2048×1536)**. On other aspect ratios the camera
letterboxes with the paper background, so the composition stays intact.

## Screens and navigation

| Screen | How to reach it | Notes |
|---|---|---|
| Unit poster (`Library`) | default | Luna opened (3/10), Sue preview, Bob locked (8 stars) |
| Unit page (`Book`) | GO on the poster | Stories / Mini World / Small Theater / Play Park entries |
| Star Library | star-pouch button (top right) | 20 worlds, 2×10 grid, lock/Next/detail |
| Star pouch | auto-opens with Star Library; tap the pouch | 3 stars, shake physics |
| My Cards | word-card button (top right) | 3 spreads × 8 slots, 24 cards, silhouettes, focus/flip/place |

Excluded content (stories, Mini World and Small Theater) is shown but
not implemented. Tapping those entries gives the same "preview / not open"
feedback the HTML uses.

## Play Park

Three unit stars unlock Listen & Pop, Teddy's Room, Dessert Shop and Magic
Moves. Finish each game's guided practice to unlock its challenge. Dessert
Shop records a best score; Magic Moves uses three audience tickets and has no
global timer. Challenge stars are awarded once per game.

Dessert Shop and Magic Moves use separate practice, completion, attempt
and score records. Legacy game-three/game-four practice and times are retained
but do not unlock the replacement games; previously awarded stars remain in
the reward ledger.

## Developer panel

Press **D** in Play Mode for a hidden panel:

- jump to any screen
- change unit (Luna/Sue/Bob; stable save IDs remain unchanged)
- set stars (0/3/8/10/200)
- toggle Luna stories
- grant/clear all 24 current word cards
- change album page
- BGM / mute toggles
- reset save to the screenshot seed

`Tools/Level 0/Debug/*` menu items also switch screens and reset the save while
in Play Mode.

`Tools/Level 0/Debug/Run Isolated Parity Preview` runs an opt-in smoke pass from
the unmodified L0 demo scene and writes Game View captures to a timestamped
`Library/L0Parity` folder. During that editor-only session the demo loads a
scratch seed and suppresses its PlayerPrefs reads, writes and reset; the editor
returns to Edit Mode after the pass.
`Tools/Level 0/Debug/Run Isolated Visual Preview` captures Book, Dessert and
Magic only, using the same scratch-state isolation.

## Folder layout

```
Assets/Level 0 Assets/
├─ Art/Generated/          extracted bitmaps, SVG rasterizations, paper, UI 9-slice
├─ Audio/                  BGM, narration, word clips, generated SFX
├─ Data/                   L0DemoConfig, L0ArtMap, L0AnimatorLibrary, L0Manifest.json
├─ Fonts/                  Fredoka TTF + TMP SDF
├─ Animations/Clips|Controllers
├─ Prefabs/Screens/        snapshots saved by the capture pass
├─ Scenes/L0Demo.unity
├─ Scripts/Runtime|Editor  L0Demo.Runtime / L0Demo.Editor asmdefs
└─ README.md
```

Base art extraction and arcade vector assets predate v1.3.3. The current
24-card order and the `wake-up` / `good-night` card sheets are sourced from the
v1.3.3 HTML. Existing saves keep the eight retired card IDs, but retired IDs
are hidden and excluded from current counts.

Runtime assembly: `L0Demo.Runtime` (uGUI + TMP + DOTween only). Editor assembly:
`L0Demo.Editor`. Neither depends on GameFramework or HybridCLR, so the folder can
be migrated later.

## Regenerating assets

The extraction is deterministic and only writes inside this folder:

```bash
python tools/l0/extract_l0.py \
  --html "C:/path/Vala L0 v1.3.1.html" \
  --out "client/Assets/Level 0 Assets"

# Legacy inline SVG icons (needs a local HTTP server + Edge):
#   cd <folder containing index.html> && python -m http.server 8765
NODE_PATH=<playwright-core node_modules> node tools/l0/rasterize_svg.js \
  --url http://127.0.0.1:8765/index.html \
  --out "client/Assets/Level 0 Assets/Art/Generated"

# v1.3.2 arcade vectors (local Playwright and Edge, no network):
NODE_PATH=<playwright-core node_modules> node tools/l0/arcade/gen_v132_svgs.cjs \
  "C:/path/Vala L0 v1.3.2.html" \
  "client/Assets/Level 0 Assets/Art/Vector" \
  "client/Assets/Level 0 Assets/Data/L0ArtMap.asset"
```

Then in Unity run:

- `Tools/Level 0/1. Setup Assets` — import settings, art map, fonts, config
- `Tools/Level 0/3. Build Animations` — clips + controllers
- `Tools/Level 0/4. Refresh Audio` — repopulate audio arrays
- `Tools/Level 0/2. Build Scene` — rebuild `L0Demo.unity`

## Art replacement (extended goal)

Every visual uses `L0ArtBinder`/`L0ArtMap` keys, e.g. `world.01`,
`unit.luna.poster`, `ui.star`, `ui.rounded.18`, `word.sleep`.

To replace generated art with project UI art:

1. Open `Assets/Level 0 Assets/Data/L0ArtMap.asset`.
2. For each key, drop the project sprite into the `project` slot.
3. `Resolve` prefers `project` and falls back to `generated`; no prefab or code
   changes are needed.

The generated sprites remain in `generated` as the fallback and provenance.

## Verification

Reference captures from the HTML and Unity captures are compared with:

```
Docs/L0Reference/      HTML captures at 1024×768 (Playwright + Edge)
Docs/L0Captures/       Unity captures at 1024×768 (L0CaptureRunner)
tools/l0/compare.py    layout/SSIM comparison (add when running the final pass)
```

The current captures are at `Docs/L0Captures/`.

## Known differences / limitations

- Fonts: the HTML uses Arial Rounded MT Bold/Georgia; the demo uses the embedded
  Fredoka (SIL OFL) for Latin and the project's `ChillRoundGothic_Medium` for
  Chinese. Text metrics differ slightly.
- Story covers: the latest HTML uses the 480×720 portrait covers. The reference
  screenshots use an older wide poster art, so the three story tiles show the
  same portrait crop area. The layout and states match.
- The parcel delivery/courier and unboxing burst are not implemented (not in the
  screenshots). The parcel state machine supports `delivery/awaiting/opened/locked`.
- Mini World, Small Theater, stories, unit knowledge, parent tools and
  the English⇄中文 toggle are intentionally out of scope.
- The UI is generated at runtime by the screen scripts; the capture pass saves
  screen prefabs under `Prefabs/Screens` for inspection/reuse.
