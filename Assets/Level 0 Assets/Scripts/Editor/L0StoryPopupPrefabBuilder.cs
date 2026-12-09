using System.IO;
using L0Demo.Story;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace L0Demo.Editor
{
    public static class L0StoryPopupPrefabBuilder
    {
        private const string PrefabRoot = "Assets/Level 0 Assets/Prefabs/Story";
        private const string IconPath = "Assets/Level 0 Assets/Art/StorySlice/Icons/";
        private const string SlicePath = "Assets/Level 0 Assets/Art/StorySlice/Slices/";
        private const string CardPath = "Assets/Level 0 Assets/Art/Generated/Cards/";
        private const string StarPath = "Assets/Level 0 Assets/Art/Generated/Parcel/star.png";

        [MenuItem("Tools/Level 0/Story Slice/2. Build All Popup Prefabs", false, 110)]
        public static void BuildAllPopupPrefabs()
        {
            Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), PrefabRoot));
            var font = LoadFont();
            BuildOpening(font);
            BuildChoice(font);
            BuildSpeech(font);
            BuildGloss(font);
            BuildPause(font);
            BuildEnding(font);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[L0StorySlice] Built 6 story popup prefabs in " + PrefabRoot);
        }

        private static void BuildOpening(TMP_FontAsset font)
        {
            var root = CreateRoot("L0StoryOpeningCeremony");
            Backdrop(root.transform);
            var card = Card(root.transform, 820f, 650f);
            ImageBox("BookOpen", card, SpriteIcon("icon_book_open.png"), new Vector2(0f, 170f), new Vector2(330f, 190f), Color.white, false, true);
            var eyebrow = Text("Eyebrow", card, "走进绘本", 21f, Hex("#A07046"), new Vector2(0f, 45f), new Vector2(560f, 36f), font, true, TextAlignmentOptions.Center);
            var title = Text("Title", card, "睡不醒的 Luna", 42f, Hex("#3B342C"), new Vector2(0f, -10f), new Vector2(680f, 62f), font, true, TextAlignmentOptions.Center);
            var subtitle = Text("Subtitle", card, "STORY 01", 21f, Hex("#8E7B67"), new Vector2(0f, -70f), new Vector2(400f, 34f), font, true, TextAlignmentOptions.Center);
            var start = PillButton(card, "BtnStart", new Vector2(0f, -205f), new Vector2(270f, 86f), null, "开始", font, Hex("#E8B85E"), Hex("#3B342C"), out var startLabel, out _);
            var view = root.AddComponent<L0StoryOpeningCeremonyView>();
            Assign(view, "eyebrowLabel", eyebrow, "titleLabel", title, "subtitleLabel", subtitle, "startLabel", startLabel, "btnStart", start);
            Save(root, "L0StoryOpeningCeremony.prefab");
        }

        private static void BuildChoice(TMP_FontAsset font)
        {
            var root = CreateRoot("L0StoryChoicePopup");
            Backdrop(root.transform);
            var card = Card(root.transform, 1100f, 760f);
            var close = CloseButton(card, font, 495f, 330f);
            var modeButtons = new Button[4];
            var modeLabels = new TMP_Text[4];
            var modeBgs = new Image[4];
            string[] modes = { "Audio→Pic", "Text→Pic", "Audio→Text", "Match" };
            for (int i = 0; i < 4; i++)
            {
                float x = -342f + i * 228f;
                modeButtons[i] = PillButton(card, "Mode_" + i, new Vector2(x, 300f), new Vector2(205f, 54f), null, modes[i], font, Hex("#FFFDF7"), Hex("#5B493B"), out modeLabels[i], out _);
                modeBgs[i] = modeButtons[i].targetGraphic as Image;
                var text = modeLabels[i];
                text.fontSize = 18f;
            }

            var replay = CircleButton(card, "BtnReplay", new Vector2(-390f, 218f), 66f, SpriteIcon("icon_sound.png"), Hex("#F3E5C9"), Hex("#5B493B"));
            var target = Text("TargetWordText", card, "Open", 39f, Hex("#3B342C"), new Vector2(-70f, 220f), new Vector2(560f, 56f), font, true, TextAlignmentOptions.Center);
            var instruction = Text("InstructionText", card, "听发音，选图片", 24f, Hex("#756556"), new Vector2(-20f, 172f), new Vector2(700f, 38f), font, false, TextAlignmentOptions.Center);

            var cardsRoot = Rect("CardsContainer", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(720f, 380f));
            var choiceButtons = new Button[2];
            var choiceBgs = new Image[2];
            var choiceTexts = new TMP_Text[2];
            var choiceImages = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -180f : 180f;
                var rt = Rect("ChoiceCard_" + i, cardsRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(320f, 360f));
                choiceBgs[i] = AddImage(rt.gameObject, Slice("slice_card_24.png"), Hex("#FFFDF7"), true);
                choiceButtons[i] = MakeButton(rt.gameObject, choiceBgs[i]);
                choiceImages[i] = ImageBox("Picture", rt, Card(i == 0 ? "word_open.png" : "word_close.png"), new Vector2(0f, 48f), new Vector2(250f, 205f), Color.white, false, true);
                choiceTexts[i] = Text("WordText", rt, "", 32f, Hex("#3B342C"), new Vector2(0f, -132f), new Vector2(250f, 62f), font, true, TextAlignmentOptions.Center);
            }

            var matchRoot = Rect("MatchContainer", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(790f, 380f));
            var matchWordButtons = new Button[2];
            var matchWordBgs = new Image[2];
            var matchPictureButtons = new Button[2];
            var matchPictureBgs = new Image[2];
            var connectors = new GameObject[2];
            for (int i = 0; i < 2; i++)
            {
                float y = i == 0 ? 82f : -92f;
                matchWordButtons[i] = PillButton(matchRoot, "MatchWord_" + i, new Vector2(-245f, y), new Vector2(230f, 92f), null, i == 0 ? "Open" : "Close", font, Hex("#FFFDF7"), Hex("#3B342C"), out _, out _);
                matchWordBgs[i] = matchWordButtons[i].targetGraphic as Image;
                var picRt = Rect("MatchPicture_" + i, matchRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(245f, y), new Vector2(180f, 132f));
                matchPictureBgs[i] = AddImage(picRt.gameObject, Slice("slice_card_24.png"), Hex("#FFFDF7"), true);
                matchPictureButtons[i] = MakeButton(picRt.gameObject, matchPictureBgs[i]);
                ImageBox("Picture", picRt, Card(i == 0 ? "word_open.png" : "word_close.png"), Vector2.zero, new Vector2(150f, 110f), Color.white, false, true);
                var line = Rect("Connector_" + i, matchRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(250f, 8f));
                var lineImg = AddImage(line.gameObject, null, Hex("#9BB38B"), false);
                lineImg.raycastTarget = false;
                connectors[i] = line.gameObject;
                connectors[i].SetActive(false);
            }
            matchRoot.gameObject.SetActive(false);
            var feedback = Text("FeedbackText", card, "", 24f, Hex("#4C7A40"), new Vector2(0f, -300f), new Vector2(520f, 42f), font, true, TextAlignmentOptions.Center);

            var view = root.AddComponent<L0StoryChoicePopupView>();
            Assign(view,
                "btnClose", close, "btnReplay", replay, "targetWordText", target, "instructionText", instruction, "feedbackText", feedback,
                "modeButtons", modeButtons, "modeButtonLabels", modeLabels, "modeButtonBgs", modeBgs,
                "cardsContainer", cardsRoot.gameObject, "matchContainer", matchRoot.gameObject,
                "choiceButtons", choiceButtons, "choiceCardBgs", choiceBgs, "choiceCardTexts", choiceTexts, "choiceCardImages", choiceImages,
                "matchWordButtons", matchWordButtons, "matchWordBgs", matchWordBgs,
                "matchPictureButtons", matchPictureButtons, "matchPictureBgs", matchPictureBgs,
                "matchConnectors", connectors);
            Save(root, "L0StoryChoicePopup.prefab");
        }

        private static void BuildSpeech(TMP_FontAsset font)
        {
            var root = CreateRoot("L0StorySpeechPopup");
            Backdrop(root.transform);
            var card = Card(root.transform, 880f, 680f);
            var close = CloseButton(card, font, 390f, 290f);
            var mode = PillButton(card, "BtnModeToggle", new Vector2(0f, 266f), new Vector2(290f, 58f), null, "Audio→Speech", font, Hex("#FFFDF7"), Hex("#5B493B"), out var modeLabel, out _);
            ImageBox("CueIllustration", card, Card("word_wake-up.png"), new Vector2(0f, 105f), new Vector2(280f, 190f), Color.white, false, true);
            var model = Text("ModelText", card, "Wake up!", 44f, Hex("#3B342C"), new Vector2(0f, -35f), new Vector2(520f, 64f), font, true, TextAlignmentOptions.Center);
            var goal = Text("GoalText", card, "轮到你啦", 25f, Hex("#8E7B67"), new Vector2(0f, -92f), new Vector2(420f, 38f), font, false, TextAlignmentOptions.Center);
            var replay = CircleButton(card, "BtnReplay", new Vector2(-150f, -220f), 76f, SpriteIcon("icon_sound.png"), Hex("#F3E5C9"), Hex("#5B493B"));
            var mic = CircleButton(card, "BtnMic", new Vector2(110f, -220f), 112f, SpriteIcon("icon_mic.png"), Hex("#E8B85E"), Hex("#3B342C"));
            var waveRoot = Rect("WaveIndicator", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(225f, -220f), new Vector2(80f, 60f));
            var bars = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                var bar = Rect("WaveBar_" + i, waveRoot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(12f + i * 24f, 0f), new Vector2(10f, 54f));
                var img = AddImage(bar.gameObject, Slice("slice_pill_48.png"), Hex("#E8B85E"), true);
                img.raycastTarget = false;
                bars[i] = bar;
            }
            var status = Text("StatusText", card, "听一听，然后说一说", 21f, Hex("#756556"), new Vector2(0f, -295f), new Vector2(650f, 34f), font, false, TextAlignmentOptions.Center);
            var view = root.AddComponent<L0StorySpeechPopupView>();
            Assign(view, "btnClose", close, "btnReplay", replay, "btnMic", mic, "btnModeToggle", mode,
                "modeToggleLabel", modeLabel, "modelText", model, "goalText", goal, "statusText", status, "waveBars", bars);
            Save(root, "L0StorySpeechPopup.prefab");
        }

        private static void BuildGloss(TMP_FontAsset font)
        {
            var root = CreateRoot("L0StoryGlossPopup");
            Backdrop(root.transform);
            var card = Card(root.transform, 760f, 810f);
            var close = CloseButton(card, font, 330f, 355f);
            var eyebrow = Text("Eyebrow", card, "看看这个单词", 20f, Hex("#A07046"), new Vector2(0f, 315f), new Vector2(500f, 32f), font, true, TextAlignmentOptions.Center);
            ImageBox("WordPicture", card, Card("word_sleep.png"), new Vector2(0f, 155f), new Vector2(300f, 210f), Color.white, false, true);
            var title = Text("WordTitle", card, "sleep", 48f, Hex("#3B342C"), new Vector2(0f, 5f), new Vector2(460f, 64f), font, true, TextAlignmentOptions.Center);
            var meaning = Text("WordMeaning", card, "睡觉", 29f, Hex("#756556"), new Vector2(0f, -52f), new Vector2(420f, 42f), font, false, TextAlignmentOptions.Center);
            var example = Text("ExampleCopy", card, "Luna is sleeping.", 25f, Hex("#514337"), new Vector2(0f, -110f), new Vector2(570f, 42f), font, false, TextAlignmentOptions.Center);
            var listen = PillButton(card, "BtnListenAgain", new Vector2(0f, -190f), new Vector2(360f, 72f), SpriteIcon("icon_sound.png"), "再听一次", font, Hex("#FFFDF7"), Hex("#3B342C"), out var listenLabel, out _);
            var backStory = PillButton(card, "BtnBackToStory", new Vector2(0f, -278f), new Vector2(410f, 82f), null, "回到故事", font, Hex("#E8B85E"), Hex("#3B342C"), out var backStoryLabel, out _);
            var backLessons = PillButton(card, "BtnBackToLessons", new Vector2(0f, -360f), new Vector2(410f, 66f), null, "返回书架", font, Hex("#FFFDF7"), Hex("#6B5140"), out var backLessonsLabel, out _);
            var view = root.AddComponent<L0StoryGlossPopupView>();
            Assign(view, "btnClose", close, "btnListenAgain", listen, "btnBackToStory", backStory, "btnBackToLessons", backLessons,
                "eyebrowLabel", eyebrow, "wordTitle", title, "wordMeaning", meaning, "exampleCopy", example,
                "listenAgainLabel", listenLabel, "backToStoryLabel", backStoryLabel, "backToLessonsLabel", backLessonsLabel);
            Save(root, "L0StoryGlossPopup.prefab");
        }

        private static void BuildPause(TMP_FontAsset font)
        {
            var root = CreateRoot("L0StoryPausePopup");
            Backdrop(root.transform);
            var card = Card(root.transform, 800f, 540f);
            var heading = Text("Heading", card, "先休息一下", 39f, Hex("#3B342C"), new Vector2(0f, 175f), new Vector2(600f, 58f), font, true, TextAlignmentOptions.Center);
            var cont = PillButton(card, "BtnContinue", new Vector2(0f, 65f), new Vector2(330f, 86f), SpriteIcon("icon_play.png"), "继续", font, Hex("#E8B85E"), Hex("#3B342C"), out var contLabel, out _);
            var music = PillButton(card, "BtnMusic", new Vector2(-170f, -100f), new Vector2(250f, 82f), SpriteIcon("icon_music.png"), "音乐 开", font, Hex("#FFFDF7"), Hex("#3B342C"), out var musicLabel, out var musicIcon);
            var zoomOut = PillButton(card, "BtnZoomOut", new Vector2(75f, -100f), new Vector2(76f, 82f), null, "-", font, Hex("#FFFDF7"), Hex("#3B342C"), out _, out _);
            var zoomReset = PillButton(card, "BtnZoomReset", new Vector2(185f, -100f), new Vector2(126f, 82f), null, "100%", font, Hex("#FFFDF7"), Hex("#3B342C"), out var zoomLabel, out _);
            var zoomIn = PillButton(card, "BtnZoomIn", new Vector2(295f, -100f), new Vector2(76f, 82f), null, "+", font, Hex("#FFFDF7"), Hex("#3B342C"), out _, out _);
            var view = root.AddComponent<L0StoryPausePopupView>();
            Assign(view, "headingLabel", heading, "continueLabel", contLabel, "musicLabel", musicLabel, "zoomLabel", zoomLabel,
                "btnContinue", cont, "btnMusic", music, "btnZoomOut", zoomOut, "btnZoomReset", zoomReset, "btnZoomIn", zoomIn,
                "musicIcon", musicIcon, "musicOnSprite", SpriteIcon("icon_music.png"), "musicMutedSprite", SpriteIcon("icon_music_muted.png"));
            Save(root, "L0StoryPausePopup.prefab");
        }

        private static void BuildEnding(TMP_FontAsset font)
        {
            var root = CreateRoot("L0StoryEndingPopup");
            Backdrop(root.transform);
            var card = Card(root.transform, 850f, 690f);
            ImageBox("EndingArt", card, Card("word_happy.png"), new Vector2(0f, 145f), new Vector2(300f, 215f), Color.white, false, true);
            var title = Text("Title", card, "睡不醒的 Luna", 40f, Hex("#3B342C"), new Vector2(0f, -5f), new Vector2(640f, 58f), font, true, TextAlignmentOptions.Center);
            var rewardRt = Rect("RewardPill", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -88f), new Vector2(145f, 64f));
            var rewardBg = AddImage(rewardRt.gameObject, Slice("slice_pill_48.png"), Hex("#FFF3C9"), true);
            rewardBg.raycastTarget = false;
            ImageBox("Star", rewardRt, AssetDatabase.LoadAssetAtPath<Sprite>(StarPath), new Vector2(-34f, 0f), new Vector2(42f, 42f), Color.white, false, true);
            Text("RewardText", rewardRt, "+1", 27f, Hex("#8A6536"), new Vector2(22f, 0f), new Vector2(58f, 42f), font, true, TextAlignmentOptions.Center);
            var home = PillButton(card, "BtnHome", new Vector2(-180f, -235f), new Vector2(315f, 88f), SpriteIcon("icon_bookshelf.png"), "返回书架", font, Hex("#FFFDF7"), Hex("#3B342C"), out var homeLabel, out _);
            var replay = PillButton(card, "BtnReplay", new Vector2(180f, -235f), new Vector2(315f, 88f), SpriteIcon("icon_replay.png"), "再玩一次", font, Hex("#E8B85E"), Hex("#3B342C"), out var replayLabel, out _);
            var view = root.AddComponent<L0StoryEndingPopupView>();
            Assign(view, "titleLabel", title, "homeLabel", homeLabel, "replayLabel", replayLabel, "btnHome", home, "btnReplay", replay);
            Save(root, "L0StoryEndingPopup.prefab");
        }

        private static GameObject CreateRoot(string name)
        {
            var root = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)root.transform;
            rt.sizeDelta = new Vector2(2048f, 1536f);
            return root;
        }

        private static void Backdrop(Transform parent)
        {
            var rt = Rect("DimBackdrop", parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            StretchExisting(rt, 0f, 0f, 0f, 0f);
            var img = AddImage(rt.gameObject, null, Hex("#2D2A26A6"), false);
            img.raycastTarget = true;
        }

        private static RectTransform Card(Transform parent, float w, float h)
        {
            var rt = Rect("PopupCard", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            var img = AddImage(rt.gameObject, Slice("slice_panel_32.png"), Hex("#FFF8EA"), true);
            img.raycastTarget = true;
            return rt;
        }

        private static Button CloseButton(Transform parent, TMP_FontAsset font, float x, float y)
        {
            return CircleButton(parent, "BtnClose", new Vector2(x, y), 66f, SpriteIcon("icon_close.png"), Hex("#FFFDF7"), Hex("#6B5140"));
        }

        private static Button CircleButton(Transform parent, string name, Vector2 pos, float size, Sprite icon, Color bgColor, Color iconColor)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var bg = AddImage(rt.gameObject, Slice("slice_circle.png"), bgColor, false);
            var button = MakeButton(rt.gameObject, bg);
            var iconImg = ImageBox("Icon", rt, icon, Vector2.zero, new Vector2(size * 0.48f, size * 0.48f), iconColor, false, true);
            iconImg.raycastTarget = false;
            return button;
        }

        private static Button PillButton(Transform parent, string name, Vector2 pos, Vector2 size, Sprite icon, string label, TMP_FontAsset font, Color bgColor, Color textColor, out TMP_Text labelText, out Image iconImage)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var bg = AddImage(rt.gameObject, Slice("slice_pill_48.png"), bgColor, true);
            var button = MakeButton(rt.gameObject, bg);
            float textX = icon != null ? 18f : 0f;
            labelText = Text("Label", rt, label, Mathf.Min(28f, size.y * 0.34f), textColor, new Vector2(textX, 0f), new Vector2(size.x - 36f, size.y - 12f), font, true, TextAlignmentOptions.Center);
            iconImage = null;
            if (icon != null)
                iconImage = ImageBox("Icon", rt, icon, new Vector2(-size.x * 0.5f + 42f, 0f), new Vector2(38f, 38f), textColor, false, true);
            return button;
        }

        private static Image ImageBox(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size, Color color, bool sliced, bool preserve)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);
            var img = AddImage(rt.gameObject, sprite, color, sliced, preserve);
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text Text(string name, Transform parent, string text, float size, Color color, Vector2 pos, Vector2 rect, TMP_FontAsset font, bool bold, TextAlignmentOptions align)
        {
            var rt = Rect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, rect);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            tmp.enableWordWrapping = true;
            tmp.overflowMode = TextOverflowModes.Overflow;
            tmp.raycastTarget = false;
            tmp.extraPadding = true;
            return tmp;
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

        private static void StretchExisting(RectTransform rt, float left, float top, float right, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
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
            colors.fadeDuration = 0.06f;
            button.colors = colors;
            return button;
        }

        private static void Assign(Component component, params object[] pairs)
        {
            var so = new SerializedObject(component);
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                string propertyName = (string)pairs[i];
                object value = pairs[i + 1];
                var prop = so.FindProperty(propertyName);
                if (prop == null)
                {
                    Debug.LogError("[L0StorySlice] Missing serialized property " + propertyName + " on " + component.GetType().Name);
                    continue;
                }
                if (value is System.Array array && !(value is Object))
                {
                    prop.arraySize = array.Length;
                    for (int a = 0; a < array.Length; a++) prop.GetArrayElementAtIndex(a).objectReferenceValue = (Object)array.GetValue(a);
                }
                else prop.objectReferenceValue = (Object)value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Sprite Slice(string name) => LoadSprite(SlicePath + name);
        private static Sprite SpriteIcon(string name) => LoadSprite(IconPath + name);
        private static Sprite Card(string name) => LoadSprite(CardPath + name);

        private static Sprite LoadSprite(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) Debug.LogWarning("[L0StorySlice] Missing sprite: " + path);
            return sprite;
        }

        private static TMP_FontAsset LoadFont()
        {
            var config = AssetDatabase.LoadAssetAtPath<L0DemoConfig>("Assets/Level 0 Assets/Data/L0DemoConfig.asset");
            if (config != null && config.cjkFont != null) return config.cjkFont;
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Deer/AssetsHotfix/BaseAssets/Font/ChillRoundGothic_Medium SDF.asset");
            return font != null ? font : TMP_Settings.defaultFontAsset;
        }

        private static void Save(GameObject root, string fileName)
        {
            string path = PrefabRoot + "/" + fileName;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static Color Hex(string value)
        {
            return ColorUtility.TryParseHtmlString(value, out var color) ? color : Color.magenta;
        }
    }
}
