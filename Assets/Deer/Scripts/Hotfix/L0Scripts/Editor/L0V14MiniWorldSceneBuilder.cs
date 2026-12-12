using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace L0Demo.V14.EditorTools
{
    /// <summary>Builds the scene-authored Mini World scene and binds all serialized references.</summary>
    public static class L0V14MiniWorldSceneBuilder
    {
        private const string SceneDir = "Assets/Level0Assets/Scenes/V14";
        private const string PopupDir = "Assets/Level0Assets/Prefabs/MiniWorld";

        [MenuItem("Tools/Level 0/V14/6. Rebuild Mini World Scene", false, 206)]
        public static void Build()
        {
            L0V14UIFactory.ResetPadCache();
            System.IO.Directory.CreateDirectory(SceneDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var camGo = new GameObject("L0 Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 5f; cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = L0V14Spec.Paper; camGo.transform.position = new Vector3(0f, 0f, -10f); camGo.tag = "MainCamera";
            camGo.AddComponent<L0AspectFitter>();
            var canvasGo = new GameObject("V14 Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 120;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2048f, 1536f); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; scaler.matchWidthOrHeight = 0.5f;
            var root = L0V14UIFactory.Root("Root"); root.SetParent(canvasGo.transform, false);

            var viewport = L0UI.Full(root, "StageViewport"); viewport.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("StageContent", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport, false); content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 0.5f);
            content.sizeDelta = new Vector2(2048f, 1536f); content.anchoredPosition = Vector2.zero;
            var bgRt = Local(content, "RoomBackground", 0f, 0f, 2048f, 1536f);
            var bg = bgRt.gameObject.AddComponent<Image>(); bg.sprite = L0V14UIFactory.Sprite("mw_room_bg"); bg.preserveAspect = false;

            var cfg = L0V14MwConfig.Load();
            int count = cfg != null && cfg.words != null ? cfg.words.Length : 0;
            var spots = new L0V14MwHotspotView[24];
            for (int i = 0; i < Mathf.Min(24, count); i++)
            {
                var w = cfg.words[i];
                var rt = Local(content, "Hotspot_" + i + "_" + w.word, w.roomX * 2f - 42f, w.roomY * 2f - 42f, 84f, 84f);
                var img = rt.gameObject.AddComponent<Image>(); img.sprite = L0V14UIFactory.Sprite("mw_hotspot_idle"); img.preserveAspect = true;
                var btn = rt.gameObject.AddComponent<UIButtonSuper>(); btn.targetGraphic = img;
                var h = rt.gameObject.AddComponent<L0V14MwHotspotView>();
                h.button = btn; h.background = img; h.idleSprite = img.sprite; h.doneSprite = L0V14UIFactory.Sprite("mw_hotspot_done");
                h.word = w.word; h.anchor = w.anchor; spots[i] = h;
            }

            // Header chrome
            var home = L0V14UIFactory.AButton(root, "HomeButton", 24f, 22f, 42f, 42f, L0V14Spec.SBtnToolbar, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(home.transform, "Icon", 20f, 20f, L0V14Spec.ToolbarText, "back");
            var title = L0V14UIFactory.AText(root, "RoomTitle", "LUNA'S MINI WORLD", 80f, 27f, 380f, 32f, 17f, L0V14Spec.ToolbarText, TextAlignmentOptions.Left, true);
            title.characterSpacing = 5f;
            var pocket = L0V14UIFactory.AButton(root, "PocketButton", 730f, 20f, 118f, 46f, L0V14Spec.SBtnToolbar, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(pocket.transform, "Icon", 20f, 20f, L0V14Spec.ToolbarText, "bookshelf", -34f, 0f);
            var pocketCount = L0V14UIFactory.CenteredText(pocket.transform, "PocketCount", "0/24", 70f, 28f, 13f, L0V14Spec.ToolbarText, TextAlignmentOptions.Center, true, 18f, 0f);
            var sound = L0V14UIFactory.AButton(root, "SoundButton", 904f, 22f, 42f, 42f, L0V14Spec.SBtnToolbar, null, 0f, Color.white, null);
            var soundIcon = L0V14UIFactory.CenteredFileIcon(sound.transform, "Icon", 20f, 20f, L0V14Spec.ToolbarText, "sound");
            var pause = L0V14UIFactory.AButton(root, "PauseButton", 956f, 22f, 42f, 42f, L0V14Spec.SBtnToolbar, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(pause.transform, "Icon", 20f, 20f, L0V14Spec.ToolbarText, "pause");

            // Zoom controls
            L0V14UIFactory.AImage(root, "ZoomBar", 32f, 632f, 136f, 42f, L0V14Spec.SBtnPillZoom);
            var zOut = L0V14UIFactory.ATextButton(root, "ZoomOutButton", 32f, 632f, 40f, 42f, "-", 17f, L0V14Spec.ToolbarText, null);
            var zReset = L0V14UIFactory.ATextButton(root, "ZoomResetButton", 72f, 632f, 56f, 42f, "100%", 12f, L0V14Spec.ToolbarText, null);
            var zIn = L0V14UIFactory.ATextButton(root, "ZoomInButton", 128f, 632f, 40f, 42f, "+", 17f, L0V14Spec.ToolbarText, null);
            var zLabel = zReset.transform.Find("Label")?.GetComponent<TMP_Text>();

            // Milestone meter
            L0V14UIFactory.AImage(root, "MeterBg", 388f, 22f, 248f, 42f, "mw_meter_bg");
            var fillRt = L0UI.Node(root, "MeterFill", 402f, 32f, 220f, 20f);
            var fill = fillRt.gameObject.AddComponent<Image>(); fill.color = new Color(0.96f, 0.65f, 0.16f); fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
            var mCount = L0V14UIFactory.AText(root, "MeterCount", "0 / 24", 402f, 27f, 220f, 28f, 13f, L0V14Spec.Ink, TextAlignmentOptions.Center, true);
            var stars = new Image[2];
            var meterStarSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level0Assets/Art/Generated/Parcel/star.png");
            for (int i = 0; i < 2; i++)
            {
                float sx = i == 0 ? 502f : 616f;
                var starRt = L0UI.Node(root, "MeterStar" + i, sx, 30f, 20f, 20f);
                stars[i] = starRt.gameObject.AddComponent<Image>();
                stars[i].sprite = meterStarSprite;
                stars[i].preserveAspect = true;
                stars[i].raycastTarget = false;
            }

            // Bottom word rail with horizontal scrollable content.
            L0V14UIFactory.AImage(root, "RailBg", 72f, 684f, 880f, 70f, "mw_rail_bg");
            var railViewport = L0UI.Node(root, "RailViewport", 86f, 690f, 850f, 56f);
            railViewport.gameObject.AddComponent<RectMask2D>();
            var railContent = new GameObject("RailContent", typeof(RectTransform)).GetComponent<RectTransform>();
            railContent.SetParent(railViewport, false); railContent.anchorMin = railContent.anchorMax = new Vector2(0f, 0.5f);
            railContent.pivot = new Vector2(0f, 0.5f); railContent.sizeDelta = new Vector2(24f * 94f * 2f, 112f); railContent.anchoredPosition = Vector2.zero;
            var scroll = railViewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = true; scroll.vertical = false; scroll.content = railContent; scroll.viewport = railViewport; scroll.movementType = ScrollRect.MovementType.Clamped;
            var slots = new L0V14MwRailSlot[24];
            for (int i = 0; i < Mathf.Min(24, count); i++)
            {
                var rt = Local(railContent, "RailSlot" + i, i * 188f + 12f, 10f, 176f, 92f);
                var bgImg = rt.gameObject.AddComponent<Image>(); bgImg.color = Color.white;
                var btn = rt.gameObject.AddComponent<UIButtonSuper>(); btn.targetGraphic = bgImg;
                var artRt = Local(rt, "Art", 8f, 8f, 72f, 72f); var art = artRt.gameObject.AddComponent<Image>(); art.preserveAspect = true; art.raycastTarget = false;
                var labelRt = Local(rt, "Label", 82f, 20f, 88f, 48f); var txt = labelRt.gameObject.AddComponent<TextMeshProUGUI>();
                txt.font = L0V14UIFactory.Font; txt.fontSize = 22f; txt.alignment = TextAlignmentOptions.Center; txt.color = L0V14Spec.Ink; txt.raycastTarget = false;
                var markRt = Local(rt, "CollectedMark", 140f, 8f, 26f, 26f); var mark = markRt.gameObject.AddComponent<Image>(); mark.sprite = L0V14UIFactory.Sprite("mw_hotspot_done"); mark.color = Color.white; mark.preserveAspect = true; mark.raycastTarget = false;
                var slot = rt.gameObject.AddComponent<L0V14MwRailSlot>(); slot.button = btn; slot.background = bgImg; slot.art = art; slot.label = txt; slot.collectedMark = mark; slots[i] = slot;
            }

            // Hint bubble and caption.
            var hint = L0UI.Node(root, "HintRoot", 302f, 604f, 420f, 62f);
            var hintBg = hint.gameObject.AddComponent<Image>(); hintBg.sprite = L0V14UIFactory.Sprite("mw_hint_bubble"); hintBg.type = Image.Type.Sliced;
            var speak = L0V14UIFactory.AButton(hint, "HintSpeakButton", 18f, 10f, 42f, 42f, L0V14Spec.SBtnSpeechReplay, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(speak.transform, "Icon", 18f, 18f, L0V14Spec.Ink, "sound");
            var hintText = L0V14UIFactory.AText(hint, "HintText", "", 70f, 10f, 292f, 42f, 13f, L0V14Spec.Ink, TextAlignmentOptions.Left, false);
            var hintClose = L0V14UIFactory.ATextButton(hint, "HintCloseButton", 372f, 14f, 32f, 32f, "×", 18f, L0V14Spec.Muted, null);
            var caption = L0UI.Node(root, "CaptionRoot", 312f, 74f, 400f, 42f);
            var capBg = caption.gameObject.AddComponent<Image>(); capBg.color = new Color(0.16f, 0.23f, 0.18f, 0.72f);
            var capText = L0V14UIFactory.AText(caption, "CaptionText", "", 10f, 5f, 380f, 30f, 15f, Color.white, TextAlignmentOptions.Center, true);

            var overlay = L0V14UIFactory.Root("OverlayMount"); overlay.SetParent(root, false);
            var go = new GameObject("L0 V14 Mini World", typeof(L0V14MiniWorldPlayer), typeof(L0V14MwArtBank));
            var player = go.GetComponent<L0V14MiniWorldPlayer>();
            player.stageViewport = viewport; player.stageContent = content; player.roomBackground = bg; player.hotspots = spots;
            player.homeButton = home; player.roomTitle = title; player.pocketButton = pocket; player.pocketCount = pocketCount;
            player.soundButton = sound; player.soundIcon = soundIcon; player.soundOnIcon = L0V14UIFactory.SvgSprite("sound"); player.soundMutedIcon = L0V14UIFactory.SvgSprite("muted"); player.pauseButton = pause;
            player.zoomOutButton = zOut; player.zoomResetButton = zReset; player.zoomInButton = zIn; player.zoomLabel = zLabel;
            player.meterFill = fill; player.meterCount = mCount; player.meterStars = stars;
            player.railSlots = slots; player.hintRoot = hint; player.hintSpeakButton = speak; player.hintText = hintText; player.hintCloseButton = hintClose;
            player.captionRoot = caption; player.captionText = capText; player.overlayMount = overlay;
            player.challengePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PopupDir + "/L0MwChallengePopup.prefab");
            player.cardFocusPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PopupDir + "/L0MwCardFocusPopup.prefab");
            player.milestonePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PopupDir + "/L0MwMilestonePopup.prefab");
            player.albumPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PopupDir + "/L0MwAlbumPopup.prefab");
            player.pausePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Level0Assets/Prefabs/Story/L0StoryPausePopup.prefab");

            var bank = go.GetComponent<L0V14MwArtBank>();
            var entries = new System.Collections.Generic.List<L0V14MwArtEntry>();
            for (int i = 0; i < count; i++)
            {
                var id = cfg.words[i].word;
                var sp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level0Assets/Art/Generated/Cards/word_" + id + ".png");
                if (sp != null) entries.Add(new L0V14MwArtEntry { key = "word." + id, sprite = sp });
            }
            bank.entries = entries.ToArray(); player.artBank = bank;
            EditorSceneManager.SaveScene(scene, SceneDir + "/L0MiniWorld.unity");
            EditorSceneManager.CloseScene(scene, true);
            AssetDatabase.SaveAssets();
            Debug.Log("[L0V14] Mini World scene rebuilt");
        }

        private static RectTransform Local(Transform parent, string name, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>(); rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(x, -y);
            return rt;
        }
    }
}
