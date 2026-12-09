using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14.EditorTools
{
    /// <summary>Builds Mini World popup prefabs.</summary>
    public static class L0V14MiniWorldPopupBuilder
    {
        private const string Dir = "Assets/Level 0 Assets/Prefabs/MiniWorld";

        [MenuItem("Tools/Level 0/V14/5b. Rebuild Mini World Popup Prefabs", false, 205)]
        public static void BuildAll()
        {
            L0V14UIFactory.ResetPadCache();
            BuildChallenge();
            BuildCardFocus();
            BuildMilestone();
            BuildAlbum();
            AssetDatabase.SaveAssets();
            Debug.Log("[L0V14] Mini World popup prefabs rebuilt");
        }

        private static RectTransform Begin(string name)
        {
            var rt = L0V14UIFactory.Root(name);
            rt.gameObject.AddComponent<CanvasGroup>();
            L0V14UIFactory.Solid(rt, "Dim", new Color(0.14f, 0.19f, 0.15f, 0.58f));
            return rt;
        }

        private static void Save(RectTransform root, string name)
        {
            System.IO.Directory.CreateDirectory(Dir);
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, Dir + "/" + name + ".prefab");
            Object.DestroyImmediate(root.gameObject);
        }

        private static Button CloseButton(Transform parent, float x, float y)
        {
            var b = L0V14UIFactory.AButton(parent, "CloseButton", x, y, 40f, 40f, L0V14Spec.SBtnCloseRed, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(b.transform, "Icon", 18f, 18f, L0V14Spec.ValaCloseIcon, "close");
            b.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            return b;
        }

        private static void WaveTitle(RectTransform root, string text, float x, float y, float w)
        {
            L0V14UIFactory.AText(root, "PopupTitle", text, x, y, w, 34f, 19f, Color.white, TextAlignmentOptions.Center, true);
        }

        private static void BuildChallenge()
        {
            var root = Begin("L0MwChallengePopup");
            L0V14UIFactory.AImage(root, "Panel", 212f, 148f, 600f, 470f, "mw_challenge_panel");
            WaveTitle(root, "找一找", 212f, 160f, 600f);
            var replay = L0V14UIFactory.AButton(root, "ReplayButton", 252f, 190f, 48f, 48f, L0V14Spec.SBtnSpeechReplay, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(replay.transform, "Icon", 20f, 20f, L0V14Spec.ValaYellowText, "sound");
            var instruction = L0V14UIFactory.AText(root, "InstructionText", "", 318f, 190f, 420f, 30f, 19f, L0V14Spec.Ink, TextAlignmentOptions.Left, true);
            var status = L0V14UIFactory.AText(root, "StatusText", "", 318f, 222f, 420f, 24f, 13f, L0V14Spec.Muted, TextAlignmentOptions.Left);
            var close = CloseButton(root, 744f, 188f);
            var wordArt = L0V14UIFactory.CenteredImage(root, "WordArt", 82f, 68f, Color.white, 0f, 105f);
            wordArt.rectTransform.anchoredPosition = new Vector2(0f, 210f);
            var wordLabel = L0V14UIFactory.CenteredText(root, "WordLabel", "", 240f, 28f, 21f, L0V14Spec.Ink, TextAlignmentOptions.Center, true, 0f, 96f);
            var buttons = new Button[3]; var bgs = new Image[3]; var arts = new Image[3]; var labels = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                buttons[i] = L0V14UIFactory.AButton(root, "ChoiceButton" + i, 252f + i * 176f, 366f, 160f, 190f, L0V14Spec.SCardChoice, null, 0f, Color.white, null);
                bgs[i] = buttons[i].GetComponent<Image>();
                arts[i] = L0V14UIFactory.CenteredImage(buttons[i].transform, "Art", 108f, 104f, Color.white, 0f, 18f);
                labels[i] = L0V14UIFactory.CenteredText(buttons[i].transform, "Label", "", 136f, 30f, 15f, L0V14Spec.Ink, TextAlignmentOptions.Center, true, 0f, -66f);
            }
            var action = L0V14UIFactory.AButton(root, "ActionButton", 422f, 420f, 180f, 78f, L0V14Spec.SBtnPrimary, null, 0f, Color.white, null);
            var actionLabel = L0V14UIFactory.CenteredText(action.transform, "Label", "Do it!", 150f, 34f, 18f, L0V14Spec.ValaYellowText, TextAlignmentOptions.Center, true);
            var v = root.gameObject.AddComponent<L0V14MwChallengePopup>();
            v.group = root.GetComponent<CanvasGroup>(); v.replayButton = replay; v.instructionText = instruction; v.statusText = status;
            v.closeButton = close; v.wordArt = wordArt; v.wordLabel = wordLabel; v.choiceButtons = buttons; v.choiceBackgrounds = bgs;
            v.choiceArts = arts; v.choiceLabels = labels; v.actionButton = action; v.actionLabel = actionLabel;
            Save(root, "L0MwChallengePopup");
        }

        private static void BuildCardFocus()
        {
            var root = Begin("L0MwCardFocusPopup");
            L0V14UIFactory.AImage(root, "Panel", 302f, 118f, 420f, 520f, "mw_card_panel");
            WaveTitle(root, "词卡", 302f, 130f, 420f);
            var card = L0UI.Node(root, "Card", 332f, 150f, 360f, 380f);
            L0V14UIFactory.LSolid(card, "CardBg", 0f, 0f, 360f, 380f, new Color(1f, 0.96f, 0.84f));
            var front = L0UI.Local(card, "FrontRoot", 0f, 0f, 360f, 380f);
            var back = L0UI.Local(card, "BackRoot", 0f, 0f, 360f, 380f);
            var art = L0V14UIFactory.CenteredImage(front, "FrontArt", 220f, 180f, Color.white, 0f, 60f);
            var fw = L0V14UIFactory.CenteredText(front, "FrontWord", "", 300f, 54f, 36f, L0V14Spec.Ink, TextAlignmentOptions.Center, true, 0f, -122f);
            var bw = L0V14UIFactory.CenteredText(back, "BackWord", "", 310f, 48f, 32f, L0V14Spec.Ink, TextAlignmentOptions.Center, true, 0f, 125f);
            var ipa = L0V14UIFactory.CenteredText(back, "IpaText", "", 300f, 30f, 18f, L0V14Spec.Muted, TextAlignmentOptions.Center, false, 0f, 78f);
            var meaning = L0V14UIFactory.CenteredText(back, "MeaningText", "", 300f, 44f, 28f, L0V14Spec.Ink, TextAlignmentOptions.Center, true, 0f, 18f);
            var example = L0V14UIFactory.CenteredText(back, "ExampleText", "", 300f, 80f, 16f, L0V14Spec.Muted, TextAlignmentOptions.Center, false, 0f, -74f);
            var close = CloseButton(root, 674f, 142f);
            var flip = L0V14UIFactory.AButton(root, "FlipButton", 348f, 548f, 96f, 52f, L0V14Spec.SBtnPrimary, null, 0f, Color.white, null);
            var flipLabel = L0V14UIFactory.CenteredText(flip.transform, "Label", "Flip", 86f, 28f, 14f, L0V14Spec.ValaYellowText, TextAlignmentOptions.Center, true);
            var listen = L0V14UIFactory.AButton(root, "ListenButton", 464f, 548f, 96f, 52f, L0V14Spec.SBtnSpeechReplay, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(listen.transform, "Icon", 22f, 22f, L0V14Spec.ValaYellowText, "sound");
            var speak = L0V14UIFactory.AButton(root, "SpeakButton", 580f, 548f, 96f, 52f, L0V14Spec.SBtnSpeechMic, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(speak.transform, "Icon", 22f, 22f, L0V14Spec.Paper, "mic");
            var wave = L0UI.Node(root, "Wave", 498f, 612f, 28f, 20f);
            for (int i = 0; i < 3; i++) L0V14UIFactory.LSolid(wave, "Bar" + i, i * 9f, 0f, 5f, 20f, L0V14Spec.Hex("#fff8d8"));
            wave.gameObject.SetActive(false);
            var v = root.gameObject.AddComponent<L0V14MwCardFocusPopup>();
            v.group = root.GetComponent<CanvasGroup>(); v.card = card; v.frontRoot = front; v.backRoot = back;
            v.frontArt = art; v.frontWord = fw; v.backWord = bw; v.ipaText = ipa; v.meaningText = meaning; v.exampleText = example;
            v.flipButton = flip; v.listenButton = listen; v.speakButton = speak; v.closeButton = close; v.waveRoot = wave; v.flipLabel = flipLabel;
            Save(root, "L0MwCardFocusPopup");
        }

        private static void BuildMilestone()
        {
            var root = Begin("L0MwMilestonePopup");
            L0V14UIFactory.AImage(root, "Panel", 277f, 198f, 470f, 370f, "mw_milestone_panel");
            WaveTitle(root, "收集完成", 277f, 210f, 470f);
            L0V14UIFactory.CenteredFileIcon(root, "PocketIcon", 54f, 54f, L0V14Spec.Gold, "bookshelf", 0f, 126f);
            var stars = new Image[3];
            for (int i = 0; i < 3; i++) stars[i] = L0V14UIFactory.CenteredImage(root, "StarIcon" + i, 42f, 42f, Color.white, (i - 1) * 58f, 58f);
            var title = L0V14UIFactory.CenteredText(root, "TitleText", "", 390f, 40f, 24f, L0V14Spec.Ink, TextAlignmentOptions.Center, true, 0f, -10f);
            var count = L0V14UIFactory.CenteredText(root, "CountText", "", 220f, 34f, 20f, L0V14Spec.Muted, TextAlignmentOptions.Center, false, 0f, -58f);
            var finish = L0V14UIFactory.AButton(root, "FinishButton", 320f, 462f, 176f, 68f, L0V14Spec.SBtnEndingHome, null, 0f, Color.white, null);
            var fl = L0V14UIFactory.CenteredText(finish.transform, "Label", "Back to books", 160f, 30f, 14f, L0V14Spec.ValaYellowText, TextAlignmentOptions.Center, true);
            var cont = L0V14UIFactory.AButton(root, "ContinueButton", 528f, 462f, 176f, 68f, L0V14Spec.SBtnEndingReplay, null, 0f, Color.white, null);
            var cl = L0V14UIFactory.CenteredText(cont.transform, "Label", "Keep exploring", 160f, 30f, 14f, L0V14Spec.ValaCyanText, TextAlignmentOptions.Center, true);
            var v = root.gameObject.AddComponent<L0V14MwMilestonePopup>();
            v.group = root.GetComponent<CanvasGroup>(); v.starIcons = stars; v.titleText = title; v.countText = count;
            v.finishButton = finish; v.continueButton = cont; v.finishLabel = fl; v.continueLabel = cl;
            v.filledStar = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Level 0 Assets/Art/Generated/Parcel/star.png"); v.emptyStar = v.filledStar;
            Save(root, "L0MwMilestonePopup");
        }

        private static void BuildAlbum()
        {
            var root = Begin("L0MwAlbumPopup");
            L0V14UIFactory.AImage(root, "Panel", 132f, 96f, 760f, 570f, "mw_album_panel");
            WaveTitle(root, "Room Cards", 132f, 108f, 760f);
            var title = L0V14UIFactory.AText(root, "TitleText", "Room Cards", 176f, 138f, 300f, 34f, 24f, L0V14Spec.Ink, TextAlignmentOptions.Left, true);
            var count = L0V14UIFactory.AText(root, "CountText", "0 / 24", 656f, 140f, 120f, 30f, 17f, L0V14Spec.Muted, TextAlignmentOptions.Right, true);
            var close = CloseButton(root, 816f, 134f);
            var buttons = new Button[8]; var arts = new Image[8]; var labels = new TMP_Text[8]; var marks = new Image[8];
            for (int i = 0; i < 8; i++)
            {
                int col = i % 4, row = i / 4;
                float x = 176f + col * 174f, y = 196f + row * 198f;
                buttons[i] = L0V14UIFactory.AButton(root, "Slot" + i, x, y, 150f, 172f, L0V14Spec.SCardChoice, null, 0f, Color.white, null);
                arts[i] = L0V14UIFactory.CenteredImage(buttons[i].transform, "Art", 104f, 94f, Color.white, 0f, 18f);
                labels[i] = L0V14UIFactory.CenteredText(buttons[i].transform, "Label", "", 130f, 30f, 13f, L0V14Spec.Ink, TextAlignmentOptions.Center, true, 0f, -58f);
                marks[i] = L0V14UIFactory.CenteredImage(buttons[i].transform, "CollectedMark", 24f, 24f, Color.white, -52f, 55f);
                marks[i].sprite = L0V14UIFactory.Sprite("mw_hotspot_done");
            }
            var prev = L0V14UIFactory.AButton(root, "PrevPageButton", 360f, 604f, 48f, 42f, L0V14Spec.SBtnToolbar, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(prev.transform, "Icon", 18f, 18f, L0V14Spec.ToolbarText, "back");
            var page = L0V14UIFactory.AText(root, "PageText", "1 / 3", 420f, 608f, 180f, 32f, 16f, L0V14Spec.Ink, TextAlignmentOptions.Center, true);
            var next = L0V14UIFactory.AButton(root, "NextPageButton", 612f, 604f, 48f, 42f, L0V14Spec.SBtnToolbar, null, 0f, Color.white, null);
            var ni = L0V14UIFactory.CenteredFileIcon(next.transform, "Icon", 18f, 18f, L0V14Spec.ToolbarText, "back");
            ni.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            var v = root.gameObject.AddComponent<L0V14MwAlbumPopup>();
            v.group = root.GetComponent<CanvasGroup>(); v.titleText = title; v.countText = count; v.closeButton = close;
            v.slotButtons = buttons; v.slotArts = arts; v.slotLabels = labels; v.slotCollectedMarks = marks;
            v.prevPageButton = prev; v.nextPageButton = next; v.pageText = page;
            Save(root, "L0MwAlbumPopup");
        }
    }
}
