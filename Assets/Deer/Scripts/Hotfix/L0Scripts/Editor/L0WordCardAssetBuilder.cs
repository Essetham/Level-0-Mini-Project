using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14.EditorTools
{
    [Serializable]
    public class L0WordCardSpecList
    {
        public L0WordCardSpecItem[] items = Array.Empty<L0WordCardSpecItem>();
    }

    [Serializable]
    public class L0WordCardSpecItem
    {
        public int row;
        public string word;
        public string pos;
        public string zh;
        public string cardType;
        public string operationType;
        public string detail;
        public string controllerKind;
        public string title;
        public string audioAssetPath;
        public string mainImageAssetPath;
        public string secondMainImageAssetPath;
        public string leftOptionImageAssetPath;
        public string rightOptionImageAssetPath;
        public int correctOptionIndex;
        public string buttonLabel;
        public float holdDurationSeconds = 1.2f;
        public float releaseAfterHoldSeconds = 0.85f;
        public int tapStartFrame = 0;
        public int tapEndFrame = 3;
        public int holdStartFrame = 0;
        public int holdEndFrame = 3;
        public int releaseStartFrame = 2;
        public int releaseEndFrame = 3;
        public bool toggleOnQuickTap;
        public int scratchMode;
        public string promptLabel;
        public string[] swatchHexes = Array.Empty<string>();
        public int correctSwatchIndex;
        public float clearThreshold = 0.48f;
        public int initialCount = 0;
        public int targetCount = 1;
        public int maxCount = 6;
        public string counterItemImageAssetPath;
        public string counterSequenceImageAssetPath;
        public Vector4[] counterSlotRects = Array.Empty<Vector4>();
        public string[] parallelImageAssetPaths = Array.Empty<string>();
        public bool reverseParallelFrames;
        public Vector3 startScale = Vector3.one;
        public Vector3 endScale = Vector3.one;
    }

    public static class L0WordCardAssetBuilder
    {
        public const string ManifestAssetPath = "Assets/Level0Assets/Data/WordCards/word_cards_manifest.json";
        public const string OutputWordCardsDir = "Assets/Level0Assets/Data/InteractionTypes/WordCards";
        public const string ModularPrefabDir = "Assets/Level0Assets/Prefabs/Story/Modular";

        private const string FontAssetPath = "Assets/Deer/AssetsHotfix/BaseAssets/Font/ChillRoundGothic_Medium SDF.asset";
        private const string CardInnerSpritePath = "Assets/Level0Assets/Art/UI14/card_speech_inner.png";
        private const string CircleWhiteSpritePath = "Assets/Level0Assets/Art/UI14/ui_circle_white.png";
        private const string BtnPrimarySpritePath = "Assets/Level0Assets/Art/UI14/btn_primary.png";
        private const string BtnSecondarySpritePath = "Assets/Level0Assets/Art/UI14/btn_secondary.png";

        [MenuItem("Tools/Level 0/V14/9. Build WordCard Controller Prefabs", false, 210)]
        public static void BuildNewControllerPrefabs()
        {
            EnsureFolder(ModularPrefabDir);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            var innerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CardInnerSpritePath);
            var circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleWhiteSpritePath);
            var primaryBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BtnPrimarySpritePath);
            var secondaryBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BtnSecondarySpritePath);

            BuildScratchControllerPrefab(font, innerSprite, circleSprite);
            BuildMultiDragControllerPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[L0WordCard] Built L0ModScratchController, L0ModMultiDragController prefabs.");
        }

        private static void BuildScratchControllerPrefab(TMP_FontAsset font, Sprite innerSprite, Sprite circleSprite)
        {
            string prefabPath = ModularPrefabDir + "/L0ModScratchController.prefab";
            var root = new GameObject("L0ModScratchController", typeof(RectTransform), typeof(LayoutElement), typeof(Image), typeof(L0PopupScratchControllerModule));
            try
            {
                var rootRt = root.GetComponent<RectTransform>();
                rootRt.sizeDelta = new Vector2(360f, 74f);

                var le = root.GetComponent<LayoutElement>();
                le.minWidth = 360f;
                le.minHeight = 74f;
                le.preferredWidth = 360f;
                le.preferredHeight = 74f;

                var bg = root.GetComponent<Image>();
                bg.sprite = innerSprite;
                bg.type = innerSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                bg.color = new Color(0.99f, 0.97f, 0.92f, 1f);
                bg.raycastTarget = false;

                var mod = root.GetComponent<L0PopupScratchControllerModule>();
                mod.layout.preferredWidth = 360f;
                mod.layout.preferredHeight = 74f;

                var promptGo = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
                var promptRt = promptGo.GetComponent<RectTransform>();
                promptRt.SetParent(rootRt, false);
                promptRt.anchorMin = new Vector2(0f, 0.5f);
                promptRt.anchorMax = new Vector2(0.46f, 0.5f);
                promptRt.offsetMin = new Vector2(14f, -8f);
                promptRt.offsetMax = new Vector2(-4f, 24f);
                var promptTmp = promptGo.GetComponent<TextMeshProUGUI>();
                if (font != null) promptTmp.font = font;
                promptTmp.text = "选颜色涂一涂";
                promptTmp.fontSize = 17f;
                promptTmp.fontStyle = FontStyles.Bold;
                promptTmp.color = new Color(0.24f, 0.28f, 0.25f, 1f);
                promptTmp.alignment = TextAlignmentOptions.Left;
                promptTmp.enableWordWrapping = false;
                promptTmp.raycastTarget = false;
                mod.promptText = promptTmp;

                var swatchRowGo = new GameObject("SwatchRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
                var swatchRowRt = swatchRowGo.GetComponent<RectTransform>();
                swatchRowRt.SetParent(rootRt, false);
                swatchRowRt.anchorMin = new Vector2(0.46f, 0.5f);
                swatchRowRt.anchorMax = new Vector2(1f, 0.5f);
                swatchRowRt.offsetMin = new Vector2(4f, -10f);
                swatchRowRt.offsetMax = new Vector2(-14f, 28f);
                var hlg = swatchRowGo.GetComponent<HorizontalLayoutGroup>();
                hlg.spacing = 12f;
                hlg.childAlignment = TextAnchor.MiddleRight;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;
                mod.swatchRow = swatchRowRt;

                mod.swatchButtons = new Button[3];
                mod.swatchFills = new Image[3];
                mod.swatchSelectRings = new RectTransform[3];
                Color[] defaults =
                {
                    new Color(0.93f, 0.27f, 0.25f, 1f),
                    new Color(0.24f, 0.56f, 0.94f, 1f),
                    new Color(0.97f, 0.78f, 0.19f, 1f),
                };

                for (int i = 0; i < 3; i++)
                {
                    var btnGo = new GameObject("Swatch_" + i, typeof(RectTransform), typeof(Image), typeof(UIButtonSuper));
                    var btnRt = btnGo.GetComponent<RectTransform>();
                    btnRt.SetParent(swatchRowRt, false);
                    btnRt.sizeDelta = new Vector2(36f, 36f);

                    var outerImg = btnGo.GetComponent<Image>();
                    outerImg.sprite = circleSprite;
                    outerImg.color = Color.white;
                    outerImg.raycastTarget = true;

                    var ringGo = new GameObject("SelectRing", typeof(RectTransform), typeof(Image));
                    var ringRt = ringGo.GetComponent<RectTransform>();
                    ringRt.SetParent(btnRt, false);
                    ringRt.anchorMin = Vector2.zero;
                    ringRt.anchorMax = Vector2.one;
                    ringRt.offsetMin = new Vector2(-4f, -4f);
                    ringRt.offsetMax = new Vector2(4f, 4f);
                    var ringImg = ringGo.GetComponent<Image>();
                    ringImg.sprite = circleSprite;
                    ringImg.color = new Color(0.32f, 0.75f, 0.45f, 0.95f);
                    ringImg.raycastTarget = false;
                    ringGo.transform.SetAsFirstSibling();
                    ringGo.SetActive(false);

                    var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
                    var fillRt = fillGo.GetComponent<RectTransform>();
                    fillRt.SetParent(btnRt, false);
                    fillRt.anchorMin = Vector2.zero;
                    fillRt.anchorMax = Vector2.one;
                    fillRt.offsetMin = new Vector2(3f, 3f);
                    fillRt.offsetMax = new Vector2(-3f, -3f);
                    var fillImg = fillGo.GetComponent<Image>();
                    fillImg.sprite = circleSprite;
                    fillImg.color = defaults[i];
                    fillImg.raycastTarget = false;

                    var btn = btnGo.GetComponent<UIButtonSuper>();
                    btn.targetGraphic = outerImg;
                    mod.swatchButtons[i] = btn;
                    mod.swatchFills[i] = fillImg;
                    mod.swatchSelectRings[i] = ringRt;
                }

                var trackGo = new GameObject("ProgressTrack", typeof(RectTransform), typeof(Image));
                var trackRt = trackGo.GetComponent<RectTransform>();
                trackRt.SetParent(rootRt, false);
                trackRt.anchorMin = new Vector2(0f, 0f);
                trackRt.anchorMax = new Vector2(1f, 0f);
                trackRt.pivot = new Vector2(0.5f, 0f);
                trackRt.offsetMin = new Vector2(14f, 6f);
                trackRt.offsetMax = new Vector2(-14f, 16f);
                var trackImg = trackGo.GetComponent<Image>();
                trackImg.sprite = circleSprite;
                trackImg.type = Image.Type.Sliced;
                trackImg.color = new Color(0.86f, 0.84f, 0.78f, 1f);
                trackImg.raycastTarget = false;
                mod.progressTrack = trackRt;

                var fillBarGo = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
                var fillBarRt = fillBarGo.GetComponent<RectTransform>();
                fillBarRt.SetParent(trackRt, false);
                fillBarRt.anchorMin = Vector2.zero;
                fillBarRt.anchorMax = new Vector2(0f, 1f);
                fillBarRt.offsetMin = Vector2.zero;
                fillBarRt.offsetMax = Vector2.zero;
                var fillBarImg = fillBarGo.GetComponent<Image>();
                fillBarImg.sprite = circleSprite;
                fillBarImg.type = Image.Type.Sliced;
                fillBarImg.color = new Color(0.32f, 0.75f, 0.45f, 1f);
                fillBarImg.raycastTarget = false;
                mod.progressFill = fillBarRt;
                mod.progressFillImage = fillBarImg;

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }



        private static void BuildMultiDragControllerPrefab()
        {
            string sourcePath = ModularPrefabDir + "/L0ModDragController.prefab";
            string targetPath = ModularPrefabDir + "/L0ModMultiDragController.prefab";
            var sourcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
            if (sourcePrefab == null)
            {
                Debug.LogError("[L0WordCard] Missing L0ModDragController.prefab at " + sourcePath);
                return;
            }

            var root = UnityEngine.Object.Instantiate(sourcePrefab);
            root.name = "L0ModMultiDragController";
            try
            {
                var oldMod = root.GetComponent<L0PopupDragControllerModule>();
                RectTransform[] cards = oldMod != null ? oldMod.optionCards : new RectTransform[2];
                Image[] bgs = oldMod != null ? oldMod.cardBackgrounds : new Image[2];
                L0SpriteSequencePlayer[] players = oldMod != null ? oldMod.sequencePlayers : new L0SpriteSequencePlayer[2];
                L0DragOptionSurface[] surfaces = oldMod != null ? oldMod.dragSurfaces : new L0DragOptionSurface[2];

                if (oldMod != null) UnityEngine.Object.DestroyImmediate(oldMod);

                var newMod = root.AddComponent<L0PopupMultiDragControllerModule>();
                newMod.optionCards = cards;
                newMod.cardBackgrounds = bgs;
                newMod.sequencePlayers = players;
                newMod.dragSurfaces = surfaces;
                newMod.layout.preferredWidth = 430f;
                newMod.layout.preferredHeight = 176f;

                var rootRt = root.GetComponent<RectTransform>();
                if (rootRt != null) rootRt.sizeDelta = new Vector2(430f, 176f);
                var le = root.GetComponent<LayoutElement>();
                if (le != null)
                {
                    le.minHeight = 176f;
                    le.preferredHeight = 176f;
                }

                if (surfaces != null)
                {
                    for (int i = 0; i < surfaces.Length; i++)
                    {
                        if (surfaces[i] == null) continue;
                        surfaces[i].module = null;
                        surfaces[i].optionIndex = i;
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, targetPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        [MenuItem("Tools/Level 0/V14/10. Build 120 WordCard InteractionTypes", false, 211)]
        public static void ImportAndBuildWordCards()
        {
            BuildWordCards(null, "120 WordCard InteractionTypes");
        }

        [MenuItem("Tools/Level 0/V14/14. Rebuild Counter Word Cards", false, 214)]
        public static void RebuildCounterWordCards()
        {
            BuildWordCards(item => item.controllerKind == "Counter", "Counter WordCard InteractionTypes");
        }

        [MenuItem("Tools/Level 0/V14/15. Rebuild Parallel Animation Word Cards", false, 215)]
        public static void RebuildParallelWordCards()
        {
            BuildWordCards(item => item.parallelImageAssetPaths != null && item.parallelImageAssetPaths.Length >= 2,
                "Parallel Animation WordCard InteractionTypes");
        }

        // interaction category for asset filenames, authored from the exact
        // controllerKind + parallel count — never falls back to the legacy manifest
        // cardType field. unknown kinds return null so callers skip with a warning.
        private static string GetInteractionCategory(L0WordCardSpecItem item)
        {
            string baseName;
            switch (item.controllerKind)
            {
                case "Tap": baseName = "点击动画"; break;
                case "ToggleTap": baseName = "点击切换"; break;
                case "Hold": baseName = "长按动画"; break;
                case "HoldRelease": baseName = "长按释放"; break;
                case "Slider": baseName = "滑动切换"; break;
                case "Drag": baseName = "拖拽匹配"; break;
                case "MultiDrag": baseName = "多目标拖拽"; break;
                case "Counter": baseName = "点击计数"; break;
                case "ScratchColor": baseName = "选色上色"; break;
                case "ScratchWipe": baseName = "擦除变换"; break;
                default: return null;
            }
            bool parallel = item.parallelImageAssetPaths != null && item.parallelImageAssetPaths.Length >= 2;
            return parallel ? "联动" + baseName : baseName;
        }

        private static void BuildWordCards(Func<L0WordCardSpecItem, bool> filter, string label)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Directory.GetCurrentDirectory();
            string manifestSystemPath = Path.Combine(projectRoot, ManifestAssetPath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(manifestSystemPath))
            {
                Debug.LogError("[L0WordCard] Manifest not found: " + ManifestAssetPath);
                return;
            }

            string json = File.ReadAllText(manifestSystemPath);
            var specList = JsonUtility.FromJson<L0WordCardSpecList>(json);
            if (specList == null || specList.items == null || specList.items.Length == 0)
            {
                Debug.LogError("[L0WordCard] Manifest has 0 items.");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var uniqueSpritePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var uniqueAudioPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in specList.items)
            {
                if (filter != null && !filter(item)) continue;
                if (!string.IsNullOrEmpty(item.mainImageAssetPath)) uniqueSpritePaths.Add(item.mainImageAssetPath);
                if (!string.IsNullOrEmpty(item.secondMainImageAssetPath)) uniqueSpritePaths.Add(item.secondMainImageAssetPath);
                if (!string.IsNullOrEmpty(item.leftOptionImageAssetPath)) uniqueSpritePaths.Add(item.leftOptionImageAssetPath);
                if (!string.IsNullOrEmpty(item.rightOptionImageAssetPath)) uniqueSpritePaths.Add(item.rightOptionImageAssetPath);
                if (!string.IsNullOrEmpty(item.counterItemImageAssetPath)) uniqueSpritePaths.Add(item.counterItemImageAssetPath);
                if (!string.IsNullOrEmpty(item.counterSequenceImageAssetPath)) uniqueSpritePaths.Add(item.counterSequenceImageAssetPath);
                if (item.parallelImageAssetPaths != null)
                    foreach (string pp in item.parallelImageAssetPaths)
                        if (!string.IsNullOrEmpty(pp)) uniqueSpritePaths.Add(pp);
                if (!string.IsNullOrEmpty(item.audioAssetPath)) uniqueAudioPaths.Add(item.audioAssetPath);
            }

            int reimportedSprites = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string spritePath in uniqueSpritePaths)
                {
                    if (AssetImporter.GetAtPath(spritePath) is TextureImporter ti)
                    {
                        if (ti.textureType != TextureImporterType.Sprite ||
                            ti.spriteImportMode != SpriteImportMode.Single ||
                            !ti.alphaIsTransparency ||
                            ti.mipmapEnabled)
                        {
                            ti.textureType = TextureImporterType.Sprite;
                            ti.spriteImportMode = SpriteImportMode.Single;
                            ti.alphaIsTransparency = true;
                            ti.mipmapEnabled = false;
                            ti.SaveAndReimport();
                            reimportedSprites++;
                        }
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            if (reimportedSprites > 0)
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var viewImagePrefab = LoadModulePrefab("L0ModViewImage");
            var audioCtrlPrefab = LoadModulePrefab("L0ModAudioController");
            var buttonCtrlPrefab = LoadModulePrefab("L0ModButtonController");
            var sliderCtrlPrefab = LoadModulePrefab("L0ModSliderController");
            var dragCtrlPrefab = LoadModulePrefab("L0ModDragController");
            var multiDragCtrlPrefab = LoadModulePrefab("L0ModMultiDragController");
            var scratchCtrlPrefab = LoadModulePrefab("L0ModScratchController");

            EnsureFolder("Assets/Level0Assets/Data/InteractionTypes");
            EnsureFolder(OutputWordCardsDir);

            int builtCount = 0;
            int missingSprites = 0;
            int missingAudios = 0;

            foreach (var item in specList.items)
            {
                if (filter != null && !filter(item)) continue;
                string category = GetInteractionCategory(item);
                if (category == null)
                {
                    Debug.LogWarning("[L0WordCard] Skipping word '" + item.word + "': unknown controllerKind '" + item.controllerKind + "' (no interaction category)");
                    continue;
                }
                string assetPath = OutputWordCardsDir + "/" + L0InteractionTypeExporter.WordCardFileName(category, item.word) + ".asset";
                var asset = AssetDatabase.LoadAssetAtPath<L0InteractionType>(assetPath);
                bool isNew = asset == null;
                if (isNew) asset = ScriptableObject.CreateInstance<L0InteractionType>();

                var mainSprite = LoadSpriteChecked(item.mainImageAssetPath, ref missingSprites);
                var audioClip = LoadAudioChecked(item.audioAssetPath, ref missingAudios);

                bool isMultiDrag = item.controllerKind == "MultiDrag";
                bool hasParallelField = item.parallelImageAssetPaths != null && item.parallelImageAssetPaths.Length >= 1;
                bool isParallel = item.parallelImageAssetPaths != null && item.parallelImageAssetPaths.Length >= 2;
                if (hasParallelField && !isParallel)
                {
                    Debug.LogWarning("[L0WordCard] Skipping parallel word '" + item.word + "': parallelImageAssetPaths length must be 2 or 3 (got " + item.parallelImageAssetPaths.Length + ")");
                    continue;
                }
                if (isParallel && item.controllerKind != "Hold" && item.controllerKind != "HoldRelease" && item.controllerKind != "Slider")
                {
                    Debug.LogWarning("[L0WordCard] Skipping parallel word '" + item.word + "': unsupported controllerKind '" + item.controllerKind + "' (Hold/HoldRelease/Slider only)");
                    continue;
                }
                if (isParallel)
                {
                    int pcount = item.parallelImageAssetPaths.Length;
                    bool valid = pcount == 2 || pcount == 3;
                    if (valid)
                    {
                        for (int vi = 0; vi < pcount; vi++)
                        {
                            var pspr = LoadSpriteChecked(item.parallelImageAssetPaths[vi], ref missingSprites);
                            if (pspr == null) valid = false;
                        }
                    }
                    if (!valid)
                    {
                        Debug.LogWarning("[L0WordCard] Skipping parallel word '" + item.word + "': incomplete/invalid parallel sprites (count=" + pcount + ")");
                        continue;
                    }
                }
                Sprite counterSeqSprite = null;
                int counterCapN = 0;
                if (item.controllerKind == "Counter")
                {
                    counterCapN = item.targetCount >= 1 && item.targetCount <= 6 ? item.targetCount : Mathf.Clamp(item.maxCount, 1, 6);
                    counterSeqSprite = string.IsNullOrEmpty(item.counterSequenceImageAssetPath)
                        ? null : AssetDatabase.LoadAssetAtPath<Sprite>(item.counterSequenceImageAssetPath);
                    if (counterSeqSprite == null)
                    {
                        Debug.LogWarning("[L0WordCard] Skipping counter word '" + item.word + "': missing counter sequence atlas at " + item.counterSequenceImageAssetPath);
                        continue;
                    }
                    int ccols = counterCapN <= 3 ? counterCapN + 1 : 4;
                    int crows = Mathf.CeilToInt((counterCapN + 1) / (float)ccols);
                    if ((int)counterSeqSprite.rect.width % ccols != 0 || (int)counterSeqSprite.rect.height % crows != 0)
                    {
                        Debug.LogWarning("[L0WordCard] Skipping counter word '" + item.word + "': atlas dims " + counterSeqSprite.rect.width + "x" + counterSeqSprite.rect.height + " incompatible with grid " + ccols + "x" + crows);
                        continue;
                    }
                }
                var preservedTemplate = (!isNew && filter != null) ? asset.templateConfig : null;
                var preservedEntries = (!isNew && filter != null && asset.modules != null) ? asset.modules : null;
                asset.templateConfig = new L0PopupTemplateSettings
                {
                    title = !string.IsNullOrEmpty(item.title) ? item.title : (item.word + " · " + item.zh),
                    enablePassCondition = true,
                    passDismissDelay = 1.0f,
                    dismissSlideDuration = 0.42f,
                    enableEnterAnimation = true,
                    enterSlideDistance = 680f,
                    useCustomLayout = isMultiDrag || isParallel,
                    customPanelSize = isMultiDrag ? new Vector2(486f, 456f)
                        : isParallel ? new Vector2(Mathf.Max(item.parallelImageAssetPaths.Length * 180f + (item.parallelImageAssetPaths.Length - 1) * 12f, 360f) + 56f, 340f)
                        : new Vector2(416f, 340f),
                    customContentSize = isMultiDrag ? new Vector2(430f, 344f)
                        : isParallel ? new Vector2(Mathf.Max(item.parallelImageAssetPaths.Length * 180f + (item.parallelImageAssetPaths.Length - 1) * 12f, 360f), 228f)
                        : new Vector2(360f, 228f),
                    customContentAnchoredPosition = new Vector2(0f, -85f),
                };

                var entries = new List<L0InteractionModuleEntry>();

                if (isParallel)
                {
                    int pcount = item.parallelImageAssetPaths.Length;
                    for (int vi = 0; vi < pcount; vi++)
                    {
                        var psprite = AssetDatabase.LoadAssetAtPath<Sprite>(item.parallelImageAssetPaths[vi]);
                        var vsettings = BuildViewImageSettings(psprite, audioClip);
                        vsettings.reverseSequenceFrames = item.reverseParallelFrames;
                        float px = (vi - (pcount - 1) / 2f) * 192f;
                        entries.Add(new L0InteractionModuleEntry
                        {
                            modulePrefab = viewImagePrefab,
                            moduleConfig = vsettings,
                            moduleLayout = BuildCustomRectLayout(new Vector2(px, -74f), new Vector2(180f, 148f)),
                        });
                    }
                    entries.Add(new L0InteractionModuleEntry
                    {
                        modulePrefab = audioCtrlPrefab,
                        moduleConfig = new L0AudioControllerSettings
                        {
                            targetMode = L0ControllerTargetMode.AllViewImagesInTemplate,
                            playAnimation = true,
                            playAudio = true,
                            attachBottomRightOffset = new Vector2(-26f, 26f),
                        },
                        moduleLayout = new L0ModuleTransformLayout { useCustomLayout = false },
                    });
                    Vector2 ctrlSize = new Vector2(220f, 56f);
                    L0PopupModuleSettings ctrlSettings;
                    L0PopupModuleBase ctrlPrefab = buttonCtrlPrefab;
                    switch (item.controllerKind)
                    {
                        case "HoldRelease":
                            ctrlSettings = new L0ButtonControllerSettings
                            {
                                targetMode = L0ControllerTargetMode.AllViewImagesInTemplate,
                                playAnimation = true,
                                playAudio = true,
                                buttonLabel = string.IsNullOrEmpty(item.buttonLabel) ? ("按住蓄力松开 · " + item.word) : item.buttonLabel,
                                quickTapMaxSeconds = 0.18f,
                                tapStartFrame = 0,
                                tapEndFrame = 1,
                                tapPlayDuration = 0.2f,
                                holdDurationSeconds = item.holdDurationSeconds > 0.1f ? item.holdDurationSeconds : 0.9f,
                                holdStartFrame = 0,
                                holdEndFrame = 1,
                                releaseAfterHoldSeconds = item.releaseAfterHoldSeconds > 0.1f ? item.releaseAfterHoldSeconds : 0.8f,
                                releaseStartFrame = 2,
                                releaseEndFrame = 3,
                                releasePlayDuration = 0.45f,
                                audioTiming = L0ButtonAudioTiming.OnLongPressRelease,
                                passTrigger = L0ButtonPassTrigger.OnLongPressRelease,
                                toggleOnQuickTap = false,
                            };
                            break;
                        case "Slider":
                            ctrlPrefab = sliderCtrlPrefab;
                            ctrlSettings = new L0SliderControllerSettings
                            {
                                targetMode = L0ControllerTargetMode.AllViewImagesInTemplate,
                                playAnimation = true,
                                playAudio = true,
                                slideDamping = 0.08f,
                                lockThreshold = 0.98f,
                                unlockDragThreshold = 0.06f,
                                passHoldSeconds = 1.0f,
                            };
                            var srt = sliderCtrlPrefab != null ? sliderCtrlPrefab.transform as RectTransform : null;
                            if (srt != null && srt.sizeDelta.x > 1f) ctrlSize = srt.sizeDelta;
                            break;
                        default:
                            ctrlSettings = new L0ButtonControllerSettings
                            {
                                targetMode = L0ControllerTargetMode.AllViewImagesInTemplate,
                                playAnimation = true,
                                playAudio = true,
                                buttonLabel = string.IsNullOrEmpty(item.buttonLabel) ? ("按住不放 · " + item.word) : item.buttonLabel,
                                quickTapMaxSeconds = 0.18f,
                                tapStartFrame = 0,
                                tapEndFrame = 1,
                                tapPlayDuration = 0.25f,
                                holdDurationSeconds = item.holdDurationSeconds > 0.1f ? item.holdDurationSeconds : 1.2f,
                                holdStartFrame = 0,
                                holdEndFrame = 3,
                                releaseAfterHoldSeconds = 1.2f,
                                releaseStartFrame = 3,
                                releaseEndFrame = 3,
                                releasePlayDuration = 0.2f,
                                audioTiming = L0ButtonAudioTiming.OnHoldComplete,
                                passTrigger = L0ButtonPassTrigger.OnHoldComplete,
                                toggleOnQuickTap = false,
                            };
                            break;
                    }
                    entries.Add(new L0InteractionModuleEntry
                    {
                        modulePrefab = ctrlPrefab,
                        moduleConfig = ctrlSettings,
                        moduleLayout = BuildCustomRectLayout(new Vector2(0f, -186f), ctrlSize),
                    });
                }
                else if (isMultiDrag)
                {
                    var secondSprite = LoadSpriteChecked(item.secondMainImageAssetPath, ref missingSprites);
                    var leftOptSprite = LoadSpriteChecked(item.leftOptionImageAssetPath, ref missingSprites);
                    var rightOptSprite = LoadSpriteChecked(item.rightOptionImageAssetPath, ref missingSprites);

                    entries.Add(new L0InteractionModuleEntry
                    {
                        modulePrefab = viewImagePrefab,
                        moduleConfig = BuildViewImageSettings(mainSprite, audioClip),
                        moduleLayout = BuildCustomRectLayout(new Vector2(-112f, -76f), new Vector2(206f, 148f)),
                    });
                    entries.Add(new L0InteractionModuleEntry
                    {
                        modulePrefab = viewImagePrefab,
                        moduleConfig = BuildViewImageSettings(secondSprite, audioClip),
                        moduleLayout = BuildCustomRectLayout(new Vector2(112f, -76f), new Vector2(206f, 148f)),
                    });
                    entries.Add(new L0InteractionModuleEntry
                    {
                        modulePrefab = audioCtrlPrefab,
                        moduleConfig = new L0AudioControllerSettings
                        {
                            targetMode = L0ControllerTargetMode.AllViewImagesInTemplate,
                            playAnimation = true,
                            playAudio = true,
                            attachBottomRightOffset = new Vector2(-26f, 26f),
                        },
                        moduleLayout = new L0ModuleTransformLayout { useCustomLayout = false },
                    });
                    entries.Add(new L0InteractionModuleEntry
                    {
                        modulePrefab = multiDragCtrlPrefab,
                        moduleConfig = new L0MultiDragControllerSettings
                        {
                            targetMode = L0ControllerTargetMode.AllViewImagesInTemplate,
                            playAnimation = true,
                            playAudio = true,
                            options = new[]
                            {
                                BuildImageOption(leftOptSprite),
                                BuildImageOption(rightOptSprite),
                            },
                            targetIndices = new[] { 0, 1 },
                        },
                        moduleLayout = BuildCustomRectLayout(new Vector2(0f, -254f), new Vector2(430f, 176f)),
                    });
                }
                else
                {
                    bool isCounter = item.controllerKind == "Counter";
                    int counterN = counterCapN;
                    var mainViewSettings = BuildViewImageSettings(isCounter ? counterSeqSprite : mainSprite, audioClip);
                    if (isCounter)
                    {
                        int cols = counterN <= 3 ? counterN + 1 : 4;
                        int rows = Mathf.CeilToInt((counterN + 1) / (float)cols);
                        mainViewSettings.useSpriteSheetAnimation = true;
                        mainViewSettings.columns = cols;
                        mainViewSettings.rows = rows;
                        mainViewSettings.fps = 4f;
                    }
                    entries.Add(new L0InteractionModuleEntry
                    {
                        modulePrefab = viewImagePrefab,
                        moduleConfig = mainViewSettings,
                        moduleLayout = new L0ModuleTransformLayout(),
                    });
                    entries.Add(new L0InteractionModuleEntry
                    {
                        modulePrefab = audioCtrlPrefab,
                        moduleConfig = new L0AudioControllerSettings
                        {
                            targetMode = L0ControllerTargetMode.AboveViewImage,
                            playAnimation = !isCounter && item.controllerKind != "ScratchColor" && item.controllerKind != "ScratchWipe",
                            playAudio = true,
                            attachBottomRightOffset = new Vector2(-32f, 32f),
                        },
                        moduleLayout = new L0ModuleTransformLayout(),
                    });

                    switch (item.controllerKind)
                    {
                        case "Tap":
                            entries.Add(new L0InteractionModuleEntry
                            {
                                modulePrefab = buttonCtrlPrefab,
                                moduleConfig = new L0ButtonControllerSettings
                                {
                                    targetMode = L0ControllerTargetMode.AboveViewImage,
                                    playAnimation = true,
                                    playAudio = true,
                                    buttonLabel = string.IsNullOrEmpty(item.buttonLabel) ? ("点一点 · " + item.word) : item.buttonLabel,
                                    quickTapMaxSeconds = 0.35f,
                                    tapStartFrame = 0,
                                    tapEndFrame = 3,
                                    tapPlayDuration = 0.55f,
                                    holdDurationSeconds = 1.2f,
                                    holdStartFrame = 0,
                                    holdEndFrame = 3,
                                    releaseAfterHoldSeconds = 1.2f,
                                    releaseStartFrame = 3,
                                    releaseEndFrame = 0,
                                    releasePlayDuration = 0.4f,
                                    audioTiming = L0ButtonAudioTiming.OnQuickTap,
                                    passTrigger = L0ButtonPassTrigger.OnQuickTap,
                                    toggleOnQuickTap = false,
                                },
                                moduleLayout = new L0ModuleTransformLayout(),
                            });
                            break;

                        case "ToggleTap":
                            entries.Add(new L0InteractionModuleEntry
                            {
                                modulePrefab = buttonCtrlPrefab,
                                moduleConfig = new L0ButtonControllerSettings
                                {
                                    targetMode = L0ControllerTargetMode.AboveViewImage,
                                    playAnimation = true,
                                    playAudio = true,
                                    buttonLabel = string.IsNullOrEmpty(item.buttonLabel) ? ("点击切换 · " + item.word) : item.buttonLabel,
                                    quickTapMaxSeconds = 0.35f,
                                    tapStartFrame = 0,
                                    tapEndFrame = 3,
                                    tapPlayDuration = 0.5f,
                                    holdDurationSeconds = 1.2f,
                                    holdStartFrame = 0,
                                    holdEndFrame = 3,
                                    releaseAfterHoldSeconds = 1.2f,
                                    releaseStartFrame = 3,
                                    releaseEndFrame = 0,
                                    releasePlayDuration = 0.4f,
                                    audioTiming = L0ButtonAudioTiming.OnQuickTap,
                                    passTrigger = L0ButtonPassTrigger.OnQuickTap,
                                    toggleOnQuickTap = true,
                                },
                                moduleLayout = new L0ModuleTransformLayout(),
                            });
                            break;

                        case "Hold":
                            entries.Add(new L0InteractionModuleEntry
                            {
                                modulePrefab = buttonCtrlPrefab,
                                moduleConfig = new L0ButtonControllerSettings
                                {
                                    targetMode = L0ControllerTargetMode.AboveViewImage,
                                    playAnimation = true,
                                    playAudio = true,
                                    buttonLabel = string.IsNullOrEmpty(item.buttonLabel) ? ("按住不放 · " + item.word) : item.buttonLabel,
                                    quickTapMaxSeconds = 0.18f,
                                    tapStartFrame = 0,
                                    tapEndFrame = 1,
                                    tapPlayDuration = 0.25f,
                                    holdDurationSeconds = item.holdDurationSeconds > 0.1f ? item.holdDurationSeconds : 1.2f,
                                    holdStartFrame = 0,
                                    holdEndFrame = 3,
                                    releaseAfterHoldSeconds = 1.2f,
                                    releaseStartFrame = 3,
                                    releaseEndFrame = 3,
                                    releasePlayDuration = 0.2f,
                                    audioTiming = L0ButtonAudioTiming.OnHoldComplete,
                                    passTrigger = L0ButtonPassTrigger.OnHoldComplete,
                                    toggleOnQuickTap = false,
                                },
                                moduleLayout = new L0ModuleTransformLayout(),
                            });
                            break;

                        case "HoldRelease":
                            entries.Add(new L0InteractionModuleEntry
                            {
                                modulePrefab = buttonCtrlPrefab,
                                moduleConfig = new L0ButtonControllerSettings
                                {
                                    targetMode = L0ControllerTargetMode.AboveViewImage,
                                    playAnimation = true,
                                    playAudio = true,
                                    buttonLabel = string.IsNullOrEmpty(item.buttonLabel) ? ("按住蓄力松开 · " + item.word) : item.buttonLabel,
                                    quickTapMaxSeconds = 0.18f,
                                    tapStartFrame = 0,
                                    tapEndFrame = 1,
                                    tapPlayDuration = 0.2f,
                                    holdDurationSeconds = item.holdDurationSeconds > 0.1f ? item.holdDurationSeconds : 0.9f,
                                    holdStartFrame = 0,
                                    holdEndFrame = 1,
                                    releaseAfterHoldSeconds = item.releaseAfterHoldSeconds > 0.1f ? item.releaseAfterHoldSeconds : 0.8f,
                                    releaseStartFrame = 2,
                                    releaseEndFrame = 3,
                                    releasePlayDuration = 0.45f,
                                    audioTiming = L0ButtonAudioTiming.OnLongPressRelease,
                                    passTrigger = L0ButtonPassTrigger.OnLongPressRelease,
                                    toggleOnQuickTap = false,
                                },
                                moduleLayout = new L0ModuleTransformLayout(),
                            });
                            break;

                        case "Slider":
                            entries.Add(new L0InteractionModuleEntry
                            {
                                modulePrefab = sliderCtrlPrefab,
                                moduleConfig = new L0SliderControllerSettings
                                {
                                    targetMode = L0ControllerTargetMode.AboveViewImage,
                                    playAnimation = true,
                                    playAudio = true,
                                    slideDamping = 0.08f,
                                    lockThreshold = 0.98f,
                                    unlockDragThreshold = 0.06f,
                                    passHoldSeconds = 1.0f,
                                },
                                moduleLayout = new L0ModuleTransformLayout(),
                            });
                            break;

                        case "Drag":
                            var leftOpt = LoadSpriteChecked(item.leftOptionImageAssetPath, ref missingSprites);
                            var rightOpt = LoadSpriteChecked(item.rightOptionImageAssetPath, ref missingSprites);
                            entries.Add(new L0InteractionModuleEntry
                            {
                                modulePrefab = dragCtrlPrefab,
                                moduleConfig = new L0DragControllerSettings
                                {
                                    targetMode = L0ControllerTargetMode.AboveViewImage,
                                    playAnimation = true,
                                    playAudio = true,
                                    leftOption = BuildImageOption(leftOpt),
                                    rightOption = BuildImageOption(rightOpt),
                                    correctIndex = Mathf.Clamp(item.correctOptionIndex, 0, 1),
                                },
                                moduleLayout = new L0ModuleTransformLayout(),
                            });
                            break;

                        case "ScratchColor":
                        case "ScratchWipe":
                            var colors = ParseColors(item.swatchHexes);
                            entries.Add(new L0InteractionModuleEntry
                            {
                                modulePrefab = scratchCtrlPrefab,
                                moduleConfig = new L0ScratchControllerSettings
                                {
                                    targetMode = L0ControllerTargetMode.AboveViewImage,
                                    playAnimation = true,
                                    playAudio = true,
                                    mode = item.controllerKind == "ScratchColor" ? L0ScratchMode.ColorWithSwatch : L0ScratchMode.WipeStateChange,
                                    promptLabel = string.IsNullOrEmpty(item.promptLabel)
                                        ? (item.controllerKind == "ScratchColor" ? "选颜色涂一涂" : "擦一擦改变状态")
                                        : item.promptLabel,
                                    swatchColors = colors,
                                    correctSwatchIndex = Mathf.Clamp(item.correctSwatchIndex, 0, Mathf.Max(0, colors.Length - 1)),
                                    clearThreshold = item.clearThreshold > 0.1f ? item.clearThreshold : 0.48f,
                                    brushRadius = 24f,
                                },
                                moduleLayout = new L0ModuleTransformLayout(),
                            });
                            break;

                        case "Counter":
                        {
                            int n = counterCapN;
                            entries.Add(new L0InteractionModuleEntry
                            {
                                modulePrefab = buttonCtrlPrefab,
                                moduleConfig = new L0ButtonControllerSettings
                                {
                                    targetMode = L0ControllerTargetMode.AboveViewImage,
                                    playAnimation = true,
                                    playAudio = true,
                                    buttonLabel = "+",
                                    quickTapMaxSeconds = 0.35f,
                                    tapStartFrame = 0,
                                    tapEndFrame = n,
                                    tapPlayDuration = 0.2f,
                                    audioTiming = L0ButtonAudioTiming.OnQuickTap,
                                    passTrigger = L0ButtonPassTrigger.OnQuickTap,
                                    toggleOnQuickTap = false,
                                    stepOneFramePerTap = true,
                                },
                                moduleLayout = new L0ModuleTransformLayout(),
                            });
                            break;
                        }
                    }
                }

                bool structureMatch = preservedEntries != null && preservedEntries.Length == entries.Count;
                if (structureMatch)
                {
                    for (int pi = 0; pi < entries.Count; pi++)
                    {
                        if (entries[pi] == null || preservedEntries[pi] == null || preservedEntries[pi].modulePrefab != entries[pi].modulePrefab)
                        {
                            structureMatch = false;
                            break;
                        }
                    }
                }
                bool layoutModeMatch = preservedTemplate != null && preservedTemplate.useCustomLayout == asset.templateConfig.useCustomLayout;
                if (structureMatch && layoutModeMatch) asset.templateConfig = preservedTemplate;
                if (structureMatch && layoutModeMatch)
                {
                    for (int pi = 0; pi < entries.Count; pi++)
                    {
                        if (entries[pi] != null && preservedEntries[pi].moduleLayout != null)
                            entries[pi].moduleLayout = preservedEntries[pi].moduleLayout;
                    }
                }
                asset.modules = entries.ToArray();
                if (isNew) AssetDatabase.CreateAsset(asset, assetPath);
                EditorUtility.SetDirty(asset);
                builtCount++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[L0WordCard] Built {builtCount} {label} in {OutputWordCardsDir} | missingSprites={missingSprites} | missingAudios={missingAudios}");
        }

        private static L0ViewImageSettings BuildViewImageSettings(Sprite sprite, AudioClip clip)
        {
            return new L0ViewImageSettings
            {
                sprite = sprite,
                useSpriteSheetAnimation = true,
                columns = 2,
                rows = 2,
                fps = 4f,
                customFrames = Array.Empty<Sprite>(),
                replayAudio = clip,
            };
        }

        private static L0ImageOptionConfig BuildImageOption(Sprite sprite)
        {
            return new L0ImageOptionConfig
            {
                sprite = sprite,
                useSpriteSheetAnimation = true,
                columns = 2,
                rows = 2,
                fps = 4f,
                customFrames = Array.Empty<Sprite>(),
            };
        }

        private static L0ModuleTransformLayout BuildCustomRectLayout(Vector2 anchoredPos, Vector2 sizeDelta)
        {
            return new L0ModuleTransformLayout
            {
                useCustomLayout = true,
                anchorMin = new Vector2(0.5f, 1f),
                anchorMax = new Vector2(0.5f, 1f),
                pivot = new Vector2(0.5f, 0.5f),
                anchoredPosition = anchoredPos,
                sizeDelta = sizeDelta,
                localScale = Vector3.one,
            };
        }

        private static Color[] ParseColors(string[] hexes)
        {
            if (hexes == null || hexes.Length == 0)
            {
                return new[]
                {
                    new Color(0.93f, 0.27f, 0.25f, 1f),
                    new Color(0.24f, 0.56f, 0.94f, 1f),
                    new Color(0.97f, 0.78f, 0.19f, 1f),
                };
            }

            var result = new Color[hexes.Length];
            for (int i = 0; i < hexes.Length; i++)
            {
                if (!ColorUtility.TryParseHtmlString(hexes[i], out Color c))
                    c = Color.white;
                c.a = 1f;
                result[i] = c;
            }
            return result;
        }

        private static L0PopupModuleBase LoadModulePrefab(string name)
        {
            string path = ModularPrefabDir + "/" + name + ".prefab";
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null)
            {
                Debug.LogError("[L0WordCard] Missing module prefab: " + path);
                return null;
            }
            return go.GetComponent<L0PopupModuleBase>();
        }

        private static Sprite LoadSpriteChecked(string path, ref int missing)
        {
            if (string.IsNullOrEmpty(path)) { missing++; return null; }
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null)
            {
                Debug.LogWarning("[L0WordCard] Missing Sprite at " + path);
                missing++;
            }
            return s;
        }

        private static AudioClip LoadAudioChecked(string path, ref int missing)
        {
            if (string.IsNullOrEmpty(path)) { missing++; return null; }
            var a = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (a == null)
            {
                Debug.LogWarning("[L0WordCard] Missing AudioClip at " + path);
                missing++;
            }
            return a;
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder)) return;
            var parts = assetFolder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
