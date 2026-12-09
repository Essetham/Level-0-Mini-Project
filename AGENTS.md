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

## 回灌 client（Export / Port-back）准则

本工程是 `vala_unity_stable/client` 的**并行分支**，不是镜像。回灌前必须先 diff，
禁止整目录覆盖式同步。

### 1. 目录映射（standalone → client）

| standalone | client |
|---|---|
| `Assets/Level 0 Assets/Scripts/Runtime/**` | `Assets/Deer/Scripts/Hotfix/L0Scripts/Runtime/**` |
| `Assets/Level 0 Assets/Scripts/Editor/**` | `Assets/Deer/Scripts/Hotfix/L0Scripts/Editor/**` |
| `Assets/Level 0 Assets/SceneBook/**` | `Assets/Level0Assets/SceneBook/**`（asmdef 同名，可 1:1） |
| `Assets/Level 0 Assets/{Art,Audio,Data,Prefabs,Scenes,Shaders,Animations,Fonts,Resources}` | `Assets/Level0Assets/{...}` |
| `tools/l0_v14/*` | 留在本仓库（或仓库根 `tools/`），**不要放进 `client/Assets`** |

### 2. asmdef 差异（必须遵守）

- standalone：`L0Demo.Runtime` / `L0Demo.Editor`
- client：`L0Scripts.Runtime` / `L0Scripts.Editor`（`rootNamespace` 同为 `L0Demo`）
- 复制 `.cs` 时**不要**复制 `L0Demo.asmdef` / `L0Demo.Editor.asmdef`；client 的程序集文件不要覆盖。
- 新代码若需要新程序集引用，改 client 的 `L0Scripts.*.asmdef`，不要引入 `L0Demo.*` 程序集名。
- `L0Demo.SceneBook.Runtime/Editor` 两边同名，可连同 asmdef 一起复制。

### 3. 路径常量重写（最容易踩的坑）

standalone 用 `"Assets/Level 0 Assets"`，client 用 `"Assets/Level0Assets"`。
client 侧已全量改写（旧路径 0 处 / 新路径 43 处），**直接把 standalone 的编辑器脚本拷过去会让
所有构建菜单找不到资产**。

复制编辑器脚本后必须执行：

```bash
grep -rl 'Assets/Level 0 Assets' <目标目录> | xargs sed -i 's|Assets/Level 0 Assets|Assets/Level0Assets|g'
```

受影响文件（当前共 15 个、45 处）：`L0SceneBuilder`(5)、`L0StoryPopupPrefabBuilder`(6)、
`L0V14MiniWorldSceneBuilder`(5)、`L0StoryVerticalSliceBuilder`(5)、`L0PopupTemplateBuilder`(4)、
`L0V14UIFactory`(2)、`L0V14LessonSceneBuilder`(2)、`L0V14MiniWorldPopupBuilder`(2)、
`L0PrefabBaker`(2)、`L0AssetSetup`(2)、`L0InteractionTypeExporter`(2)、`L0V14Builder`(1)、
`L0V14PopupBuilder`(1)、`L0VectorImport`(1)、`Runtime/Screens/L0BookScreen`(2)。

长期建议：把根路径抽成 `L0Paths.Root` 常量，两边只在常量处不同。

### 4. GUID / `.meta` 规则

- 复制 `.cs` / `.png` / `.asset` / `.prefab` / `.unity` 必须**成对复制 `.meta`**，保留 GUID。
  已验证 `L0V14StoryPlayer.cs` 两边 GUID 相同（`bd42f575b5889b349bdaed43fe895b37`）。
- 禁止让 client 侧 Unity 重新生成 meta（会导致场景/prefab 引用全部丢失）。
- 新文件先在 standalone 生成 meta，再连 meta 一起复制；复制后抽查：
  `grep -m1 ^guid <file>.meta`。

### 5. 场景 / Prefab 搬运策略

优先「复制源 + 在 client 里重跑菜单重建」，不要直接复制 `.unity` / `.prefab`。

原因（已实测）：

- 贴图/音频/数据资产的 GUID 两边一致（`panel_narration.png`、`sb_lesson1_1_morning.png`
  抽查 MATCH），可以安全地成对带 `.meta` 复制。
- 但 **Prefab GUID 已分叉**（例：`L0StorySpeechPopup.prefab`
  standalone=`2348be67a24910f4bb7eceeb076853a8`，client=`e1d69897d56c16d4ba87807c68f101f4`），
  直接拷 prefab 会在 client 里产生重复资产、场景引用错位。

client 侧重建顺序（`Tools/Level 0/V14/`）：

1. `0. Import UI14 Sprites`
2. `1. Build Asset Libraries`
3. `4. Rebuild Popup Prefabs`
4. `5. Rebuild Lesson Scenes`

若确需直接复制场景/prefab，必须同时带上所有被引用资产的 `.meta`，并跑迁移校验，
确认「缺失脚本 / 坏 shader / 坏字体 / 配置缺失引用」均为 0。

重建后必须同步：

- `ProjectSettings/EditorBuildSettings.asset`（新增 `Assets/Level0Assets/Scenes/V14/*.unity`）
- `Assets/Level0Assets/Data/L0DemoConfig.asset` 的 `scenePath`（client 前缀是 `Assets/Level0Assets`）

