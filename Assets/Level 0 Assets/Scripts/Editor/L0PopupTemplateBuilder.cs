using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Unity.VectorGraphics;

namespace L0Demo.V14.EditorTools
{
    public static class L0PopupTemplateBuilder
    {
        private const string Dir = "Assets/Level 0 Assets/Prefabs/Story/Modular";
        private const string BearCardPath = "Assets/Level 0 Assets/Art/Generated/Cards/word_bear.png";
        private const string SunCardPath = "Assets/Level 0 Assets/Art/Generated/Cards/word_sun.png";
        private const string MoonCardPath = "Assets/Level 0 Assets/Art/Generated/Cards/word_moon.png";

        [MenuItem("Tools/Level 0/V14/7. Build Popup Template & Modules", false, 207)]
        public static void BuildAll()
        {
            Directory.CreateDirectory(Dir);
            L0V14ArtImporter.ImportAll();
            L0V14UIFactory.ResetPadCache();

            var pickImage = BuildPickImage();
            var pickWord = BuildPickWord();
            var viewWord = BuildViewWord();
            var viewImage = BuildViewImage();
            var helpContinue = BuildHelpContinue();
            var voiceInput = BuildVoiceInput();
            BuildPairing();
            BuildTemplate(viewImage, helpContinue);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[L0V14] modular popup template & 7 modules rebuilt");
        }

        private static RectTransform CreateModuleRoot(string name, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(LayoutElement));
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            var le = go.GetComponent<LayoutElement>();
            le.preferredWidth = w;
            le.preferredHeight = h;
            le.minWidth = w;
            le.minHeight = h;
            return rt;
        }

        private static T SaveModule<T>(RectTransform root, string name) where T : L0PopupModuleBase
        {
            string path = Dir + "/" + name + ".prefab";
            var prefabGo = PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
            Object.DestroyImmediate(root.gameObject);
            return prefabGo != null ? prefabGo.GetComponent<T>() : null;
        }

        private static Image AddSlicedImage(Transform parent, string name, string spriteKey, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = L0V14UIFactory.Sprite(spriteKey);
            img.type = img.sprite != null && img.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;
            img.raycastTarget = raycast;
            return img;
        }

