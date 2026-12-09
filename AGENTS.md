# vala_level_0

Standalone Unity project for the **Level 0 (L0) UI demo**. Extracted from
`D:\Makee\vala_unity_stable\client\Assets\Level0Assets` so L0 work can be done
without loading the full Vala client (240k+ assets, HybridCLR, GameFramework).

## Open / run

1. Unity **2022.3.62f3** (`C:\Program Files\Unity 2022.3.62f3\Editor\Unity.exe`).
2. Open this folder as a project.
3. Open `Assets/Level 0 Assets/Scenes/L0Demo.unity`, press **Play**.
4. Scene Book demo: `Assets/Level 0 Assets/SceneBook/Scenes/L0SceneBookDemo.unity`.

No launcher, login, server, Config table or HybridCLR bootstrap is needed.

## Scope

Included: L0Demo UI (Library / Book / Star Library / Pouch / My Cards / Play
Park), SceneBook, L0 story popup prefabs, L0StoryVerticalSlice scene.

Excluded: `Scenes/Unit 1/L0U1L1.unity` (real 3D level, depends on ValaStory,
Astar, SceneTable, Spine runtime and the main project's 3D art) and everything
outside `Level 0 Assets`.

## Migrated dependencies

| Asset | Reason |
|---|---|
| `Assets/Deer/AssetsHotfix/BaseAssets/Font/ChillRoundGothic_Medium SDF.asset` | TMP default font + CJK |
| `Assets/_Art/Font/ChillRoundGothic_Medium.ttf` | TMP source font |
| `Assets/Standard Assets/TextMesh Pro` | TMP shaders/fonts/settings |
| `Assets/Standard Assets/ThirdParty/Demigiant/DOTween` | DOTween core (`DOTween.Modules` asmdef) |
| `Assets/Resources/DOTweenSettings.asset` | DOTween settings |
| `Assets/Deer/GameConfigs/URP` | URP 2D pipeline asset (`urp_2d.asset`) |

`urp_2d_renderer.asset` had the project-only `UIGrabRenderFeature` removed.
`GraphicsSettings` no longer lists project-only always-included shaders.

## Fixes applied during migration

- Baked screen prefabs referenced the old `L0Tiles.cs` guid for `L0CoverImage`
  components (28 missing scripts) — repointed to `L0CoverImage.cs`.
- `L0DemoConfig.storyUnits[0].lessons[0].sceneAsset` pointed at the excluded
  `L0U1L1.unity` — cleared.

## Verify (headless)

```bash
"C:/Program Files/Unity 2022.3.62f3/Editor/Unity.exe" -batchmode -quit -nographics \
  -projectPath "D:/Makee/vala_level_0" -logFile Logs/verify.log
```

Expect `Exiting batchmode successfully now!` and no `error CS`.

## Unity MCP

`com.coplaydev.unity-mcp` is installed. The server listens on
`http://127.0.0.1:8080/mcp` (mcp-for-unity-server). Project-scoped MCP config
lives in `.devin/mcp_config.json`.

Smoke test through MCP: `manage_scene load` → `manage_editor play` →
`read_console` (errors) → `manage_camera screenshot` → `manage_editor stop`.

## v1.4 content (stories / Mini World / theater)

Extracted from `C:/Users/wo4su/Downloads/L0 Demo HTML/Vala L0 1.4.html`:

- `tools/l0_v14/extract_v14.py` — pulls audio (1043 mp3/wav), images (71 png),
  and the JS content blobs into `Assets/Level 0 Assets/{Audio,Art,Data}/FromV14`.
- `tools/l0_v14/build_v14_stories.py` — emits `Data/FromV14/stories.json`
  (copied to `Resources/L0V14/stories.json`).
- `Tools/Level 0/V14/1. Build Asset Libraries` — builds `L0V14Audio` / `L0V14Art`.
- `Tools/Level 0/V14/2. Build Scenes` — builds the five scenes + build settings + config wiring.
- `Tools/Level 0/V14/3. Build Everything`.

Scenes (`Assets/Level 0 Assets/Scenes/V14/`):

| Scene | Controller | Save key |
|---|---|---|
| L0Story1 / L0Story2 / L0Story3 | `L0V14StoryPlayer` | `l0v14.story.<id>` |
| L0MiniWorld | `L0V14MiniWorldPlayer` | `l0v14.miniworld` |
| L0SmallTheater | `L0V14TheaterPlayer` | — |

Runtime lives in `Scripts/Runtime/V14/`. Progress writes back to `L0DemoState`
(stars, `storyDone`, `collectedWords`) through `L0V14Link`.

Note: Unity 2022.3 cannot import `.webp`; the extractor output is converted to PNG.

## v1.4 UI pipeline (lesson scenes + popups)

The 1.4 lesson/popup UI is rebuilt from the HTML's CSS+DOM, not hand-placed:

- `tools/l0_v14/bake_ui14_sprites.py` — bakes panels/cards/buttons (gradients,
  multi-layer shadows, radii) into `Art/UI14/*.png` + `manifest.json`.
- `Art/UI14/icons/*.svg` — 1.4 toolbar icons (sound/muted/pause/play/home/sparkle).
- `Tools/Level 0/V14/0. Import UI14 Sprites` — sprite type + 9-slice borders.
- `Tools/Level 0/V14/4. Rebuild Popup Prefabs` — rebuilds the five 1.4 popups
  (`Speech / Choice / Pause / Ending / Gloss`) with data-driven view APIs.
- `Tools/Level 0/V14/5. Rebuild Lesson Scenes` — rebuilds `L0Story1/2/3` with
  scene-authored chrome: toolbar (language/music/sound/pause/home), story title,
  zoom tools, narration bar, word strip, footer, popup prefab refs.

The old 1.3-prototype prefabs were replaced; `L0StoryOpeningCeremony` was removed
(dead CSS in 1.4). `L0StoryVerticalSlice` remains only as a legacy reference.

Fonts: the 1.4 build uses Avenir Next / PingFang SC / Georgia; this project keeps
the existing Fredoka + ChillRoundGothic (accepted visual deviation).

## Upstream

Source of truth for shared L0 assets remains `vala_unity_stable/client/Assets/Level0Assets`.
Changes here must be ported back manually.

## Workflow Rules

- 在每个实施阶段都让 sidekick 简短总结当前的进度；没有 sidekick 则忽略。
