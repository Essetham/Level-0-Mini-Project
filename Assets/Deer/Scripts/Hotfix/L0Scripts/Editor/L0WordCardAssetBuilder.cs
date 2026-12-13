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
            BuildCounterControllerPrefab(font, innerSprite, primaryBtnSprite, secondaryBtnSprite);
            BuildMultiDragControllerPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[L0WordCard] Built L0ModScratchController, L0ModCounterController, L0ModMultiDragController prefabs.");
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
                promptRt.offsetMin = new Vector2(14f, -14f);
                promptRt.offsetMax = new Vector2(-4f, 18f);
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
                swatchRowRt.offsetMin = new Vector2(4f, -16f);
                swatchRowRt.offsetMax = new Vector2(-14f, 22f);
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
                trackRt.offsetMin = new Vector2(14f, 7f);
                trackRt.offsetMax = new Vector2(-14f, 15f);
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

        private static void BuildCounterControllerPrefab(TMP_FontAsset font, Sprite innerSprite, Sprite primarySprite, Sprite secondarySprite)
        {
            string prefabPath = ModularPrefabDir + "/L0ModCounterController.prefab";
            var root = new GameObject("L0ModCounterController", typeof(RectTransform), typeof(LayoutElement), typeof(L0PopupCounterControllerModule));
            try
            {
                var rootRt = root.GetComponent<RectTransform>();
                rootRt.sizeDelta = new Vector2(360f, 64f);

                var le = root.GetComponent<LayoutElement>();
                le.minWidth = 360f;
                le.minHeight = 64f;
                le.preferredWidth = 360f;
                le.preferredHeight = 64f;

                var mod = root.GetComponent<L0PopupCounterControllerModule>();
                mod.layout.preferredWidth = 360f;
                mod.layout.preferredHeight = 64f;

                var minusBtn = CreateCounterStepButton(rootRt, "MinusButton", "-", new Vector2(-118f, 0f), secondarySprite, font, new Color(0.34f, 0.36f, 0.34f, 1f));
                var plusBtn = CreateCounterStepButton(rootRt, "PlusButton", "+", new Vector2(118f, 0f), primarySprite, font, Color.white);

                var badgeGo = new GameObject("CountBadge", typeof(RectTransform), typeof(Image));
                var badgeRt = badgeGo.GetComponent<RectTransform>();
                badgeRt.SetParent(rootRt, false);
                badgeRt.anchorMin = badgeRt.anchorMax = badgeRt.pivot = new Vector2(0.5f, 0.5f);
                badgeRt.anchoredPosition = Vector2.zero;
                badgeRt.sizeDelta = new Vector2(138f, 54f);
                var badgeImg = badgeGo.GetComponent<Image>();
                badgeImg.sprite = innerSprite;
                badgeImg.type = innerSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                badgeImg.color = mod.normalBadgeColor;
                badgeImg.raycastTarget = false;

                var countTxtGo = new GameObject("CountText", typeof(RectTransform), typeof(TextMeshProUGUI));
                var countTxtRt = countTxtGo.GetComponent<RectTransform>();
                countTxtRt.SetParent(badgeRt, false);
                countTxtRt.anchorMin = Vector2.zero;
                countTxtRt.anchorMax = Vector2.one;
                countTxtRt.offsetMin = Vector2.zero;
                countTxtRt.offsetMax = Vector2.zero;
                var countTmp = countTxtGo.GetComponent<TextMeshProUGUI>();
                if (font != null) countTmp.font = font;
                countTmp.text = "0";
                countTmp.fontSize = 30f;
                countTmp.fontStyle = FontStyles.Bold;
                countTmp.color = new Color(0.2f, 0.24f, 0.22f, 1f);
                countTmp.alignment = TextAlignmentOptions.Center;
                countTmp.raycastTarget = false;

                mod.minusButton = minusBtn;
                mod.plusButton = plusBtn;
                mod.countBadgeBg = badgeImg;
                mod.countText = countTmp;

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Button CreateCounterStepButton(RectTransform parent, string name, string symbol, Vector2 pos, Sprite bgSprite, TMP_FontAsset font, Color labelColor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(UIButtonSuper));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(76f, 54f);

            var img = go.GetComponent<Image>();
            img.sprite = bgSprite;
            img.type = bgSprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;
            img.raycastTarget = true;

            var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.SetParent(rt, false);
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;
            var tmp = labelGo.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = symbol;
            tmp.fontSize = 30f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = labelColor;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;

            var btn = go.GetComponent<UIButtonSuper>();
            btn.targetGraphic = img;
            return btn;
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
                if (!string.IsNullOrEmpty(item.mainImageAssetPath)) uniqueSpritePaths.Add(item.mainImageAssetPath);
                if (!string.IsNullOrEmpty(item.secondMainImageAssetPath)) uniqueSpritePaths.Add(item.secondMainImageAssetPath);
                if (!string.IsNullOrEmpty(item.leftOptionImageAssetPath)) uniqueSpritePaths.Add(item.leftOptionImageAssetPath);
                if (!string.IsNullOrEmpty(item.rightOptionImageAssetPath)) uniqueSpritePaths.Add(item.rightOptionImageAssetPath);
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
            var counterCtrlPrefab = LoadModulePrefab("L0ModCounterController");

            EnsureFolder("Assets/Level0Assets/Data/InteractionTypes");
            EnsureFolder(OutputWordCardsDir);

            int builtCount = 0;
            int missingSprites = 0;
            int missingAudios = 0;

            foreach (var item in specList.items)
            {
                string assetPath = OutputWordCardsDir + "/" + item.word + ".asset";
                var asset = AssetDatabase.LoadAssetAtPath<L0InteractionType>(assetPath);
                bool isNew = asset == null;
                if (isNew) asset = ScriptableObject.CreateInstance<L0InteractionType>();

                var mainSprite = LoadSpriteChecked(item.mainImageAssetPath, ref missingSprites);
                var audioClip = LoadAudioChecked(item.audioAssetPath, ref missingAudios);

                bool isMultiDrag = item.controllerKind == "MultiDrag";
                asset.templateConfig = new L0PopupTemplateSettings
                {
                    title = !string.IsNullOrEmpty(item.title) ? item.title : (item.word + " · " + item.zh),
                    enablePassCondition = true,
                    passDismissDelay = 1.0f,
                    dismissSlideDuration = 0.42f,
                    enableEnterAnimation = true,
                    enterSlideDistance = 680f,
                    useCustomLayout = isMultiDrag,
                    customPanelSize = isMultiDrag ? new Vector2(486f, 456f) : new Vector2(416f, 340f),
                    customContentSize = isMultiDrag ? new Vector2(430f, 344f) : new Vector2(360f, 228f),
                    customContentAnchoredPosition = new Vector2(0f, -85f),
                };

                var entries = new List<L0InteractionModuleEntry>();

                if (isMultiDrag)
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
                    entries.Add(new L0InteractionModuleEntry
                    {
                        modulePrefab = viewImagePrefab,
                        moduleConfig = BuildViewImageSettings(mainSprite, audioClip),
                        moduleLayout = new L0ModuleTransformLayout(),
                    });
                    entries.Add(new L0InteractionModuleEntry
                    {
                        modulePrefab = audioCtrlPrefab,
                        moduleConfig = new L0AudioControllerSettings
                        {
                            targetMode = L0ControllerTargetMode.AboveViewImage,
                            playAnimation = true,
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
                            entries.Add(new L0InteractionModuleEntry
                            {
                                modulePrefab = counterCtrlPrefab,
                                moduleConfig = new L0CounterControllerSettings
                                {
                                    targetMode = L0ControllerTargetMode.AboveViewImage,
                                    playAnimation = true,
                                    playAudio = true,
                                    initialCount = Mathf.Max(0, item.initialCount),
                                    targetCount = Mathf.Max(1, item.targetCount),
                                    maxCount = Mathf.Max(item.targetCount, item.maxCount > 0 ? item.maxCount : 6),
                                    passHoldSeconds = 0.75f,
                                },
                                moduleLayout = new L0ModuleTransformLayout(),
                            });
                            break;
                    }
                }

                asset.modules = entries.ToArray();
                if (isNew) AssetDatabase.CreateAsset(asset, assetPath);
                EditorUtility.SetDirty(asset);
                builtCount++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[L0WordCard] Built {builtCount} WordCard InteractionTypes in {OutputWordCardsDir} | missingSprites={missingSprites} | missingAudios={missingAudios}");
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
