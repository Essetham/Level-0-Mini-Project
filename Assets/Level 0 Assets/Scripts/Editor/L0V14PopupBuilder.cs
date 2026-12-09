using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14.EditorTools
{
    /// <summary>Rebuilds the 1.4 popup prefabs.</summary>
    public static class L0V14PopupBuilder
    {
        private const string Dir = "Assets/Level 0 Assets/Prefabs/Story";

        [MenuItem("Tools/Level 0/V14/4. Rebuild Popup Prefabs", false, 203)]
        public static void BuildAll()
        {
            L0V14UIFactory.ResetPadCache();
            BuildSpeech();
            BuildChoice();
            BuildPause();
            BuildEnding();
            BuildGloss();
            BuildReplayContinue();
            BuildLookSpeak();
            BuildReadWord();
            BuildWordPair();
            AssetDatabase.SaveAssets();
            Debug.Log("[L0V14] popup prefabs rebuilt");
        }

        private static RectTransform Begin(string name)
        {
            var rt = L0V14UIFactory.Root(name);
            rt.gameObject.AddComponent<CanvasGroup>();
            return rt;
        }

        private static void Save(RectTransform root, string name)
        {
            PrefabUtility.SaveAsPrefabAsset(root.gameObject, Dir + "/" + name + ".prefab");
            Object.DestroyImmediate(root.gameObject);
        }

        private static void Dim(RectTransform root, float r, float g, float b, float a)
        {
            L0V14UIFactory.Solid(root, "Dim", new Color(r / 255f, g / 255f, b / 255f, a));
        }

        private static void WaveTitle(RectTransform root, string text, float x, float y, float w)
        {
            L0V14UIFactory.AText(root, "PopupTitle", text, x, y, w, 34f, 20f, Color.white, TextAlignmentOptions.Center, true);
        }

        private static void BuildSpeech()
        {
            var root = Begin("L0StorySpeechPopup");
            Dim(root, 36f, 46f, 38f, 0.60f);
            L0V14UIFactory.AImage(root, "Panel", 315f, 206f, 394f, 356f, L0V14Spec.SPanelSpeech);
            WaveTitle(root, "说出来", 315f, 218f, 394f);
            L0V14UIFactory.AImage(root, "InnerCard", 337f, 276f, 350f, 144f, L0V14Spec.SCardSpeechInner);

            var art = L0V14UIFactory.ASolid(root, "Art", 457f, 288f, 110f, 82f, Color.white);
            art.preserveAspect = true;
            var model = L0V14UIFactory.AText(root, "Model", "", 347f, 372f, 330f, 42f, 30f, L0V14Spec.Ink, TextAlignmentOptions.Center, true);
            var goal = L0V14UIFactory.AText(root, "Goal", "跟着读一读", 337f, 426f, 350f, 28f, 15f, L0V14Spec.Hex("#5E5278"), TextAlignmentOptions.Center, true);

            var replay = L0V14UIFactory.AButton(root, "Replay", 442f, 476f, 54f, 54f, L0V14Spec.SBtnSpeechReplay, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(replay.transform, "Icon", 24f, 24f, L0V14Spec.ValaYellowText, "sound");
            var mic = L0V14UIFactory.AButton(root, "Mic", 514f, 469f, 68f, 68f, L0V14Spec.SBtnSpeechMic, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(mic.transform, "Icon", 26f, 26f, L0V14Spec.Paper, "mic");

            var wave = L0V14UIFactory.Node(root, "Wave", 536f, 494f, 24f, 18f);
            var bars = new RectTransform[3];
            for (int i = 0; i < 3; i++)
            {
                var bar = L0V14UIFactory.LSolid(wave, "Bar" + i, i * 8f, 0f, 4f, 18f, L0V14Spec.Hex("#fff8d8"));
                bars[i] = bar.rectTransform;
            }
            wave.gameObject.SetActive(false);

            var view = root.gameObject.AddComponent<L0V14SpeechPopup>();
            view.group = root.GetComponent<CanvasGroup>();
            view.art = art;
            view.modelText = model;
            view.goalText = goal;
            view.replayButton = replay;
            view.micButton = mic;
            view.waveRoot = wave;
            view.waveBars = bars;
            Save(root, "L0StorySpeechPopup");
        }

        private static void BuildChoice()
        {
            var root = Begin("L0StoryChoicePopup");
            Dim(root, 36f, 46f, 38f, 0.62f);
            L0V14UIFactory.AImage(root, "Panel", 277f, 206f, 470f, 380f, L0V14Spec.SPanelChoice);
            WaveTitle(root, "选一选", 277f, 218f, 470f);
            L0V14UIFactory.AImage(root, "HeaderCard", 299f, 282f, 426f, 70f, L0V14Spec.SCardChoiceHeader);

            var replay = L0V14UIFactory.AButton(root, "Replay", 313f, 295f, 44f, 44f, L0V14Spec.SBtnSpeechReplay, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(replay.transform, "Icon", 20f, 20f, L0V14Spec.ValaYellowText, "sound");
            var target = L0V14UIFactory.AText(root, "Target", "", 370f, 288f, 340f, 32f, 24f, L0V14Spec.Ink, TextAlignmentOptions.Left, true);
            var instruction = L0V14UIFactory.AText(root, "Instruction", "", 370f, 321f, 340f, 22f, 13f, L0V14Spec.Muted, TextAlignmentOptions.Left);

            var buttons = new Button[2];
            var bgs = new Image[2];
            var labels = new TMP_Text[2];
            var arts = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var card = L0V14UIFactory.AButton(root, "Card" + i, 299f + i * 221f, 364f, 205f, 178f, L0V14Spec.SCardChoice, null, 0f, Color.white, null);
                buttons[i] = card;
                bgs[i] = card.GetComponent<Image>();
                arts[i] = L0V14UIFactory.CenteredImage(card.transform, "Art", 140f, 140f, Color.white);
                labels[i] = L0V14UIFactory.CenteredText(card.transform, "Label", "", 180f, 26f, 15f, L0V14Spec.WarmInk, TextAlignmentOptions.Center, true, 0f, -72f);
            }

            var view = root.gameObject.AddComponent<L0V14ChoicePopup>();
            view.group = root.GetComponent<CanvasGroup>();
            view.targetText = target;
            view.instructionText = instruction;
            view.replayButton = replay;
            view.cardButtons = buttons;
            view.cardBackgrounds = bgs;
            view.cardLabels = labels;
            view.cardArt = arts;
            Save(root, "L0StoryChoicePopup");
        }

        private static void BuildPause()
        {
            var root = Begin("L0StoryPausePopup");
            Dim(root, 40f, 57f, 43f, 0.56f);

            var resume = L0V14UIFactory.AButton(root, "Resume", 466f, 338f, 92f, 92f, L0V14Spec.SBtnResume, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(resume.transform, "Icon", 38f, 38f, L0V14Spec.ValaYellowText, "play_outline", 2f, 0f);

            var music = L0V14UIFactory.AButton(root, "Music", 392f, 706f, 92f, 40f, L0V14Spec.SBtnPillMusic, "音乐：开", 12f, L0V14Spec.ToolbarText, null);
            var musicLabel = music.transform.Find("Label")?.GetComponent<TMP_Text>();

            L0V14UIFactory.AImage(root, "ZoomBar", 494f, 706f, 136f, 40f, L0V14Spec.SBtnPillZoom);
            var zoomOut = L0V14UIFactory.ATextButton(root, "ZoomOut", 494f, 706f, 40f, 40f, "-", 16f, L0V14Spec.ToolbarText, null);
            var zoomReset = L0V14UIFactory.ATextButton(root, "ZoomReset", 534f, 706f, 56f, 40f, "100%", 12f, L0V14Spec.ToolbarText, null);
            var zoomIn = L0V14UIFactory.ATextButton(root, "ZoomIn", 590f, 706f, 40f, 40f, "+", 16f, L0V14Spec.ToolbarText, null);
            var zoomLabel = zoomReset.transform.Find("Label")?.GetComponent<TMP_Text>();

            var view = root.gameObject.AddComponent<L0V14PausePopup>();
            view.group = root.GetComponent<CanvasGroup>();
            view.resumeButton = resume;
            view.musicButton = music;
            view.musicLabel = musicLabel;
            view.zoomOutButton = zoomOut;
            view.zoomResetButton = zoomReset;
            view.zoomInButton = zoomIn;
            view.zoomLabel = zoomLabel;
            Save(root, "L0StoryPausePopup");
        }

        private static void BuildEnding()
        {
            var root = Begin("L0StoryEndingPopup");
            Dim(root, 44f, 56f, 44f, 0.55f);
            L0V14UIFactory.AImage(root, "Card", 307f, 221f, 410f, 326f, L0V14Spec.SPanelEnding);
            WaveTitle(root, "太棒啦！", 307f, 233f, 410f);

            var artFrame = L0V14UIFactory.AImage(root, "ArtFrame", 439f, 241f, 146f, 100f, L0V14Spec.SCardEndingArt);
            artFrame.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 3f);
            var art = L0V14UIFactory.CenteredImage(artFrame.transform, "Art", 116f, 78f, Color.white);

            var title = L0V14UIFactory.AText(root, "Title", "", 327f, 353f, 370f, 44f, 28f, L0V14Spec.Hex("#35473b"), TextAlignmentOptions.Center, true);
            L0V14UIFactory.FileIcon(root, "Star", 479f, 402f, 22f, 22f, L0V14Spec.Hex("#e8a832"), "star_filled");
            var reward = L0V14UIFactory.AText(root, "Reward", "+1", 506f, 401f, 50f, 24f, 15f, L0V14Spec.Hex("#5c653f"), TextAlignmentOptions.Left, true);

            var home = L0V14UIFactory.AButton(root, "Home", 333f, 444f, 176f, 76f, L0V14Spec.SBtnEndingHome, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(home.transform, "Icon", 24f, 24f, L0V14Spec.ValaYellowText, "bookshelf", 0f, 13f);
            var homeLabel = L0V14UIFactory.CenteredText(home.transform, "Label", "返回书架", 160f, 24f, 14f, L0V14Spec.ValaYellowText, TextAlignmentOptions.Center, true, 0f, -15f);
            var replay = L0V14UIFactory.AButton(root, "Replay", 521f, 444f, 168f, 76f, L0V14Spec.SBtnEndingReplay, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(replay.transform, "Icon", 24f, 24f, L0V14Spec.ValaCyanText, "replay_loop", 0f, 13f);
            var replayLabel = L0V14UIFactory.CenteredText(replay.transform, "Label", "再玩一次", 156f, 24f, 14f, L0V14Spec.ValaCyanText, TextAlignmentOptions.Center, true, 0f, -15f);

            var view = root.gameObject.AddComponent<L0V14EndingPopup>();
            view.group = root.GetComponent<CanvasGroup>();
            view.art = art;
            view.titleText = title;
            view.rewardText = reward;
            view.homeButton = home;
            view.replayButton = replay;
            view.homeLabel = homeLabel;
            view.replayLabel = replayLabel;
            Save(root, "L0StoryEndingPopup");
        }

        private static void BuildReplayContinue()
        {
            var root = Begin("L0StoryReplayContinuePopup");

            var replay = L0V14UIFactory.AButton(root, "Replay", 432f, 558f, 160f, 52f, L0V14Spec.SBtnSecondary, null, 0f, Color.white, null);
            L0V14UIFactory.CenteredFileIcon(replay.transform, "Icon", 20f, 20f, L0V14Spec.ValaCyanText, "replay_loop", -40f, 0f);
            var replayLabel = L0V14UIFactory.CenteredText(replay.transform, "Label", "重听", 112f, 34f, 15f, L0V14Spec.ValaCyanText, TextAlignmentOptions.Center, true, 10f, 0f);

            var continueButton = L0V14UIFactory.AButton(root, "Continue", 834f, 698f, 166f, 56f, L0V14Spec.SBtnPrimary, null, 0f, Color.white, null);
            var continueLabel = L0V14UIFactory.CenteredText(continueButton.transform, "Label", "继续 ›", 142f, 36f, 16f, L0V14Spec.ValaYellowText, TextAlignmentOptions.Center, true);

            var turnLayer = L0V14UIFactory.Solid(root, "PageTurnLayer", new Color(0f, 0f, 0f, 0f), true);
            var turnGroup = turnLayer.gameObject.AddComponent<CanvasGroup>();
            var sheet = L0V14UIFactory.ASolid(turnLayer.transform, "PageSheet", 0f, 0f, 1024f, 768f, L0V14Spec.Paper);
            L0V14UIFactory.LSolid(sheet.transform, "EdgeLeft", 0f, 0f, 3f, 768f, L0V14Spec.Edge);
            L0V14UIFactory.LSolid(sheet.transform, "EdgeRight", 1021f, 0f, 3f, 768f, L0V14Spec.Gold);
            var shadow = L0V14UIFactory.ASolid(turnLayer.transform, "FoldShadow", 491f, 0f, 42f, 768f, new Color(0.34f, 0.22f, 0.12f, 0.38f));
            turnLayer.gameObject.SetActive(false);

            var view = root.gameObject.AddComponent<L0V14ReplayContinuePopup>();
            view.group = root.GetComponent<CanvasGroup>();
            view.replayButton = replay;
            view.replayLabel = replayLabel;
            view.continueButton = continueButton;
            view.continueLabel = continueLabel;
            view.pageTurnLayer = turnLayer.rectTransform;
            view.pageSheet = sheet.rectTransform;
            view.foldShadow = shadow.rectTransform;
            view.pageTurnGroup = turnGroup;
            Save(root, "L0StoryReplayContinuePopup");
        }

        private static Button CloseRed(RectTransform root,float x,float y){var b=L0V14UIFactory.AButton(root,"Close",x,y,40,40,L0V14Spec.SBtnCloseRed,null,0,Color.white,null);L0V14UIFactory.CenteredFileIcon(b.transform,"Icon",16,16,L0V14Spec.ValaCloseIcon,"close");b.transform.localScale=new Vector3(0.6f,0.6f,1f);return b;}
        private static RectTransform[] MakeWave(Transform p,float x,float y){var w=L0V14UIFactory.Node(p,"Wave",x,y,24,18);var a=new RectTransform[3];for(int i=0;i<3;i++)a[i]=L0V14UIFactory.LSolid(w,"Bar"+i,i*8,0,4,18,L0V14Spec.Hex("#fff8d8")).rectTransform;w.gameObject.SetActive(false);return a;}
        private static void BuildLookSpeak(){
        var root=Begin("L0StoryLookSpeakPopup");Dim(root,36,46,38,.58f);L0V14UIFactory.AImage(root,"Panel",267,176,490,410,L0V14Spec.SPanelInteractWide);WaveTitle(root,"看图说词",267,188,490);
        L0V14UIFactory.AImage(root,"InnerCard",297,244,430,196,L0V14Spec.SCardSpeechInner);var art=L0V14UIFactory.ASolid(root,"Art",397,262,230,150,Color.white);art.preserveAspect=true;var frame=L0V14UIFactory.ASolid(root,"FocusFrame",389,254,246,166,new Color(1,.85f,.25f,.35f));frame.gameObject.SetActive(false);
        var reveal=L0V14UIFactory.Node(root,"WordReveal",402,420,220,40);reveal.gameObject.SetActive(false);var word=L0V14UIFactory.CenteredText(reveal,"Word","",220,40,30,L0V14Spec.ValaPurple,TextAlignmentOptions.Center,true);
        var prompt=L0V14UIFactory.AText(root,"Prompt","What is it?",322,444,380,28,17,L0V14Spec.WarmInk,TextAlignmentOptions.Center,true);var feedback=L0V14UIFactory.AText(root,"Feedback","",322,474,380,26,13,L0V14Spec.Muted,TextAlignmentOptions.Center);
        var help=L0V14UIFactory.AButton(root,"Help",307,506,120,48,L0V14Spec.SBtnSecondary,null,0,Color.white,null);L0V14UIFactory.CenteredText(help.transform,"Label","帮我一下",110,28,14,L0V14Spec.ValaCyanText,TextAlignmentOptions.Center,true);
        var replay=L0V14UIFactory.AButton(root,"Replay",448,503,54,54,L0V14Spec.SBtnSpeechReplay,null,0,Color.white,null);replay.gameObject.SetActive(false);L0V14UIFactory.CenteredFileIcon(replay.transform,"Icon",22,22,L0V14Spec.ValaYellowText,"sound");
        var mic=L0V14UIFactory.AButton(root,"Mic",548,493,68,68,L0V14Spec.SBtnSpeechMic,null,0,Color.white,null);L0V14UIFactory.CenteredFileIcon(mic.transform,"Icon",26,26,Color.white,"mic");var wave=L0V14UIFactory.Node(root,"Wave",570,520,24,18);var bars=new RectTransform[3];for(int i=0;i<3;i++)bars[i]=L0V14UIFactory.LSolid(wave,"Bar"+i,i*8,0,4,18,L0V14Spec.Hex("#fff8d8")).rectTransform;wave.gameObject.SetActive(false);var close=CloseRed(root,704,194);
        var v=root.gameObject.AddComponent<L0V14LookSpeakPopup>();v.group=root.GetComponent<CanvasGroup>();v.art=art;v.focusFrame=frame;v.wordRevealRoot=reveal.gameObject;v.wordText=word;v.promptText=prompt;v.feedbackText=feedback;v.helpButton=help;v.micButton=mic;v.replayButton=replay;v.closeButton=close;v.waveRoot=wave;v.waveBars=bars;Save(root,"L0StoryLookSpeakPopup");}
        private static void BuildReadWord(){
        var root=Begin("L0StoryReadWordPopup");Dim(root,36,46,38,.58f);L0V14UIFactory.AImage(root,"Panel",267,176,490,410,L0V14Spec.SPanelInteractWide);WaveTitle(root,"看词认读",267,188,490);var close=CloseRed(root,704,194);
        var read=L0V14UIFactory.Node(root,"ReadPhase",0,0,1024,768);var word=L0V14UIFactory.AText(read,"Word","",347,270,330,70,48,L0V14Spec.ValaPurple,TextAlignmentOptions.Center,true);var prompt=L0V14UIFactory.AText(read,"Prompt","Read the word",322,350,380,30,17,L0V14Spec.WarmInk,TextAlignmentOptions.Center,true);
        var help=L0V14UIFactory.AButton(read,"Help",327,488,120,48,L0V14Spec.SBtnSecondary,null,0,Color.white,null);L0V14UIFactory.CenteredText(help.transform,"Label","帮我一下",110,28,14,L0V14Spec.ValaCyanText,TextAlignmentOptions.Center,true);
        var replay=L0V14UIFactory.AButton(read,"Replay",466,485,54,54,L0V14Spec.SBtnSpeechReplay,null,0,Color.white,null);replay.gameObject.SetActive(false);L0V14UIFactory.CenteredFileIcon(replay.transform,"Icon",22,22,L0V14Spec.ValaYellowText,"sound");
        var mic=L0V14UIFactory.AButton(read,"Mic",556,478,68,68,L0V14Spec.SBtnSpeechMic,null,0,Color.white,null);L0V14UIFactory.CenteredFileIcon(mic.transform,"Icon",26,26,Color.white,"mic");var wave=L0V14UIFactory.Node(read,"Wave",578,505,24,18);var bars=new RectTransform[3];for(int i=0;i<3;i++)bars[i]=L0V14UIFactory.LSolid(wave,"Bar"+i,i*8,0,4,18,L0V14Spec.Hex("#fff8d8")).rectTransform;wave.gameObject.SetActive(false);
        var meaning=L0V14UIFactory.Node(root,"MeaningPhase",0,0,1024,768);meaning.gameObject.SetActive(false);var feedback=L0V14UIFactory.AText(meaning,"Feedback","Which picture means it?",322,250,380,34,18,L0V14Spec.WarmInk,TextAlignmentOptions.Center,true);
        var btns=new Button[2];var bgs=new Image[2];var arts=new Image[2];var labels=new TMP_Text[2];for(int i=0;i<2;i++){btns[i]=L0V14UIFactory.AButton(meaning,"Choice"+i,322+i*205,305,180,190,L0V14Spec.SCardChoice,null,0,Color.white,null);bgs[i]=btns[i].GetComponent<Image>();arts[i]=L0V14UIFactory.CenteredImage(btns[i].transform,"Art",120,112,Color.white,0,16);labels[i]=L0V14UIFactory.CenteredText(btns[i].transform,"Label","",150,28,15,L0V14Spec.WarmInk,TextAlignmentOptions.Center,true,0,-64);}
        var v=root.gameObject.AddComponent<L0V14ReadWordPopup>();v.group=root.GetComponent<CanvasGroup>();v.wordText=word;v.promptText=prompt;v.feedbackText=feedback;v.closeButton=close;v.helpButton=help;v.readPhaseRoot=read.gameObject;v.micButton=mic;v.replayButton=replay;v.waveRoot=wave;v.waveBars=bars;v.meaningPhaseRoot=meaning.gameObject;v.choiceButtons=btns;v.choiceBackgrounds=bgs;v.choiceArts=arts;v.choiceLabels=labels;Save(root,"L0StoryReadWordPopup");}
        private static void BuildWordPair(){
        var root=Begin("L0StoryWordPairPopup");Dim(root,36,46,38,.58f);L0V14UIFactory.AImage(root,"Panel",242,168,540,430,L0V14Spec.SPanelWordPair);WaveTitle(root,"图词配对",242,180,540);var close=CloseRed(root,728,188);
        var prompt=L0V14UIFactory.AText(root,"Prompt","Match words and pictures",292,236,440,30,18,L0V14Spec.WarmInk,TextAlignmentOptions.Center,true);var feedback=L0V14UIFactory.AText(root,"Feedback","",292,268,440,24,13,L0V14Spec.Muted,TextAlignmentOptions.Center);
        var pb=new Button[2];var pbg=new Image[2];var pa=new Image[2];var wb=new Button[2];var wbg=new Image[2];var wl=new TMP_Text[2];var rb=new Button[2];var rl=new TMP_Text[2];
        for(int i=0;i<2;i++){pb[i]=L0V14UIFactory.AButton(root,"Picture"+i,292,310+i*112,210,104,L0V14Spec.SCardPairItem,null,0,Color.white,null);pbg[i]=pb[i].GetComponent<Image>();pa[i]=L0V14UIFactory.CenteredImage(pb[i].transform,"Art",138,82,Color.white);
        wb[i]=L0V14UIFactory.AButton(root,"Word"+i,526,310+i*112+(i==0?24:-24),210,104,L0V14Spec.SCardPairItem,null,0,Color.white,null);wbg[i]=wb[i].GetComponent<Image>();wl[i]=L0V14UIFactory.CenteredText(wb[i].transform,"Label","",176,54,26,L0V14Spec.WarmInk,TextAlignmentOptions.Center,true);
        rb[i]=L0V14UIFactory.AButton(root,"Review"+i,344+i*170,522,150,42,L0V14Spec.SBtnSpeechReplay,null,0,Color.white,null);rb[i].gameObject.SetActive(false);rl[i]=L0V14UIFactory.CenteredText(rb[i].transform,"Label","",140,32,14,L0V14Spec.ValaYellowText,TextAlignmentOptions.Center,true);}
        var help=L0V14UIFactory.AButton(root,"Help",292,520,120,44,L0V14Spec.SBtnSecondary,null,0,Color.white,null);L0V14UIFactory.CenteredText(help.transform,"Label","帮我一下",110,28,14,L0V14Spec.ValaCyanText,TextAlignmentOptions.Center,true);
        var cont=L0V14UIFactory.AButton(root,"Continue",594,514,150,52,L0V14Spec.SBtnPrimary,null,0,Color.white,null);cont.gameObject.SetActive(false);L0V14UIFactory.CenteredText(cont.transform,"Label","继续故事",130,32,15,L0V14Spec.ValaYellowText,TextAlignmentOptions.Center,true);
        var v=root.gameObject.AddComponent<L0V14WordPairPopup>();v.group=root.GetComponent<CanvasGroup>();v.promptText=prompt;v.feedbackText=feedback;v.closeButton=close;v.helpButton=help;v.continueButton=cont;v.pictureButtons=pb;v.pictureBackgrounds=pbg;v.pictureArts=pa;v.wordButtons=wb;v.wordBackgrounds=wbg;v.wordLabels=wl;v.reviewButtons=rb;v.reviewLabels=rl;Save(root,"L0StoryWordPairPopup");}

        private static void BuildGloss()
        {
            var root = Begin("L0StoryGlossPopup");
            Dim(root, 42f, 52f, 43f, 0.52f);
            L0V14UIFactory.AImage(root, "Card", 337f, 134f, 350f, 500f, L0V14Spec.SPanelGloss);
            WaveTitle(root, "词卡释义", 337f, 146f, 350f);

            var close = CloseRed(root, 644f, 150f);
            var picture = L0V14UIFactory.ASolid(root, "Picture", 422f, 178f, 180f, 140f, Color.white);
            picture.preserveAspect = true;
            var word = L0V14UIFactory.AText(root, "Word", "", 357f, 328f, 310f, 56f, 48f, L0V14Spec.Purple, TextAlignmentOptions.Center, true);
            var meaning = L0V14UIFactory.AText(root, "Meaning", "", 357f, 388f, 310f, 26f, 16f, L0V14Spec.Hex("#838a7a"), TextAlignmentOptions.Center);
            var copy = L0V14UIFactory.AText(root, "Copy", "", 367f, 422f, 290f, 44f, 13f, L0V14Spec.Ink, TextAlignmentOptions.Center, false, true);
            var listen = L0V14UIFactory.ATextButton(root, "Listen", 422f, 474f, 180f, 26f, "再听一次", 12f, L0V14Spec.ValaPurple, null);
            var back = L0V14UIFactory.AButton(root, "Back", 369f, 510f, 286f, 48f, L0V14Spec.SBtnGreenGo, null, 0f, Color.white, null);
            var backLabel = L0V14UIFactory.CenteredText(back.transform, "Label", "回到故事", 230f, 32f, 15f, L0V14Spec.ValaGreenText, TextAlignmentOptions.Left, true, -8f, 0f);
            L0V14UIFactory.CenteredFileIcon(back.transform, "Arrow", 14f, 14f, L0V14Spec.ValaGreenText, "arrow_ne", 116f, 0f);
            var home = L0V14UIFactory.ATextButton(root, "Home", 437f, 574f, 150f, 26f, "<u>返回书架</u>", 11f, L0V14Spec.Hex("#8c9180"), null);

            var view = root.gameObject.AddComponent<L0V14GlossPopup>();
            view.group = root.GetComponent<CanvasGroup>();
            view.closeButton = close;
            view.picture = picture;
            view.wordText = word;
            view.meaningText = meaning;
            view.copyText = copy;
            view.listenButton = listen;
            view.listenLabel = listen.transform.Find("Label")?.GetComponent<TMP_Text>();
            view.backButton = back;
            view.backLabel = backLabel;
            view.homeButton = home;
            view.homeLabel = home.transform.Find("Label")?.GetComponent<TMP_Text>();
            Save(root, "L0StoryGlossPopup");
        }
    }
}