### 6. 数据与资源再生成

- `stories.json` 必须**同时**更新两份：
  `Assets/Level0Assets/Data/FromV14/stories.json` 与
  `Assets/Level0Assets/Resources/L0V14/stories.json`（两份需字节一致）。
- 更新 `stories.json` 后必须重跑 `1. Build Asset Libraries`：`L0V14Art` / `L0V14Audio`
  是按路径序列化的引用资产。
- `Art/UI14/*.png` 与 `Art/UI14/manifest.json` 必须同批更新（`L0V14UIFactory.Pad()` 读
  manifest 的 `pad`，缺 manifest 会导致所有面板尺寸错误）。
- `Art/UI14/icons/*.svg` 必须使用 `#ffffff` 描边/填充，否则 `SVGImage.color` 染色失效。
- Unity 2022.3 不支持 `.webp`，只放 PNG。
- 音频文件名保持不变（`bgm_lesson1.mp3`、`en_*.mp3`、`sfx_*.wav`），
  `L0V14AudioLibrary` 按文件名索引。

### 7. 禁止回灌的内容（client 已有且与 standalone 不同）

| 路径 | 原因 |
|---|---|
| `Assets/Deer/GameConfigs/URP/**` | client 的 renderer 含 `UIGrabRenderFeature`；standalone 已移除，回灌会破坏主工程 |
| `ProjectSettings/**` | 除新增场景条目外不要覆盖（GraphicsSettings/Quality/TagManager/TimeManager） |
| `Assets/Standard Assets/TextMesh Pro/**` | client 自带 TMP 设置，覆盖会改主工程字体 |
| `Assets/Standard Assets/ThirdParty/Demigiant/**` | client 自带 DOTween |
| `Assets/Resources/DOTweenSettings.asset` | 同上 |
| `Assets/_Art/Font/ChillRoundGothic_Medium.ttf`、`Assets/Deer/AssetsHotfix/BaseAssets/Font/ChillRoundGothic_Medium SDF.asset` | client 已有同路径资产 |
| `Packages/manifest.json` | 版本已一致（URP 14.0.12 / TMP 3.0.9 / VectorGraphics 2.0.0-preview.25 / uGUI 1.0.0） |
| `.devin/`、`Logs/`、`Screenshots/`、`Library/`、`Temp/`、`UserSettings/`、`obj/` | 本地环境产物 |

### 8. 已知漂移与缺口（2026-12-09 核查）

实测目录 diff 结果（`<` 仅 standalone 有，`>` 仅 client 有）：

| 目录 | 差异 |
|---|---|
| `Scripts/Runtime/V14` | `> L0V14KeywordCounterStrip.cs`、`> L0V14NarrationPopup.cs` |
| `Scripts/Editor` | `< L0InteractionTypeExporter.cs` |
| `Prefabs/Story` | `> L0StoryKeywordCounter.prefab`、`> L0StoryNarrationPopup.prefab`、`> L0StoryOpeningCeremony.prefab` |
| `Scenes/V14` | `< L0Story1.unity` |
| `Resources/L0V14` | 完全一致 |
| `Resources/L0V14/StoryConfigs` | 完全一致 |
| `Art/UI14/*.png` | 完全一致 |

- **client 缺 `Assets/Level0Assets/Scenes/V14/L0Story1.unity`**，但
  `L0DemoConfig.asset` 已引用该路径、Build Settings 未登记 → 打开 client 会走缺场景分支。
  回灌时应优先补齐 Story 1 场景并登记 Build Settings。
- client 独有文件（`L0V14KeywordCounterStrip.cs`、`L0V14NarrationPopup.cs`、
  `L0StoryKeywordCounter.prefab`、`L0StoryNarrationPopup.prefab`、
  `L0StoryOpeningCeremony.prefab`）**必须保留**，回灌时不要删除。
- 已确认内容一致：`L0V14StoryPlayer.cs`、`L0V14ChoicePopup.cs`。
- 结论：**逐文件 diff，不删 client 独有文件，不覆盖 client 独有配置。**

### 9. 回灌 checklist

1. standalone 侧先跑通：编译 0 error + Play 冒烟（三故事 / MiniWorld / Theater）。
2. 生成差异清单：`diff -rq <standalone目录> <client目录>`。
3. 复制 `.cs` + `.meta` 到 client 的 `L0Scripts` 对应子目录，编辑器脚本做路径替换（第 3 节）。
4. 复制资产时成对带 `.meta`，跳过 client 独有文件。
5. 在 client 里依次跑 `0 → 1 → 4 → 5` 菜单重建。
6. 校验：编译 0 error；缺失脚本 / 坏 shader / 坏字体 / 配置缺失引用 = 0；
   `grep -rn "Assets/Level 0 Assets" client/.../L0Scripts` 必须为 0。
7. 更新 `EditorBuildSettings` 与 `L0DemoConfig.scenePath`。
8. 不提交 `Library/`、`Logs/`、`Screenshots/`。

## Upstream

Source of truth for shared L0 assets remains `vala_unity_stable/client/Assets/Level0Assets`.
Changes here must be ported back manually per the rules above.

## Workflow Rules

- 在每个实施阶段都让 sidekick 简短总结当前的进度；没有 sidekick 则忽略。
