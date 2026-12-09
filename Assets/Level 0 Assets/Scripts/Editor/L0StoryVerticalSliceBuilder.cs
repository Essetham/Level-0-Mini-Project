using System.IO;
using L0Demo.Story;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace L0Demo.Editor
{
    public static class L0StoryVerticalSliceBuilder
    {
        private const string ScenePath = "Assets/Level 0 Assets/Scenes/L0StoryVerticalSlice.unity";
        private const string UiPath = "Assets/Level 0 Assets/Art/StorySlice/Slices/";
        private const string IconPath = "Assets/Level 0 Assets/Art/StorySlice/Icons/";
        private const string PosterPath = "Assets/Level 0 Assets/Art/Generated/Posters/";

        [MenuItem("Tools/Level 0/Story Slice/1. Build Persistent UI Scene", false, 100)]
        public static void BuildPersistentUiScene()
        {
            var font = LoadFont();
            var rounded32 = LoadSprite(UiPath + "slice_panel_32.png");
            var rounded20 = LoadSprite(UiPath + "slice_card_24.png");
            var rounded16 = LoadSprite(UiPath + "slice_pill_48.png");
            var circle = LoadSprite(UiPath + "slice_circle.png");
            var iconBack = LoadSprite(IconPath + "icon_back.png");
            var iconSound = LoadSprite(IconPath + "icon_sound.png");
            var iconSoundMuted = LoadSprite(IconPath + "icon_sound_muted.png");
            var iconPause = LoadSprite(IconPath + "icon_pause.png");
            var iconHelp = LoadSprite(IconPath + "icon_help.png");
            var iconReplay = LoadSprite(IconPath + "icon_replay.png");
            var iconPrev = LoadSprite(IconPath + "icon_prev.png");
            var iconNext = LoadSprite(IconPath + "icon_next.png");
            var iconChevronUp = LoadSprite(IconPath + "icon_chevron_up.png");
            var iconChevronDown = LoadSprite(IconPath + "icon_chevron_down.png");
            var portrait = LoadSprite(PosterPath + "luna_portrait.png");
            var backdrop = LoadSprite(PosterPath + "story_luna_01.png");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Hex("#F3EDDF");
            cameraGo.AddComponent<AudioListener>();

            var eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var canvasGo = new GameObject("StoryCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2048f, 1536f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.matchWidthOrHeight = 0.5f;
            var controller = canvasGo.AddComponent<L0StorySliceController>();
            var canvasT = canvasGo.transform;

            // 1. Stage layer.
            var stageLayer = Stretch("StageLayer", canvasT);
            var backdropRt = Stretch("StageBackdrop", stageLayer);
            var backdropImg = AddImage(backdropRt.gameObject, backdrop, Color.white, false, true);
            backdropImg.raycastTarget = false;

            var wakeLayer = Stretch("WakeEffectsLayer", stageLayer);
            AnchorPoint("WakeTurnLight", wakeLayer, new Vector2(0.22f, 0.72f));
            AnchorPoint("WakeMagic", wakeLayer, new Vector2(0.73f, 0.58f));
            AnchorPoint("WakeCall", wakeLayer, new Vector2(0.50f, 0.34f));

            var hotspotsRoot = Stretch("HotspotsLayer", stageLayer).gameObject;
            var hotspotLabels = new TMP_Text[3];
            hotspotLabels[0] = CreateHotspot(hotspotsRoot.transform, "Hotspot_Book", new Vector2(0.30f, 0.47f), "book · 书", rounded20, font);
            hotspotLabels[1] = CreateHotspot(hotspotsRoot.transform, "Hotspot_Ball", new Vector2(0.71f, 0.31f), "ball · 皮球", rounded20, font);
            hotspotLabels[2] = CreateHotspot(hotspotsRoot.transform, "Hotspot_Luna", new Vector2(0.51f, 0.57f), "Luna · 露娜", rounded20, font);
            hotspotsRoot.SetActive(false);

            var hoverLabel = Rect("HoverLabel", stageLayer, new Vector2(0.34f, 0.58f), new Vector2(0.34f, 0.58f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330f, 78f));
            var hoverBg = AddImage(hoverLabel.gameObject, rounded20, Hex("#FFFDF7F2"), true);
            hoverBg.raycastTarget = false;
            var hoverText = CreateText("Label", hoverLabel, "bed · 床", 28f, Hex("#514337"), TextAlignmentOptions.Center, font, true);
            StretchExisting(hoverText.rectTransform, 12f, 4f, 12f, 4f);
            hoverLabel.gameObject.SetActive(false);

            // 2. Header layer.
            var header = Rect("HeaderLayer", canvasT, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 130f));

            var leadingBar = Rect("LeadingBar", header, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(500f, 130f));
            var btnBackRt = Rect("BtnBack", leadingBar, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -23f), new Vector2(84f, 84f));
            var btnBackBg = AddImage(btnBackRt.gameObject, circle, Hex("#FFFDF7E8"), true);
            var btnBack = MakeButton(btnBackRt.gameObject, btnBackBg);
            AddIcon(btnBackRt, iconBack, 38f, Hex("#5B493B"));

            var brandRt = Rect("BrandPill", leadingBar, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(128f, -28f), new Vector2(350f, 74f));
            var brandBg = AddImage(brandRt.gameObject, rounded20, Hex("#E8C989A8"), true);
            brandBg.raycastTarget = false;
            var brandLabel = CreateText("BrandLabel", brandRt, "LUNA'S ROOM · 露娜的房间", 25f, Hex("#5B493B"), TextAlignmentOptions.Center, font, true);
            StretchExisting(brandLabel.rectTransform, 16f, 3f, 16f, 3f);

            var wordStrip = Rect("WordStrip", header, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -27f), new Vector2(790f, 76f));
            var wordLayout = wordStrip.gameObject.AddComponent<HorizontalLayoutGroup>();
            wordLayout.spacing = 16f;
            wordLayout.childAlignment = TextAnchor.MiddleCenter;
            wordLayout.childControlWidth = true;
            wordLayout.childControlHeight = true;
            wordLayout.childForceExpandWidth = false;
            wordLayout.childForceExpandHeight = false;

            string[] words = { "sleep", "sun", "bear", "wake-up" };
            float[] widths = { 160f, 140f, 145f, 205f };
            var wordRoots = new GameObject[4];
            var wordLabels = new TMP_Text[4];
            var wordCounts = new TMP_Text[4];
            var wordBgs = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                CreateWordPill(wordStrip, words[i], widths[i], rounded20, rounded16, font,
                    out wordRoots[i], out wordLabels[i], out wordCounts[i], out wordBgs[i]);
            }

            var toolsBar = Rect("ToolsBar", header, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(230f, 130f));
            var btnSoundRt = Rect("BtnSound", toolsBar, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-128f, -23f), new Vector2(84f, 84f));
            var btnSoundBg = AddImage(btnSoundRt.gameObject, circle, Hex("#FFFDF7E8"), true);
            var btnSound = MakeButton(btnSoundRt.gameObject, btnSoundBg);
            var soundIconImage = AddIcon(btnSoundRt, iconSound, 40f, Hex("#5B493B"));
            var soundLabel = CreateText("SoundLabel", btnSoundRt, "有声", 15f, Hex("#756556"), TextAlignmentOptions.Center, font, true);
            soundLabel.rectTransform.anchorMin = new Vector2(0f, 0f);
            soundLabel.rectTransform.anchorMax = new Vector2(1f, 0f);
            soundLabel.rectTransform.pivot = new Vector2(0.5f, 0f);
            soundLabel.rectTransform.sizeDelta = new Vector2(0f, 24f);
            soundLabel.rectTransform.anchoredPosition = new Vector2(0f, 5f);

            var btnPauseRt = Rect("BtnPause", toolsBar, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -23f), new Vector2(84f, 84f));
            var btnPauseBg = AddImage(btnPauseRt.gameObject, circle, Hex("#FFFDF7E8"), true);
            var btnPause = MakeButton(btnPauseRt.gameObject, btnPauseBg);
            AddIcon(btnPauseRt, iconPause, 38f, Hex("#5B493B"));

            // 3. Bottom layer.
            var bottom = Rect("BottomLayer", canvasT, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 340f));

            var narration = Rect("NarrationBar", bottom, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 116f), new Vector2(1260f, 156f));
            var narrationBg = AddImage(narration.gameObject, rounded32, Hex("#FFFDF7"), true);
            narrationBg.raycastTarget = false;

            var btnReplayRt = Rect("BtnReplay", narration, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(70f, 0f), new Vector2(84f, 84f));
            var btnReplayBg = AddImage(btnReplayRt.gameObject, circle, Hex("#F3E5C9"), true);
            var btnReplay = MakeButton(btnReplayRt.gameObject, btnReplayBg);
            AddIcon(btnReplayRt, iconReplay, 39f, Hex("#6B5140"));

            var portraitRoot = Rect("SpeakerPortrait", narration, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(178f, 0f), new Vector2(96f, 96f));
            var portraitBg = AddImage(portraitRoot.gameObject, rounded16, Hex("#FFF2D9"), true);
            portraitBg.raycastTarget = false;
            var portraitImageRt = Stretch("PortraitImage", portraitRoot);
            StretchExisting(portraitImageRt, 5f, 5f, 5f, 5f);
            var portraitImage = AddImage(portraitImageRt.gameObject, portrait, Color.white, false, true);
            portraitImage.raycastTarget = false;
            portraitRoot.gameObject.SetActive(false);

            var captionCopy = Rect("CaptionCopy", narration, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(64f, 0f), new Vector2(850f, 132f));
            var captionBg = AddImage(captionCopy.gameObject, rounded20, new Color(1f, 1f, 1f, 0.015f), true);
            MakeButton(captionCopy.gameObject, captionBg);
            var primaryCaption = CreateText("PrimaryCaption", captionCopy, "Luna is sleeping in her cozy bed.\n露娜正在暖暖的被窝里睡觉。", 34f, Hex("#40352D"), TextAlignmentOptions.Center, font, true);
            StretchExisting(primaryCaption.rectTransform, 18f, 5f, 18f, 5f);

            var btnHelpRt = Rect("BtnHelp", narration, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-66f, 0f), new Vector2(84f, 84f));
            var btnHelpBg = AddImage(btnHelpRt.gameObject, circle, Hex("#F3E5C9"), true);
            var btnHelp = MakeButton(btnHelpRt.gameObject, btnHelpBg);
            AddIcon(btnHelpRt, iconHelp, 40f, Hex("#6B5140"));

            var translation = Rect("CaptionTranslation", narration, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(640f, 124f));
            var translationBg = AddImage(translation.gameObject, rounded20, Hex("#FFF6E4F5"), true);
            translationBg.raycastTarget = false;
            var translationHeading = CreateText("Heading", translation, "中文释义", 20f, Hex("#9A7250"), TextAlignmentOptions.Center, font, true);
            translationHeading.rectTransform.anchorMin = new Vector2(0f, 1f);
            translationHeading.rectTransform.anchorMax = new Vector2(1f, 1f);
            translationHeading.rectTransform.pivot = new Vector2(0.5f, 1f);
            translationHeading.rectTransform.sizeDelta = new Vector2(-28f, 32f);
            translationHeading.rectTransform.anchoredPosition = new Vector2(0f, -8f);
            var translationText = CreateText("Body", translation, "露娜正在暖暖的被窝里睡觉。", 27f, Hex("#514337"), TextAlignmentOptions.Center, font, false);
            translationText.rectTransform.anchorMin = new Vector2(0f, 0f);
            translationText.rectTransform.anchorMax = new Vector2(1f, 0f);
            translationText.rectTransform.pivot = new Vector2(0.5f, 0f);
            translationText.rectTransform.sizeDelta = new Vector2(-30f, 72f);
            translationText.rectTransform.anchoredPosition = new Vector2(0f, 8f);
            translation.gameObject.SetActive(false);

            var bookNav = Rect("BookNav", bottom, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 94f), new Vector2(990f, 108f));
            var bookLayout = bookNav.gameObject.AddComponent<HorizontalLayoutGroup>();
            bookLayout.spacing = 24f;
            bookLayout.childAlignment = TextAnchor.MiddleCenter;
            bookLayout.childControlWidth = true;
            bookLayout.childControlHeight = true;
            bookLayout.childForceExpandWidth = false;
            bookLayout.childForceExpandHeight = false;
            var btnPrev = CreateBookNavButton(bookNav, "BtnPrev", iconPrev, "上一页", false, rounded20, font, 300f);
            var btnPageReplay = CreateBookNavButton(bookNav, "BtnPageReplay", iconReplay, "重播本页", false, rounded20, font, 330f);
            var btnNext = CreateBookNavButton(bookNav, "BtnNext", iconNext, "下一页", true, rounded20, font, 300f);
            bookNav.gameObject.SetActive(false);

            var footerNote = CreateText("FooterNote", bottom, "Story Slice ready", 22f, Hex("#6E6256B3"), TextAlignmentOptions.Center, font, false);
            footerNote.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            footerNote.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            footerNote.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            footerNote.rectTransform.sizeDelta = new Vector2(1100f, 44f);
            footerNote.rectTransform.anchoredPosition = new Vector2(0f, 22f);

            // 4. Modal mount.
            var modalLayer = Stretch("ModalLayer", canvasT);

            // 5. Collapsible test HUD.
            var testPanel = Rect("TestControlsBar", canvasT, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -154f), new Vector2(380f, 620f));
            var testBg = AddImage(testPanel.gameObject, rounded20, Hex("#2D2A26E0"), true);
            testBg.raycastTarget = true;

            var testHeader = Rect("Header", testPanel, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 56f));
            var testTitle = CreateText("Title", testHeader, "Story Slice Test", 22f, Hex("#FFF6E4"), TextAlignmentOptions.Left, font, true);
            testTitle.rectTransform.anchorMin = new Vector2(0f, 0f);
            testTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            testTitle.rectTransform.offsetMin = new Vector2(16f, 0f);
            testTitle.rectTransform.offsetMax = new Vector2(-58f, 0f);

            var toggleRt = Rect("BtnToggleTestPanel", testHeader, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-29f, 0f), new Vector2(42f, 38f));
            var toggleBg = AddImage(toggleRt.gameObject, rounded16, Hex("#FFF6E433"), true);
            var btnToggleTestPanel = MakeButton(toggleRt.gameObject, toggleBg);
            var toggleIcon = AddIcon(toggleRt, iconChevronUp, 28f, Hex("#FFF6E4"));

            var testPanelBodyRt = Rect("TestPanelBody", testPanel, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            testPanelBodyRt.offsetMin = Vector2.zero;
            testPanelBodyRt.offsetMax = new Vector2(0f, -58f);
            var testPanelBody = testPanelBodyRt.gameObject;
            var vertical = testPanelBody.AddComponent<VerticalLayoutGroup>();
            vertical.padding = new RectOffset(14, 14, 8, 12);
            vertical.spacing = 8f;
            vertical.childAlignment = TextAnchor.UpperCenter;
            vertical.childControlWidth = true;
            vertical.childControlHeight = false;
            vertical.childForceExpandWidth = true;
            vertical.childForceExpandHeight = false;

            var testButtons = new[]
            {
                CreateTestButton(testPanelBody.transform, "Toggle Language 双语/ABC", rounded16, font),
                CreateTestButton(testPanelBody.transform, "Toggle Narrator / Luna", rounded16, font),
                CreateTestButton(testPanelBody.transform, "Cycle Word Highlight", rounded16, font),
                CreateTestButton(testPanelBody.transform, "Toggle Translation Bubble", rounded16, font),
                CreateTestButton(testPanelBody.transform, "Toggle Reading / Book Nav", rounded16, font),
                CreateTestButton(testPanelBody.transform, "Toggle Hotspots", rounded16, font),
                CreateTestButton(testPanelBody.transform, "Toggle Hover Label", rounded16, font),
                CreateTestButton(testPanelBody.transform, "Toggle Mute", rounded16, font)
            };
            UnityEventTools.AddPersistentListener(testButtons[0].onClick, controller.ToggleLanguage);
            UnityEventTools.AddPersistentListener(testButtons[1].onClick, controller.ToggleSpeakerMode);
            UnityEventTools.AddPersistentListener(testButtons[2].onClick, controller.CycleWordHighlight);
            UnityEventTools.AddPersistentListener(testButtons[3].onClick, controller.ToggleTranslationBubble);
            UnityEventTools.AddPersistentListener(testButtons[4].onClick, controller.ToggleBookNav);
            UnityEventTools.AddPersistentListener(testButtons[5].onClick, controller.ToggleHotspots);
            UnityEventTools.AddPersistentListener(testButtons[6].onClick, controller.ToggleHoverLabel);
            UnityEventTools.AddPersistentListener(testButtons[7].onClick, controller.ToggleMute);

            var popupHeading = CreateText("PopupSectionTitle", testPanelBody.transform, "Popups (Step 2)", 19f, Hex("#FFF6E4CC"), TextAlignmentOptions.Left, font, true);
            popupHeading.margin = new Vector4(6f, 0f, 0f, 0f);
            var popupHeadingLayout = popupHeading.gameObject.AddComponent<LayoutElement>();
            popupHeadingLayout.preferredHeight = 30f;
            var popupButtonsRoot = Rect("PopupButtonsRoot", testPanelBody.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 74f));
            var popupLayout = popupButtonsRoot.gameObject.AddComponent<LayoutElement>();
            popupLayout.preferredHeight = 74f;

            AssignControllerReferences(controller,
                btnBack, brandLabel, btnSound, soundLabel, btnPause,
                wordRoots, wordLabels, wordCounts, wordBgs,
                hoverLabel.gameObject, hoverText, hotspotsRoot, hotspotLabels,
                narration.gameObject, btnReplay, portraitRoot.gameObject, primaryCaption,
                translation.gameObject, translationHeading, translationText, btnHelp,
                bookNav.gameObject, btnPrev, btnPageReplay, btnNext, footerNote,
                modalLayer, testPanelBody, btnToggleTestPanel, popupButtonsRoot);
            var iconSo = new SerializedObject(controller);
            iconSo.FindProperty("soundIcon").objectReferenceValue = soundIconImage;
            iconSo.FindProperty("soundOnSprite").objectReferenceValue = iconSound;
            iconSo.FindProperty("soundMutedSprite").objectReferenceValue = iconSoundMuted;
            iconSo.FindProperty("toggleTestIcon").objectReferenceValue = toggleIcon;
            iconSo.FindProperty("chevronDownSprite").objectReferenceValue = iconChevronDown;
            iconSo.FindProperty("chevronUpSprite").objectReferenceValue = iconChevronUp;
            iconSo.ApplyModifiedPropertiesWithoutUndo();

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                Debug.LogError("[L0StorySlice] Failed to save scene: " + ScenePath);
                return;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[L0StorySlice] Persistent UI scene built and saved: " + ScenePath);
        }

        private static void AssignControllerReferences(
            L0StorySliceController controller,
            Button btnBack, TMP_Text brandLabel, Button btnSound, TMP_Text soundLabel, Button btnPause,
            GameObject[] wordRoots, TMP_Text[] wordLabels, TMP_Text[] wordCounts, Image[] wordBgs,
            GameObject hoverRoot, TMP_Text hoverText, GameObject hotspotsRoot, TMP_Text[] hotspotLabels,
            GameObject narrationRoot, Button btnReplay, GameObject portraitRoot, TMP_Text primaryCaption,
            GameObject translationRoot, TMP_Text translationHeading, TMP_Text translationText, Button btnHelp,
            GameObject bookNavRoot, Button btnPrev, Button btnPageReplay, Button btnNext, TMP_Text footerNote,
            RectTransform modalLayer, GameObject testPanelBody, Button btnToggleTestPanel, RectTransform popupButtonsRoot)
        {
            var so = new SerializedObject(controller);
            so.FindProperty("btnBack").objectReferenceValue = btnBack;
            so.FindProperty("brandLabel").objectReferenceValue = brandLabel;
            so.FindProperty("btnSound").objectReferenceValue = btnSound;
            so.FindProperty("soundLabel").objectReferenceValue = soundLabel;
            so.FindProperty("btnPause").objectReferenceValue = btnPause;
            SetArray(so, "wordPillRoots", wordRoots);
            SetArray(so, "wordPillLabels", wordLabels);
            SetArray(so, "wordPillCounts", wordCounts);
            SetArray(so, "wordPillBgs", wordBgs);
            so.FindProperty("hoverLabelRoot").objectReferenceValue = hoverRoot;
            so.FindProperty("hoverLabelText").objectReferenceValue = hoverText;
            so.FindProperty("hotspotsRoot").objectReferenceValue = hotspotsRoot;
            SetArray(so, "hotspotLabels", hotspotLabels);
            so.FindProperty("narrationRoot").objectReferenceValue = narrationRoot;
            so.FindProperty("btnReplay").objectReferenceValue = btnReplay;
            so.FindProperty("speakerPortraitRoot").objectReferenceValue = portraitRoot;
            so.FindProperty("primaryCaption").objectReferenceValue = primaryCaption;
            so.FindProperty("captionTranslationRoot").objectReferenceValue = translationRoot;
            so.FindProperty("captionTranslationHeading").objectReferenceValue = translationHeading;
            so.FindProperty("captionTranslationText").objectReferenceValue = translationText;
            so.FindProperty("btnHelp").objectReferenceValue = btnHelp;
            so.FindProperty("bookNavRoot").objectReferenceValue = bookNavRoot;
            so.FindProperty("btnPrev").objectReferenceValue = btnPrev;
            so.FindProperty("btnPageReplay").objectReferenceValue = btnPageReplay;
            so.FindProperty("btnNext").objectReferenceValue = btnNext;
            so.FindProperty("footerNote").objectReferenceValue = footerNote;
            so.FindProperty("modalLayer").objectReferenceValue = modalLayer;
            so.FindProperty("testPanelBody").objectReferenceValue = testPanelBody;
            so.FindProperty("btnToggleTestPanel").objectReferenceValue = btnToggleTestPanel;
            so.FindProperty("popupButtonsRoot").objectReferenceValue = popupButtonsRoot;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(SerializedObject so, string propertyName, Object[] values)
        {
            var prop = so.FindProperty(propertyName);
            prop.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static TMP_FontAsset LoadFont()
        {
            var config = AssetDatabase.LoadAssetAtPath<L0DemoConfig>("Assets/Level 0 Assets/Data/L0DemoConfig.asset");
            if (config != null && config.cjkFont != null) return config.cjkFont;
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Deer/AssetsHotfix/BaseAssets/Font/ChillRoundGothic_Medium SDF.asset");
            return font != null ? font : TMP_Settings.defaultFontAsset;
        }

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning("[L0StorySlice] Missing sprite: " + path);
            return sprite;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        private static RectTransform Stretch(string name, Transform parent)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static void StretchExisting(RectTransform rt, float left, float top, float right, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        private static void AnchorPoint(string name, Transform parent, Vector2 anchor)
        {
            Rect(name, parent, anchor, anchor, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        }

        private static Image AddImage(GameObject go, Sprite sprite, Color color, bool preferSliced, bool preserveAspect = false)
        {
            var image = go.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            bool hasBorder = sprite != null && (sprite.border.x > 0f || sprite.border.y > 0f || sprite.border.z > 0f || sprite.border.w > 0f);
            bool circleSprite = sprite != null && sprite.name.Contains("circle");
            image.type = preferSliced && hasBorder && !circleSprite ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = preserveAspect;
            return image;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color, TextAlignmentOptions align, TMP_FontAsset font, bool bold, bool wrap = true)
        {
            var rt = Rect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.enableWordWrapping = wrap;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            tmp.extraPadding = true;
            return tmp;
        }

        private static Button MakeButton(GameObject go, Image target)
        {
            target.raycastTarget = true;
            var button = go.AddComponent<Button>();
            button.targetGraphic = target;
            button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.96f, 0.86f, 1f);
            colors.pressedColor = new Color(0.88f, 0.78f, 0.64f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            return button;
        }

        private static Image AddIcon(Transform parent, Sprite sprite, float size, Color color)
        {
            var rt = Rect("Icon", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));
            var image = AddImage(rt.gameObject, sprite, color, false, true);
            image.raycastTarget = false;
            return image;
        }

        private static TMP_Text CreateHotspot(Transform parent, string name, Vector2 normalizedPosition, string label, Sprite pill, TMP_FontAsset font)
        {
            var rt = Rect(name, parent, normalizedPosition, normalizedPosition, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(236f, 76f));
            var bg = AddImage(rt.gameObject, pill, Hex("#FFFDF7F2"), true);
            MakeButton(rt.gameObject, bg);
            var text = CreateText("Label", rt, label, 25f, Hex("#514337"), TextAlignmentOptions.Center, font, true);
            StretchExisting(text.rectTransform, 10f, 4f, 10f, 4f);
            return text;
        }

        private static void CreateWordPill(Transform parent, string word, float width, Sprite pill, Sprite countPill, TMP_FontAsset font,
            out GameObject root, out TMP_Text label, out TMP_Text count, out Image bg)
        {
            var rt = Rect("Word_" + word, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 76f));
            var layout = rt.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = width;
            layout.preferredHeight = 76f;
            bg = AddImage(rt.gameObject, pill, Hex("#FFFDF7"), true);
            bg.raycastTarget = false;
            root = rt.gameObject;

            label = CreateText("WordLabel", rt, word, 22f, Hex("#514337"), TextAlignmentOptions.Center, font, true);
            StretchExisting(label.rectTransform, 10f, 5f, 58f, 5f);

            var countRt = Rect("CountPill", rt, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-10f, 0f), new Vector2(48f, 38f));
            var countBg = AddImage(countRt.gameObject, countPill, Hex("#E8C989"), true);
            countBg.raycastTarget = false;
            count = CreateText("Count", countRt, "0", 18f, Hex("#6B5140"), TextAlignmentOptions.Center, font, true);
            StretchExisting(count.rectTransform, 0f, 0f, 0f, 0f);
        }

        private static Button CreateBookNavButton(Transform parent, string name, Sprite icon, string label, bool iconAfter, Sprite pill, TMP_FontAsset font, float width)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(width, 96f));
            var layout = rt.gameObject.AddComponent<LayoutElement>();
            layout.preferredWidth = width;
            layout.preferredHeight = 96f;
            var bg = AddImage(rt.gameObject, pill, Hex("#FFFDF7"), true);
            var button = MakeButton(rt.gameObject, bg);

            float iconX = iconAfter ? width * 0.5f - 52f : -width * 0.5f + 52f;
            float labelX = iconAfter ? -22f : 22f;
            var iconRt = Rect("Icon", rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(iconX, 0f), new Vector2(42f, 42f));
            var iconImage = AddImage(iconRt.gameObject, icon, Hex("#6B5140"), false, true);
            iconImage.raycastTarget = false;
            var text = CreateText("Label", rt, label, 27f, Hex("#514337"), TextAlignmentOptions.Center, font, true);
            text.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            text.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            text.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            text.rectTransform.sizeDelta = new Vector2(170f, 60f);
            text.rectTransform.anchoredPosition = new Vector2(labelX, 0f);
            return button;
        }

        private static Button CreateTestButton(Transform parent, string label, Sprite pill, TMP_FontAsset font)
        {
            var rt = Rect("Test_" + label.Replace(" ", "_").Replace("/", "_"), parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(330f, 42f));
            var layout = rt.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 42f;
            var bg = AddImage(rt.gameObject, pill, Hex("#FFF6E4"), true);
            var button = MakeButton(rt.gameObject, bg);
            var text = CreateText("Label", rt, label, 19f, Hex("#3E352E"), TextAlignmentOptions.Center, font, true);
            StretchExisting(text.rectTransform, 8f, 2f, 8f, 2f);
            return button;
        }

        private static Color Hex(string value)
        {
            return ColorUtility.TryParseHtmlString(value, out var color) ? color : Color.magenta;
        }
    }
}
