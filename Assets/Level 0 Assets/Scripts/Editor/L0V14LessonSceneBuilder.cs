using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace L0Demo.V14.EditorTools
{
    /// <summary>Builds the three 1.4 lesson scenes with scene-authored chrome + popup prefab refs.</summary>
    public static class L0V14LessonSceneBuilder
    {
        private const string SceneDir = "Assets/Level 0 Assets/Scenes/V14";
        private const string PrefabDir = "Assets/Level 0 Assets/Prefabs/Story";

        [MenuItem("Tools/Level 0/V14/5. Rebuild Lesson Scenes", false, 204)]
        public static void BuildAll()
        {
            L0V14UIFactory.ResetPadCache();
            Build("lesson1", "L0Story1", "A Very Sleepy Luna", "睡不醒的 Luna");
            Build("lesson2", "L0Story2", "Luna, let’s play!", "Luna，一起来玩吧！");
            Build("story3", "L0Story3", "Good night, Luna!", "晚安，Luna！");
            AssetDatabase.SaveAssets();
            Debug.Log("[L0V14] lesson scenes rebuilt");
        }

        private static void Build(string storyId, string sceneName, string titleEn, string titleZh)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            var camGo = new GameObject("L0 Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = L0V14Spec.Paper;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.tag = "MainCamera";
            camGo.AddComponent<L0AspectFitter>();

            var canvasGo = new GameObject("V14 Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2048f, 1536f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.matchWidthOrHeight = 0.5f;

            var root = L0V14UIFactory.Root("Root");
            root.SetParent(canvasGo.transform, false);

            var stageRoot = L0UI.Full(root, "Stage");
            stageRoot.gameObject.GetOrAdd<RectMask2D>();
            var artRt = L0UI.Full(stageRoot, "Art");
            var stage = artRt.gameObject.GetOrAdd<Image>();
            stage.color = Color.white;
            stage.preserveAspect = false;
            var fitter = artRt.gameObject.GetOrAdd<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = 4f / 3f;

            // streamlined 1.4 runtime top bar: back/title at left, sound/pause at right
            var home = L0V14UIFactory.AButton(root, "Home", 24f, 22f, 42f, 42f, L0V14Spec.SBtnToolbar, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(home.transform, "Icon", 20f, 20f, L0V14Spec.ToolbarText, "back");
            string chromeTitle = storyId == "lesson1" ? "LUNA'S ROOM" : titleEn.Replace("’", "'").ToUpperInvariant();
            var title = L0V14UIFactory.AText(root, "StoryTitle", chromeTitle, 80f, 27f, 460f, 32f, 17f,
                                             L0V14Spec.ToolbarText, TextAlignmentOptions.Left, true);
            title.characterSpacing = 6f;

            var sound = L0V14UIFactory.AButton(root, "Sound", 904f, 22f, 42f, 42f, L0V14Spec.SBtnToolbar, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(sound.transform, "Icon", 20f, 20f, L0V14Spec.ToolbarText, "sound");
            var pause = L0V14UIFactory.AButton(root, "Pause", 956f, 22f, 42f, 42f, L0V14Spec.SBtnToolbar, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(pause.transform, "Icon", 20f, 20f, L0V14Spec.ToolbarText, "pause");

            // narration capsule and controls are grouped so pause can hide them together
            var narrationRoot = L0UI.Full(root, "NarrationRoot");
            L0V14UIFactory.AImage(narrationRoot, "Narration", 127f, 626f, 770f, 66f, L0V14Spec.SPanelNarration);
            var replay = L0V14UIFactory.AButton(narrationRoot, "Replay", 139f, 637f, 44f, 44f, L0V14Spec.SBtnToolbar, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(replay.transform, "Icon", 20f, 20f, L0V14Spec.Hex("#906e3a"), "sound");
            var caption = L0V14UIFactory.AText(narrationRoot, "CaptionPrimary", "", 195f, 632f, 590f, 34f,
                                               24f, L0V14Spec.BookInk, TextAlignmentOptions.Left, false);
            var captionZh = L0V14UIFactory.AText(narrationRoot, "CaptionSecondary", "", 195f, 666f, 590f, 18f,
                                                 11f, L0V14Spec.Muted, TextAlignmentOptions.Left);
            var help = L0V14UIFactory.AButton(narrationRoot, "Help", 841f, 637f, 44f, 44f, L0V14Spec.SBtnToolbar, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(help.transform, "Icon", 20f, 20f, L0V14Spec.Rust, "sparkle");

            // bottom single-row word capsule
            var stripRoot = L0UI.Node(root, "WordStripRoot", 212f, 706f, 600f, 46f);
            var stripBg = L0V14UIFactory.LSolid(stripRoot, "WordStripBg", 0f, 0f, 600f, 46f, Color.white);
            stripBg.sprite = L0V14UIFactory.Sprite(L0V14Spec.SPanelStrip);
            stripBg.type = Image.Type.Simple;
            stripBg.color = Color.white;

            var items = new L0V14StripItem[4];
            for (int i = 0; i < 4; i++)
            {
                var item = L0V14UIFactory.LSolid(stripRoot, "StripItem" + i, 12f + i * 144f, 5f, 136f, 36f, new Color(1f, 1f, 1f, 0f));
                var itemRt = item.rectTransform;
                var bg = L0V14UIFactory.LSolid(itemRt, "Bg", 0f, 0f, 136f, 36f, new Color(1f, 1f, 1f, 0f));
                bg.sprite = L0V14UIFactory.Sprite(L0V14Spec.SItemStripActive);
                bg.type = Image.Type.Simple;
                var word = L0V14UIFactory.Text(itemRt, "Word", "", 6f, 0f, 96f, 36f, 14f,
                                               L0V14Spec.Hex("#5a6856"), TextAlignmentOptions.Center, false);
                var countBg = L0V14UIFactory.LSolid(itemRt, "CountBg", 104f, 7f, 22f, 22f, Color.white);
                countBg.sprite = L0V14UIFactory.Sprite(L0V14Spec.SBadgeCount);
                countBg.type = Image.Type.Simple;
                var count = L0V14UIFactory.Text(countBg.transform, "Count", "", 0f, 0f, 22f, 22f, 10.5f,
                                                L0V14Spec.Hex("#6b7462"), TextAlignmentOptions.Center, false);
                items[i] = new L0V14StripItem
                {
                    root = itemRt,
                    background = bg,
                    word = word,
                    count = count
                };
            }

            var overlay = L0V14UIFactory.Root("OverlayMount");
            overlay.SetParent(root, false);

            var go = new GameObject("L0 V14 Story", typeof(L0V14StoryPlayer));
            var player = go.GetComponent<L0V14StoryPlayer>();
            player.StoryId = storyId;
            player.TitleEn = titleEn;
            player.TitleZh = titleZh;
            player.stage = stage;
            player.storyTitle = title;
            player.languageButton = null;
            player.languageLabel = null;
            player.musicButton = null;
            player.musicLabel = null;
            player.soundButton = sound;
            player.soundIcon = sound.transform.Find("Icon")?.GetComponent<Unity.VectorGraphics.SVGImage>();
            player.soundOnIcon = L0V14UIFactory.SvgSprite("sound");
            player.soundMutedIcon = L0V14UIFactory.SvgSprite("muted");
            player.pauseButton = pause;
            player.homeButton = home;
            player.zoomOutButton = null;
            player.zoomResetButton = null;
            player.zoomInButton = null;
            player.zoomLabel = null;
            player.narration = narrationRoot;
            player.replayButton = replay;
            player.captionPrimary = caption;
            player.captionSecondary = captionZh;
            player.helpButton = help;
            player.stripItems = items;
            player.footer = null;
            player.overlayMount = overlay;
            player.stripActiveSprite = AssetDatabase.LoadAssetAtPath<Sprite>(L0V14UIFactory.ArtDir + "/item_strip_active.png");
            player.hoverSprite = AssetDatabase.LoadAssetAtPath<Sprite>(L0V14UIFactory.ArtDir + "/label_hover.png");
            player.speechPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/L0StorySpeechPopup.prefab");
            player.choicePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/L0StoryChoicePopup.prefab");
            player.pausePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/L0StoryPausePopup.prefab");
            player.endingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/L0StoryEndingPopup.prefab");
            player.glossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/L0StoryGlossPopup.prefab");
            player.replayContinuePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/L0StoryReplayContinuePopup.prefab");

            EditorSceneManager.SaveScene(scene, SceneDir + "/" + sceneName + ".unity");
            EditorSceneManager.CloseScene(scene, true);
        }
    }
}
