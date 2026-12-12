# vala_level_0

Standalone Unity project for the **Level 0 (L0) UI demo**. Extracted from
`D:\Makee\vala_unity_stable\client\Assets\Level0Assets` so L0 work can be done
without loading the full Vala client (240k+ assets, HybridCLR, GameFramework).

## Open / run

1. Unity **2022.3.62f3** (`C:\Program Files\Unity 2022.3.62f3\Editor\Unity.exe`).
2. Open this folder as a project.
3. Open `Assets/Level0Assets/Scenes/L0Demo.unity`, press **Play**.
4. Scene Book demo: `Assets/Level0Assets/SceneBook/Scenes/L0SceneBookDemo.unity`.

No launcher, login, server, Config table or HybridCLR bootstrap is needed.

## Scope

Included: L0Demo UI (Library / Book / Star Library / Pouch / My Cards / Play
Park), SceneBook, L0 story popup prefabs, L0StoryVerticalSlice scene.

Excluded: `Scenes/Unit 1/L0U1L1.unity` (real 3D level, depends on ValaStory,
Astar, SceneTable, Spine runtime and the main project's 3D art) and everything
outside `Assets/Level0Assets`.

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
  and the JS content blobs into `Assets/Level0Assets/{Audio,Art,Data}/FromV14`.
- `tools/l0_v14/build_v14_stories.py` — emits `Data/FromV14/stories.json`
  (copied to `Resources/L0V14/stories.json`).
- `Tools/Level 0/V14/1. Build Asset Libraries` — builds `L0V14Audio` / `L0V14Art`.
- `Tools/Level 0/V14/2. Build Scenes` — builds the five scenes + build settings + config wiring.
- `Tools/Level 0/V14/3. Build Everything`.

Scenes (`Assets/Level0Assets/Scenes/V14/`):

| Scene | Controller | Save key |
|---|---|---|
| L0Story1 / L0Story2 / L0Story3 | `L0V14StoryPlayer` | `l0v14.story.<id>` |
| L0MiniWorld | `L0V14MiniWorldPlayer` | `l0v14.miniworld` |
| L0SmallTheater | `L0V14TheaterPlayer` | — |

Runtime lives in `Assets/Deer/Scripts/Hotfix/L0Scripts/Runtime/V14/`. Progress
writes back to `L0DemoState` (stars, `storyDone`, `collectedWords`) through
`L0V14Link`.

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

## Minigame 脚本目录约定

小游戏脚本根目录：`Assets/Deer/Scripts/Hotfix/L0Scripts/Runtime/Minigame/`
（2026-12-09 由 `Runtime/Arcade/` 重命名并拆分）。

- **框架脚本放根目录**：`L0ArcadeGameBase`、`L0ArcadeScreen`、`L0ArcadeBackdrop`、
  `L0ArcadeBeatClock`，以及被多个小游戏共用的图元（`L0ProgressLeaf`、`L0RoundedMask`）。
- **每个小游戏一个子目录**，只放该游戏专属脚本（含其专用图元）：

| 目录 | 脚本 |
|---|---|
| `Magic/` | `L0GameMagic`、`L0MagicStageView`、`L0MagicRoundFactory`、`L0MagicLightGraphic` |
| `Listen/` | `L0GameListen`、`L0BalloonRing`、`L0ConcertRay`、`L0FourPointStar`、`L0SpotlightWash`、`L0Triangle` |
| `Teddy/` | `L0GameTeddy`、`L0DoorGuide`、`L0EllipseOutline`、`L0RoundedBorder`、`L0TimerRing`、`L0ToyDrag` |
| `Dessert/` | `L0GameDessert` |
| `Pairs/` | `L0GamePairs` |
| `Sequence/` | `L0GameSequence` |

- **新增/导入的小游戏脚本必须新建 `Minigame/<GameName>/` 目录存放**，不要直接堆在
  `Minigame` 根目录，也不要再新建 `Arcade` 目录。
- 命名空间保持 `L0Demo`（只移动目录、不改 namespace，避免影响现有引用）。
- 移动脚本时 `.cs` 与 `.cs.meta` 成对移动，保留 GUID（prefab/scene 引用不丢）。

## 回灌 client（Export / Port-back）准则

本工程是 `vala_unity_stable/client` 的**并行分支**，不是镜像。回灌前必须先 diff，
禁止整目录覆盖式同步。

**Edit Layout / `L0InteractionType` 回灌注意**：把本工程的 Edit Layout、模板自定义布局或
`L0InteractionModuleEntry.moduleLayout` 变更导入 client 时，`client/Assets/Deer/Scripts/Hotfix/Game/Runtime/ValaStory/TimeAction/State/L0SectionState.cs`
也必须同步更新：

- `ApplyInteractionTypeTemplate` 及节点复制逻辑必须为每个 `L0InteractionModuleEntry`
  复制 `moduleLayout = src.moduleLayout?.Clone()`（或直接调用 `src.Clone()`）。
- `DrawTemplateConfig()` 必须暴露并保持 `useCustomLayout`、`customPanelSize`、
  `customContentSize`、`customContentAnchoredPosition`。
- `DrawModules()` 在自定义布局启用时必须暴露/保留 `entry.moduleLayout`
  （`useCustomLayout`、`anchoredPosition`、`sizeDelta`、`localScale`、`anchorMin/Max`、`pivot`）。

### 1. 目录映射（已与 client 完全一致，1:1 可对应）

| 内容 | standalone | client |
|---|---|---|
| L0 脚本 | `Assets/Deer/Scripts/Hotfix/L0Scripts/{Runtime,Editor}/**` | 同左 |
| L0 资产 | `Assets/Level0Assets/{Art,Audio,Data,Prefabs,Scenes,Shaders,Animations,Fonts,Resources}/**` | 同左 |
| SceneBook | `Assets/Level0Assets/SceneBook/**` | 同左 |
| `tools/l0_v14/*` | 留在本仓库（或仓库根 `tools/`） | **不要放进 `client/Assets`** |

### 2. 程序集（已与 client 一致）

- 两边都是 `L0Scripts.Runtime` / `L0Scripts.Editor`（`rootNamespace` 为
  `L0Demo` / `L0Demo.Editor`）。
- `L0Demo.SceneBook.Runtime` / `L0Demo.SceneBook.Editor` 两边同名。
- asmdef 文件可 1:1 复制；若 client 侧新增了引用（例如新的包），以 client 的
  asmdef 为准合并，不要覆盖回退。

### 3. 路径常量

- 两边统一使用 `"Assets/Level0Assets"`，**不再需要路径替换**。
- 守卫检查（回灌后必须为 0，防止把旧版本文件带回去）：

  ```bash
  grep -rn "Assets/Level 0 Assets" client/Assets/Deer/Scripts/Hotfix/L0Scripts
  ```

- 历史注意：2026-12-09 之前本工程用的是 `Assets/Level 0 Assets`（带空格）与
  `L0Demo.Runtime/Editor` 程序集。若从旧分支/旧提交取文件，必须替换路径与程序集名，
  否则菜单工具找不到资产、序列化类型解析失败。

### 3.1 布局迁移记录（2026-12-09）

为与 client 对齐，做过以下一次性重构（GUID 全部保留）：

1. `Assets/Level 0 Assets` → `Assets/Level0Assets`
2. `Assets/Level0Assets/Scripts/{Runtime,Editor}` → `Assets/Deer/Scripts/Hotfix/L0Scripts/{Runtime,Editor}`
3. `L0Demo.asmdef` → `L0Scripts.Runtime.asmdef`；`L0Demo.Editor.asmdef` → `L0Scripts.Editor.asmdef`
4. 全部 `"Assets/Level 0 Assets"` 字符串（.cs/.asset/.json/EditorBuildSettings/工具脚本）已改为新路径
5. **程序集改名后的隐藏坑**：序列化资产里的 `SerializeReference` 类型标签
   `type: {class: ..., ns: ..., asm: L0Demo.Runtime}` 和 UnityEvent 的
   `m_TargetAssemblyTypeName: ..., L0Demo.Runtime` 都必须改成 `L0Scripts.Runtime`，
   否则运行时报 `Unknown managed type referenced`。已批量修复 8 个 asset + 1 个场景。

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

- `ProjectSettings/EditorBuildSettings.asset`（登记 `Assets/Level0Assets/Scenes/V14/*.unity`）
- `Assets/Level0Assets/Data/L0DemoConfig.asset` 的 `scenePath`（两边路径前缀相同）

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
| `Assets/Deer/Scripts/Main/**` | standalone 仅含最小化 `Main.Runtime` 与 `UIButtonSuper.cs`（GUID 与 client 相同：`e0a3aa0c9331dc641a6585dbabb1860d`，GameFramework 音效调用已打空桩）用于同步 L0 点击逻辑；禁止用 standalone 的最小实现覆盖 client 完整 `Main/Runtime` |
| `.devin/`、`Logs/`、`Screenshots/`、`Library/`、`Temp/`、`UserSettings/`、`obj/` | 本地环境产物 |

### 8. 已知漂移与缺口（2026-12-09 核查）

实测目录 diff 结果（`<` 仅 standalone 有，`>` 仅 client 有）：

| 目录 | 差异 |
|---|---|
| `L0Scripts/Runtime/V14` | `> L0V14KeywordCounterStrip.cs`、`> L0V14NarrationPopup.cs` |
| `L0Scripts/Editor` | `< L0InteractionTypeExporter.cs` |
| `L0Scripts/Runtime/Minigame` | client 仍为 `Runtime/Arcade`（本工程已重命名并按游戏拆分） |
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
2. 生成差异清单：`diff -rq <standalone目录> <client目录>`（布局一致，可直接对比）。
3. 复制 `.cs` + `.meta` 到 client 的 `Assets/Deer/Scripts/Hotfix/L0Scripts/` 对应子目录
   （路径已一致，无需替换）。
4. 复制资产时成对带 `.meta`，跳过 client 独有文件。
5. 在 client 里依次跑 `0 → 1 → 4 → 5` 菜单重建。
6. 校验：编译 0 error；缺失脚本 / 坏 shader / 坏字体 / 配置缺失引用 = 0；
   `grep -rn "Assets/Level 0 Assets" client/.../L0Scripts` 必须为 0；
   `grep -rn "asm: L0Demo.Runtime" client/Assets` 必须为 0。
7. 更新 `EditorBuildSettings` 与 `L0DemoConfig.scenePath`。
8. 不提交 `Library/`、`Logs/`、`Screenshots/`。

## Upstream

Source of truth for shared L0 assets remains `vala_unity_stable/client/Assets/Level0Assets`.
Changes here must be ported back manually per the rules above.

## Workflow Rules

- 在每个实施阶段都让 sidekick 简短总结当前的进度；没有 sidekick 则忽略。