        private static TextMeshProUGUI AddCenteredText(Transform parent, string name, string text, float size, Color color, bool bold)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(12f, 6f);
            rt.offsetMax = new Vector2(-12f, -6f);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (L0V14UIFactory.Font != null) t.font = L0V14UIFactory.Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.raycastTarget = false;
            return t;
        }

        private static SVGImage AddCenteredSvg(Transform parent, string name, float w, float h, Color color, string iconFile, float dx = 0f, float dy = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(SVGImage));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(dx, dy);
            var svg = go.GetComponent<SVGImage>();
            svg.sprite = L0V14UIFactory.SvgSprite(iconFile);
            svg.color = color;
            svg.preserveAspect = true;
            svg.raycastTarget = false;
            return svg;
        }

        private static RectTransform AddCheckBadge(Transform parent, float size, float iconSize, float x, float y)
        {
            var go = new GameObject("CheckBadge", typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(x, y);
            var img = go.GetComponent<Image>();
            img.sprite = L0V14UIFactory.Sprite(L0V14Spec.SBadgeCorrectCheck);
            img.type = Image.Type.Simple;
            img.color = Color.white;
            img.raycastTarget = false;
            AddCenteredSvg(rt, "CheckIcon", iconSize, iconSize, Color.white, "check");
            go.SetActive(false);
            return rt;
        }

        private static L0PopupPairingModule BuildPairing()
        {
            const float w = 365f;
            const float rowH = 72f;
            const float spacing = 10f;
            const int count = 3;
            float h = count * rowH + (count - 1) * spacing;
            var root = CreateModuleRoot("L0ModPairing", w, h);

            var mod = root.gameObject.AddComponent<L0PopupPairingModule>();
            mod.layout.preferredWidth = w;
            mod.layout.preferredHeight = h;
            mod.layout.rowHeight = rowH;
            mod.layout.rowSpacing = spacing;
            mod.layout.leftColumnWidth = 92f;
            mod.layout.rightColumnWidth = 234f;
            mod.layout.lineChannelWidth = 39f;
            mod.config.useSpriteSheetAnimation = true;
            mod.config.columns = 2;
            mod.config.rows = 2;
            mod.config.fps = 4f;
            mod.cardSprite = L0V14UIFactory.Sprite(L0V14Spec.SCardPairItem);
            mod.dotSprite = L0V14UIFactory.Sprite(L0V14Spec.SBadgeCorrectCheck);

            var moon = AssetDatabase.LoadAssetAtPath<Sprite>(MoonCardPath);
            var bear = AssetDatabase.LoadAssetAtPath<Sprite>(BearCardPath);
            var sun = AssetDatabase.LoadAssetAtPath<Sprite>(SunCardPath);
            mod.config.sprites = new[] { moon, bear, sun };
            mod.config.words = new[] { "bear", "sun", "moon" };
            mod.config.pairs = new SpriteStringSerializedDictionary();
            mod.config.pairs.Set(moon, "moon");
            mod.config.pairs.Set(bear, "bear");
            mod.config.pairs.Set(sun, "sun");

            var linesGo = new GameObject("LinesLayer", typeof(RectTransform), typeof(Image));
            var lines = linesGo.GetComponent<RectTransform>();
            lines.SetParent(root, false);
            lines.anchorMin = Vector2.zero;
            lines.anchorMax = Vector2.one;
            lines.offsetMin = Vector2.zero;
            lines.offsetMax = Vector2.zero;
            var linesImg = linesGo.GetComponent<Image>();
            linesImg.color = Color.clear;
            linesImg.raycastTarget = false;
            mod.linesLayer = lines;

            var leftGo = new GameObject("LeftColumn", typeof(RectTransform));
            var leftCol = leftGo.GetComponent<RectTransform>();
            leftCol.SetParent(root, false);
            leftCol.anchorMin = new Vector2(0f, 0f);
            leftCol.anchorMax = new Vector2(0f, 1f);
            leftCol.pivot = new Vector2(0f, 0.5f);
            leftCol.sizeDelta = new Vector2(92f, 0f);
            leftCol.anchoredPosition = Vector2.zero;
            mod.leftColumn = leftCol;

            var rightGo = new GameObject("RightColumn", typeof(RectTransform));
            var rightCol = rightGo.GetComponent<RectTransform>();
            rightCol.SetParent(root, false);
            rightCol.anchorMin = new Vector2(0f, 0f);
            rightCol.anchorMax = new Vector2(0f, 1f);
            rightCol.pivot = new Vector2(0f, 0.5f);
            rightCol.sizeDelta = new Vector2(234f, 0f);
            rightCol.anchoredPosition = new Vector2(131f, 0f);
            mod.rightColumn = rightCol;

            mod.leftButtons = new Button[count];
            mod.rightButtons = new Button[count];
            mod.leftBackgrounds = new Image[count];
            mod.rightBackgrounds = new Image[count];
            mod.leftImages = new Image[count];
            mod.leftSequencePlayers = new L0SpriteSequencePlayer[count];
            mod.wordLabels = new TMP_Text[count];

            for (int i = 0; i < count; i++)
            {
                float y = -i * (rowH + spacing);

                var lgo = new GameObject("Left" + i, typeof(RectTransform), typeof(Image), typeof(Button));
                var lrt = lgo.GetComponent<RectTransform>();
                lrt.SetParent(leftCol, false);
                lrt.anchorMin = lrt.anchorMax = new Vector2(0f, 1f);
                lrt.pivot = new Vector2(0f, 1f);
                lrt.sizeDelta = new Vector2(82f, rowH);
                lrt.anchoredPosition = new Vector2(5f, y);
                var lbg = lgo.GetComponent<Image>();
                lbg.sprite = mod.cardSprite;
                lbg.type = Image.Type.Simple;
                lbg.color = Color.white;
                var lbtn = lgo.GetComponent<Button>();
                lbtn.targetGraphic = lbg;

                var artGo = new GameObject("Image", typeof(RectTransform), typeof(Image), typeof(L0SpriteSequencePlayer));
                var artRt = artGo.GetComponent<RectTransform>();
                artRt.SetParent(lrt, false);
                artRt.anchorMin = Vector2.zero;
                artRt.anchorMax = Vector2.one;
                artRt.offsetMin = new Vector2(7f, 7f);
                artRt.offsetMax = new Vector2(-7f, -7f);
                var art = artGo.GetComponent<Image>();
                art.sprite = mod.config.sprites[i];
                art.preserveAspect = true;
                art.raycastTarget = false;
                var sequencePlayer = artGo.GetComponent<L0SpriteSequencePlayer>();
                sequencePlayer.targetImage = art;
                sequencePlayer.playOnAwake = false;

                var rgo = new GameObject("Right" + i, typeof(RectTransform), typeof(Image), typeof(Button));
                var rrt = rgo.GetComponent<RectTransform>();
                rrt.SetParent(rightCol, false);
                rrt.anchorMin = rrt.anchorMax = new Vector2(0f, 1f);
                rrt.pivot = new Vector2(0f, 1f);
                rrt.sizeDelta = new Vector2(226f, rowH);
                rrt.anchoredPosition = new Vector2(4f, y);
                var rbg = rgo.GetComponent<Image>();
                rbg.sprite = mod.cardSprite;
                rbg.type = Image.Type.Simple;
                rbg.color = Color.white;
                var rbtn = rgo.GetComponent<Button>();
                rbtn.targetGraphic = rbg;
                var label = AddCenteredText(rrt, "Word", mod.config.words[i], 24f, L0V14Spec.WarmInk, true);

                mod.leftButtons[i] = lbtn;
                mod.leftBackgrounds[i] = lbg;
                mod.leftImages[i] = art;
                mod.leftSequencePlayers[i] = sequencePlayer;
                mod.rightButtons[i] = rbtn;
                mod.rightBackgrounds[i] = rbg;
                mod.wordLabels[i] = label;
            }

            mod.ApplyInspectorToView();
            return SaveModule<L0PopupPairingModule>(root, "L0ModPairing");
        }

        private static L0PopupPickImageModule BuildPickImage()
        {
            var root = CreateModuleRoot("L0ModPickImage", 430f, 190f);
            var hlg = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 18f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var mod = root.gameObject.AddComponent<L0PopupPickImageModule>();
            mod.layout.preferredWidth = 430f;
            mod.layout.preferredHeight = 190f;
            mod.optionButtons = new Button[2];
            mod.cardBackgrounds = new Image[2];
            mod.sequencePlayers = new L0SpriteSequencePlayer[2];
            mod.checkBadges = new RectTransform[2];

            var bearSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BearCardPath);
            var sunSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SunCardPath);
            mod.config.leftOption = new L0ImageOptionConfig
            {
                sprite = bearSprite,
                useSpriteSheetAnimation = true,
                columns = 2,
                rows = 2,
                fps = 4f
            };
            mod.config.rightOption = new L0ImageOptionConfig
            {
                sprite = sunSprite,
                useSpriteSheetAnimation = true,
                columns = 2,
                rows = 2,
                fps = 4f
            };
            mod.config.correctIndex = 0;

            for (int i = 0; i < 2; i++)
            {
                var cardGo = new GameObject("Option" + i, typeof(RectTransform), typeof(Image), typeof(Button));
                var cardRt = cardGo.GetComponent<RectTransform>();
                cardRt.SetParent(root, false);
                var bg = cardGo.GetComponent<Image>();
                bg.sprite = L0V14UIFactory.Sprite(L0V14Spec.SCardChoice);
                bg.type = Image.Type.Simple;
                bg.color = Color.white;
                var btn = cardGo.GetComponent<Button>();
                btn.targetGraphic = bg;

                var artGo = new GameObject("Art", typeof(RectTransform), typeof(Image), typeof(L0SpriteSequencePlayer));
                var artRt = artGo.GetComponent<RectTransform>();
                artRt.SetParent(cardRt, false);
                artRt.anchorMin = Vector2.zero;
                artRt.anchorMax = Vector2.one;
                artRt.offsetMin = new Vector2(18f, 18f);
                artRt.offsetMax = new Vector2(-18f, -18f);
                var artImg = artGo.GetComponent<Image>();
                artImg.preserveAspect = true;
                artImg.raycastTarget = false;
                var player = artGo.GetComponent<L0SpriteSequencePlayer>();
                player.targetImage = artImg;

                mod.optionButtons[i] = btn;
                mod.cardBackgrounds[i] = bg;
                mod.sequencePlayers[i] = player;
                mod.checkBadges[i] = AddCheckBadge(cardRt, 34f, 18f, -13f, -13f);
            }

            mod.ApplyInspectorToView();
            return SaveModule<L0PopupPickImageModule>(root, "L0ModPickImage");
        }

        private static L0PopupPickWordModule BuildPickWord()
        {
            var root = CreateModuleRoot("L0ModPickWord", 430f, 92f);
            var hlg = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 18f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var mod = root.gameObject.AddComponent<L0PopupPickWordModule>();
            mod.layout.preferredWidth = 430f;
            mod.layout.preferredHeight = 92f;
            mod.config.leftWord = "bear";
            mod.config.rightWord = "sun";
            mod.config.correctIndex = 0;
            mod.optionButtons = new Button[2];
            mod.cardBackgrounds = new Image[2];
            mod.wordLabels = new TMP_Text[2];
            mod.checkBadges = new RectTransform[2];

            for (int i = 0; i < 2; i++)
            {
                var cardGo = new GameObject("WordOption" + i, typeof(RectTransform), typeof(Image), typeof(Button));
                var cardRt = cardGo.GetComponent<RectTransform>();
                cardRt.SetParent(root, false);
                var bg = cardGo.GetComponent<Image>();
                bg.sprite = L0V14UIFactory.Sprite(L0V14Spec.SCardPairItem);
                bg.type = Image.Type.Simple;
                bg.color = Color.white;
                var btn = cardGo.GetComponent<Button>();
                btn.targetGraphic = bg;

                var label = AddCenteredText(cardRt, "Word", i == 0 ? mod.config.leftWord : mod.config.rightWord, 28f, L0V14Spec.WarmInk, true);
                mod.optionButtons[i] = btn;
                mod.cardBackgrounds[i] = bg;
                mod.wordLabels[i] = label;
                mod.checkBadges[i] = AddCheckBadge(cardRt, 32f, 17f, -12f, -10f);
            }

            return SaveModule<L0PopupPickWordModule>(root, "L0ModPickWord");
        }

        private static L0PopupViewWordModule BuildViewWord()
        {
            var root = CreateModuleRoot("L0ModViewWord", 360f, 76f);
            AddSlicedImage(root, "WellBg", L0V14Spec.SCardChoiceHeader, false);
            var wordText = AddCenteredText(root, "Word", "bear", 38f, L0V14Spec.ValaPurple, true);
            wordText.rectTransform.offsetMin = new Vector2(64f, 6f);
            wordText.rectTransform.offsetMax = new Vector2(-64f, -6f);

            var replayGo = new GameObject("ReplayButton", typeof(RectTransform), typeof(Image), typeof(Button));
            var replayRt = replayGo.GetComponent<RectTransform>();
            replayRt.SetParent(root, false);
            replayRt.anchorMin = new Vector2(0f, 0.5f);
            replayRt.anchorMax = new Vector2(0f, 0.5f);
            replayRt.pivot = new Vector2(0.5f, 0.5f);
            replayRt.sizeDelta = new Vector2(46f, 46f);
            replayRt.anchoredPosition = new Vector2(34f, 0f);
            var replayImg = replayGo.GetComponent<Image>();
            replayImg.sprite = L0V14UIFactory.Sprite(L0V14Spec.SBtnSpeechReplay);
            replayImg.type = Image.Type.Simple;
            var replayBtn = replayGo.GetComponent<Button>();
            replayBtn.targetGraphic = replayImg;
            var replayIcon = AddCenteredSvg(replayRt, "Icon", 22f, 22f, L0V14Spec.ValaYellowText, "sound", 0f, 1f);

            var audioSource = root.gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;

            var mod = root.gameObject.AddComponent<L0PopupViewWordModule>();
            mod.layout.preferredWidth = 360f;
            mod.layout.preferredHeight = 76f;
            mod.config.word = "bear";
            mod.config.showReplayButton = true;
            mod.wordText = wordText;
            mod.replayButton = replayBtn;
            mod.replayIcon = replayIcon;
            mod.audioSource = audioSource;
            return SaveModule<L0PopupViewWordModule>(root, "L0ModViewWord");
        }

        private static L0PopupViewImageModule BuildViewImage()
        {
            var root = CreateModuleRoot("L0ModViewImage", 360f, 156f);
            AddSlicedImage(root, "WellBg", L0V14Spec.SCardSpeechInner, false);

            var artGo = new GameObject("Art", typeof(RectTransform), typeof(Image), typeof(L0SpriteSequencePlayer));
            var artRt = artGo.GetComponent<RectTransform>();
            artRt.SetParent(root, false);
            artRt.anchorMin = Vector2.zero;
            artRt.anchorMax = Vector2.one;
            artRt.offsetMin = new Vector2(20f, 14f);
            artRt.offsetMax = new Vector2(-20f, -14f);
            var img = artGo.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            var player = artGo.GetComponent<L0SpriteSequencePlayer>();
            player.targetImage = img;

            var replayGo = new GameObject("ReplayButton", typeof(RectTransform), typeof(Image), typeof(Button));
            var replayRt = replayGo.GetComponent<RectTransform>();
            replayRt.SetParent(root, false);
            replayRt.anchorMin = new Vector2(1f, 0f);
            replayRt.anchorMax = new Vector2(1f, 0f);
            replayRt.pivot = new Vector2(0.5f, 0.5f);
            replayRt.sizeDelta = new Vector2(46f, 46f);
            replayRt.anchoredPosition = new Vector2(-32f, 32f);
            var replayImg = replayGo.GetComponent<Image>();
            replayImg.sprite = L0V14UIFactory.Sprite(L0V14Spec.SBtnSpeechReplay);
            replayImg.type = Image.Type.Simple;
            var replayBtn = replayGo.GetComponent<Button>();
            replayBtn.targetGraphic = replayImg;
            var replayIcon = AddCenteredSvg(replayRt, "Icon", 22f, 22f, L0V14Spec.ValaYellowText, "sound", 0f, 1f);

            var audioSource = root.gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;

            var mod = root.gameObject.AddComponent<L0PopupViewImageModule>();
            mod.layout.preferredWidth = 360f;
            mod.layout.preferredHeight = 156f;
            mod.config.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BearCardPath);
            mod.config.useSpriteSheetAnimation = true;
            mod.config.columns = 2;
            mod.config.rows = 2;
            mod.config.fps = 4f;
            mod.config.showReplayButton = true;
            mod.sequencePlayer = player;
            mod.replayButton = replayBtn;
            mod.replayIcon = replayIcon;
            mod.audioSource = audioSource;
            mod.ApplyInspectorToView();
            return SaveModule<L0PopupViewImageModule>(root, "L0ModViewImage");
        }

        private static L0PopupHelpContinueModule BuildHelpContinue()
        {
            var root = CreateModuleRoot("L0ModHelpContinue", 360f, 58f);
            var hlg = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 18f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var helpGo = new GameObject("HelpButton", typeof(RectTransform), typeof(Image), typeof(Button));
            helpGo.GetComponent<RectTransform>().SetParent(root, false);
            var helpImg = helpGo.GetComponent<Image>();
            helpImg.sprite = L0V14UIFactory.Sprite(L0V14Spec.SBtnSecondary);
            helpImg.type = Image.Type.Simple;
            var helpBtn = helpGo.GetComponent<Button>();
            helpBtn.targetGraphic = helpImg;
            var helpText = AddCenteredText(helpGo.transform, "Label", "帮我一下", 18f, L0V14Spec.ValaCyanText, true);

            var contGo = new GameObject("ContinueButton", typeof(RectTransform), typeof(Image), typeof(Button));
            contGo.GetComponent<RectTransform>().SetParent(root, false);
            var contImg = contGo.GetComponent<Image>();
            contImg.sprite = L0V14UIFactory.Sprite(L0V14Spec.SBtnPrimary);
            contImg.type = Image.Type.Simple;
            var contBtn = contGo.GetComponent<Button>();
            contBtn.targetGraphic = contImg;
            var contIcon = AddCenteredSvg(contGo.transform, "Icon", 15.6f, 15.6f, L0V14Spec.ValaYellowText, "play_outline", 1.2f, 0.6f);

            var mod = root.gameObject.AddComponent<L0PopupHelpContinueModule>();
            mod.layout.preferredWidth = 360f;
            mod.layout.preferredHeight = 58f;
            mod.config.helpLabel = "帮我一下";
            mod.helpButton = helpBtn;
            mod.helpText = helpText;
            mod.continueButton = contBtn;
            mod.continueIcon = contIcon;
            return SaveModule<L0PopupHelpContinueModule>(root, "L0ModHelpContinue");
        }

        private static L0PopupVoiceInputModule BuildVoiceInput()
        {
            var root = CreateModuleRoot("L0ModVoiceInput", 140f, 96f);

            var micGo = new GameObject("MicButton", typeof(RectTransform), typeof(Image), typeof(Button));
            var micRt = micGo.GetComponent<RectTransform>();
            micRt.SetParent(root, false);
            micRt.anchorMin = new Vector2(0.5f, 0.5f);
            micRt.anchorMax = new Vector2(0.5f, 0.5f);
            micRt.pivot = new Vector2(0.5f, 0.5f);
            micRt.anchoredPosition = Vector2.zero;
            micRt.sizeDelta = new Vector2(92f, 92f);
            var micImg = micGo.GetComponent<Image>();
            micImg.sprite = L0V14UIFactory.Sprite(L0V14Spec.SBtnSpeechMic);
            micImg.type = Image.Type.Simple;
            var micBtn = micGo.GetComponent<Button>();
            micBtn.targetGraphic = micImg;
            var micIcon = AddCenteredSvg(micRt, "Icon", 34f, 34f, Color.white, "mic", 0f, 1f);

            var waveGo = new GameObject("Wave", typeof(RectTransform));
            var waveRt = waveGo.GetComponent<RectTransform>();
            waveRt.SetParent(micRt, false);
            waveRt.anchorMin = new Vector2(0.5f, 0.5f);
            waveRt.anchorMax = new Vector2(0.5f, 0.5f);
            waveRt.pivot = new Vector2(0.5f, 0.5f);
            waveRt.sizeDelta = new Vector2(28f, 22f);
            var bars = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                var bar = L0V14UIFactory.LSolid(waveRt, "Bar" + i, i * 10f, 0f, 5f, 22f, L0V14Spec.Hex("#fff8d8"));
                bars[i] = bar.rectTransform;
            }
            waveGo.SetActive(false);

            var mod = root.gameObject.AddComponent<L0PopupVoiceInputModule>();
            mod.layout.preferredWidth = 140f;
            mod.layout.preferredHeight = 96f;
            mod.config.targetWord = "bear";
            mod.micButton = micBtn;
            mod.micButtonImage = micImg;
            mod.purpleMicSprite = micImg.sprite;
            mod.greenPassSprite = L0V14UIFactory.Sprite(L0V14Spec.SBtnMicPass);
            mod.micIconSprite = micIcon != null ? micIcon.sprite : null;
            mod.checkIconSprite = L0V14UIFactory.SvgSprite("check");
            mod.micIcon = micIcon;
            mod.waveRoot = waveRt;
            mod.waveBars = bars;
            return SaveModule<L0PopupVoiceInputModule>(root, "L0ModVoiceInput");
        }

        private static void BuildTemplate(L0PopupModuleBase defaultModA, L0PopupModuleBase defaultModB)
        {
            var root = L0V14UIFactory.Root("L0PopupTemplate");
            var cg = root.gameObject.AddComponent<CanvasGroup>();
            L0V14UIFactory.Solid(root, "Dim", new Color(36f / 255f, 46f / 255f, 38f / 255f, 0.58f), true);

            var panelGo = new GameObject("PanelRoot", typeof(RectTransform));
            var panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.SetParent(root, false);
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(460f, 340f);

            float bodyPad = L0V14UIFactory.Pad(L0V14Spec.SPanelTemplateBody);
            var bodyBgGo = new GameObject("BodyBg", typeof(RectTransform), typeof(Image));
            var bodyBgRt = bodyBgGo.GetComponent<RectTransform>();
            bodyBgRt.SetParent(panelRt, false);
            bodyBgRt.anchorMin = Vector2.zero;
            bodyBgRt.anchorMax = Vector2.one;
            bodyBgRt.offsetMin = new Vector2(-bodyPad, -bodyPad);
            bodyBgRt.offsetMax = new Vector2(bodyPad, bodyPad);
            var bodyBgImg = bodyBgGo.GetComponent<Image>();
            bodyBgImg.sprite = L0V14UIFactory.Sprite(L0V14Spec.SPanelTemplateBody);
            bodyBgImg.type = Image.Type.Sliced;
            bodyBgImg.pixelsPerUnitMultiplier = 2f;
            bodyBgImg.color = Color.white;

            var headerGo = new GameObject("Header", typeof(RectTransform), typeof(Image));
            var headerRt = headerGo.GetComponent<RectTransform>();
            headerRt.SetParent(panelRt, false);
            headerRt.anchorMin = new Vector2(0f, 1f);
            headerRt.anchorMax = new Vector2(1f, 1f);
            headerRt.pivot = new Vector2(0.5f, 1f);
            headerRt.offsetMin = new Vector2(3f, -59f);
            headerRt.offsetMax = new Vector2(-3f, -3f);
            var headerImg = headerGo.GetComponent<Image>();
            headerImg.sprite = L0V14UIFactory.Sprite(L0V14Spec.SPanelTemplateHeaderWave);
            headerImg.type = Image.Type.Sliced;
            headerImg.pixelsPerUnitMultiplier = 2f;
            headerImg.color = Color.white;
            headerImg.raycastTarget = false;

            var waveGo = new GameObject("WaveEdge", typeof(RectTransform), typeof(Image));
            var waveRt = waveGo.GetComponent<RectTransform>();
            waveRt.SetParent(panelRt, false);
            waveRt.anchorMin = new Vector2(0f, 1f);
            waveRt.anchorMax = new Vector2(1f, 1f);
            waveRt.pivot = new Vector2(0.5f, 1f);
            waveRt.offsetMin = new Vector2(3f, -69f);
            waveRt.offsetMax = new Vector2(-3f, -59f);
            var waveImg = waveGo.GetComponent<Image>();
            waveImg.sprite = L0V14UIFactory.Sprite(L0V14Spec.SPanelTemplateWaveTile);
            waveImg.type = Image.Type.Tiled;
            waveImg.pixelsPerUnitMultiplier = 2f;
            waveImg.color = Color.white;
            waveImg.raycastTarget = false;

            var titleText = AddCenteredText(headerRt, "Title", "互动练习", 22f, Color.white, true);
            titleText.rectTransform.offsetMin = new Vector2(24f, 6f);
            titleText.rectTransform.offsetMax = new Vector2(-24f, -4f);

            var contentGo = new GameObject("ContentRoot", typeof(RectTransform), typeof(VerticalLayoutGroup));
            var contentRt = contentGo.GetComponent<RectTransform>();
            contentRt.SetParent(panelRt, false);
            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.spacing = 14f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = false;
            vlg.childForceExpandHeight = false;

            var controller = root.gameObject.AddComponent<L0PopupTemplateController>();
            controller.group = cg;
            controller.config.title = "互动练习";
            controller.layout.bodyShadowPad = bodyPad;
            controller.panelRoot = panelRt;
            controller.bodyBg = bodyBgRt;
            controller.headerRoot = headerRt;
            controller.waveEdge = waveRt;
            controller.titleText = titleText;
            controller.contentRoot = contentRt;
            controller.contentLayout = vlg;
            if (defaultModA != null) controller.modules.Add(defaultModA);
            if (defaultModB != null) controller.modules.Add(defaultModB);
            controller.SyncModulesAndLayout();

            PrefabUtility.SaveAsPrefabAsset(root.gameObject, Dir + "/L0PopupTemplate.prefab");
            Object.DestroyImmediate(root.gameObject);
        }
    }
}
