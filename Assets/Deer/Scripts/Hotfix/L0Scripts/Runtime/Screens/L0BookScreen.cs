using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0BookScreen : L0ScreenBase
    {
        public override L0Screen Id => L0Screen.Book;

        private static readonly string[] ZhStoryTitles = { "Luna，起床啦！", "Luna，一起来玩吧！", "晚安，Luna！" };
        private static readonly string[] ZhGameTitles = { "听音找朋友", "玩具搬家", "甜点店", "魔术动作" };

        private L0DemoContext _ctx;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _stars;
        private TextMeshProUGUI _maxStars;
        private TextMeshProUGUI _pouchCount;
        private TextMeshProUGUI _cardsCount;
        private TextMeshProUGUI _storiesLabel;
        private TextMeshProUGUI _playLabel;
        private TextMeshProUGUI _bonusLabel;
        private L0StoryTile[] _stories = new L0StoryTile[3];
        private L0GameTile[] _games = new L0GameTile[4];
        private RectTransform _mini;
        private RectTransform _theater;
        private RawImage _miniArt;
        private RawImage _theaterArt;
        private TextMeshProUGUI _miniTitle;
        private TextMeshProUGUI _theaterTitle;
        private Image _miniLock;
        private Image _miniRewards;
        private TextMeshProUGUI _miniLockText;
        private Image _theaterLock;
        private TextMeshProUGUI _theaterLockText;
        private Graphic[] _miniStars = new Graphic[3];
        private Image _miniGo;
        private Image _theaterGo;
        private readonly List<Button> _pagerButtons = new List<Button>();
        private readonly List<Image> _pagerBars = new List<Image>();
        private RectTransform _pagerRoot;
        private TextMeshProUGUI _pagerLabel;
        private TextMeshProUGUI _knowledgeLabel;
        private RectTransform _langThumb;
        private TextMeshProUGUI _langZhLabel;
        private TextMeshProUGUI _langEnLabel;
        private RectTransform _langHintRoot;
        private TextMeshProUGUI _langHintText;
        private Tween _langHintTween;
        private Tween _langThumbTween;
        private bool _animatingLangToggle;

        public override void Build(L0DemoContext ctx)
        {
            _ctx = ctx;
            var root = (RectTransform)transform;

            L0UI.FullImg(root, "Paper", L0Colors.Hex("#faf9ee"));

            var back = L0UI.Btn(root, "Back", 29.7f, 24.6f, 47.1f, 47.1f, new Color(1f, 1f, 1f, 0.001f), 24, null, () => _ctx.Router.Show(L0Screen.Library));
            L0UI.LSvg(back.transform, "Icon", 12.55f, 12.55f, 22f, 22f, L0Colors.Hex("#36594a"), "ui.icon.back", false, true);

            var lang = L0UI.Node(root, "Language", 82.4f, 26.1f, 143.4f, 44f);
            L0UI.MakeImage(L0UI.Local(lang, "Track", -4f, 0f, 151.4f, 44f), Color.white, "png.outer.lang_track", true);
            _langThumb = L0UI.MakeImage(L0UI.Local(lang, "Thumb", 2f, 5f, 69.7f, 34f), Color.white, "png.outer.lang_thumb", true).rectTransform;
            var zhBtn = L0UI.LBtn(lang, "Zh", 0f, 0f, 71.7f, 44f, new Color(1f, 1f, 1f, 0.001f), 14, null, () => SwitchLanguage("zh"));
            _langZhLabel = L0UI.LTxt(zhBtn.transform, "Label", "双语", 0f, 0f, 71.7f, 44f, 12.3f, L0Colors.Hex("#2e5141"), TextAlignmentOptions.Center, true, false);
            var enBtn = L0UI.LBtn(lang, "En", 71.7f, 0f, 71.7f, 44f, new Color(1f, 1f, 1f, 0.001f), 14, null, () => SwitchLanguage("en"));
            _langEnLabel = L0UI.LTxt(enBtn.transform, "Label", "ABC", 0f, 0f, 71.7f, 44f, 12.3f, L0Colors.Hex("#54674f"), TextAlignmentOptions.Center, true, false);

            _langHintRoot = L0UI.Node(root, "LanguageHint", 232f, 28f, 250f, 37f);
            L0UI.LFullImg(_langHintRoot, "Border", L0Colors.Hex("#d7decb"), "ui.rounded.12");
            L0UI.LImg(_langHintRoot, "Bg", 1f, 1f, 248f, 35f, L0Colors.Hex("#fffdf3"), "ui.rounded.12", true);
            _langHintText = L0UI.LTxt(_langHintRoot, "Text", "中文引导用户探索，英文承担教学主体", 10f, 0f, 230f, 37f, 12f, L0Colors.Hex("#365441"), TextAlignmentOptions.Left, true, false);
            _langHintText.enableAutoSizing = true;
            _langHintText.fontSizeMin = 9f * L0UI.Scale;
            _langHintText.fontSizeMax = 12f * L0UI.Scale;
            _langHintRoot.gameObject.SetActive(false);

            L0UI.Svg(root, "StarIcon", 467f, 32f, 30f, 30f, L0Colors.Hex("#dfb53b"), "ui.icon.star_filled", false, true);
            _stars = L0UI.Txt(root, "Stars", "0", 503.2f, 30f, 34f, 34f, 28.7f, L0Colors.Hex("#36594a"), TextAlignmentOptions.Left, true);
            _maxStars = L0UI.Txt(root, "Max", "/ 10", 527.7f, 39f, 44f, 22f, 16.4f, L0Colors.Hex("#9aab8d"), TextAlignmentOptions.Left, false);

            var starBtn = L0UI.Btn(root, "StarPouch", 810.5f, 21.5f, 86.1f, 53.2f, new Color(1f, 1f, 1f, 0.001f), 16, null, () =>
            {
                var star = Find<L0StarLibraryScreen>();
                if (star != null)
                {
                    _ctx.Router.Show(L0Screen.StarLibrary);
                    star.OpenWithPouch();
                }
            });
            L0UI.LImg(starBtn.transform, "Icon", 9.2f, 5.1f, 38.9f, 43f, Color.white, "ui.pouch.stars", false, true);
            _pouchCount = L0UI.LTxt(starBtn.transform, "Count", "0", 54.8f, 12.3f, 48f, 28.7f, 28.7f, L0Colors.Hex("#55724f"), TextAlignmentOptions.Left, true);
            _pouchCount.enableWordWrapping = false;

            var cardBtn = L0UI.Btn(root, "Cards", 915.1f, 21.5f, 79.2f, 53.2f, new Color(1f, 1f, 1f, 0.001f), 16, null, () =>
            {
                _ctx.Router.Show(L0Screen.Album);
            });
            L0UI.LImg(cardBtn.transform, "Icon", 9.2f, 5.1f, 37.4f, 43f, Color.white, "ui.card.stack", false, true);
            _cardsCount = L0UI.LTxt(cardBtn.transform, "Count", "0", 53.2f, 12.3f, 48f, 28.7f, 28.7f, L0Colors.Hex("#55724f"), TextAlignmentOptions.Left, true);
            _cardsCount.enableWordWrapping = false;

            var knowledge = L0UI.Btn(root, "Knowledge", 453.9f, 82.7f, 116.2f, 44f, new Color(1f, 1f, 1f, 0.001f), 16, null, () => _ctx.Say(_ctx.Text("Unit Vocabulary coming soon", "单元知识将在后续接入")));
            L0UI.LSvg(knowledge.transform, "Icon", 18f, 13f, 18f, 18f, L0Colors.Hex("#5e735e"), "ui.icon.book", false, true);
            _knowledgeLabel = L0UI.LTxt(knowledge.transform, "Label", "单元知识", 42f, 10f, 74f, 24f, 12.3f, L0Colors.Hex("#5e735e"), TextAlignmentOptions.Left, false, false);
            _knowledgeLabel.enableAutoSizing = true;
            _knowledgeLabel.fontSizeMin = 8f * L0UI.Scale;
            _knowledgeLabel.fontSizeMax = 12.3f * L0UI.Scale;
            _knowledgeLabel.overflowMode = TextOverflowModes.Ellipsis;

            _title = L0UI.Txt(root, "Title", "Luna’s Warm Cocoon", 61.4f, 89.1f, 380.2f, 34f, 28.2f, L0Colors.Hex("#35594e"), TextAlignmentOptions.Left, true, false);

            L0UI.Svg(root, "StoriesIcon", 61.4f, 134.5f, 17f, 17f, L0Colors.Hex("#35594e"), "ui.icon.book", false, true);
            _storiesLabel = L0UI.Txt(root, "StoriesLabel", "故事绘本", 85.0f, 133.5f, 160f, 20f, 14.3f, L0Colors.Hex("#35594e"), TextAlignmentOptions.Left, true, false);

            for (int i = 0; i < 3; i++)
                _stories[i] = L0StoryTile.Create(root, 61.4f + i * 305.0f, 158.7f, 291.2f, 178.1f, ctx);

            L0UI.Svg(root, "PlayIcon", 61.4f, 349.8f, 17f, 17f, L0Colors.Hex("#5f7967"), "ui.icon.play_outline", false, true);
            _playLabel = L0UI.Txt(root, "PlayLabel", "游乐园", 85.0f, 348.8f, 160f, 20f, 14.3f, L0Colors.Hex("#35594e"), TextAlignmentOptions.Left, true, false);

            for (int i = 0; i < 4; i++)
                _games[i] = L0GameTile.Create(root, 61.4f + i * 228.75f, 374.0f, 214.9f, 156.5f, ctx);

            L0UI.Svg(root, "BonusIcon", 61.4f, 543.5f, 17f, 17f, L0Colors.Hex("#35594e"), "ui.icon.star", false, true);
            _bonusLabel = L0UI.Txt(root, "BonusLabel", "小惊喜", 85.0f, 542.5f, 160f, 20f, 14.3f, L0Colors.Hex("#35594e"), TextAlignmentOptions.Left, true, false);

            BuildMiniWorld(root);
            BuildTheater(root);

            var next = L0UI.Btn(root, "NextUnit", 970f, 360f, 40f, 56f, new Color(1f, 1f, 1f, 0.001f), 8, null, () =>
            {
                int count = Mathf.Max(1, L0Data.VisibleUnitCount(_ctx.State, _ctx.Config));
                SelectPagerUnit((_ctx.State.selectedUnitIndex + 1) % count);
            });
            L0UI.LSvg(next.transform, "Icon", 11f, 19f, 18f, 18f, L0Colors.Hex("#36594a"), "ui.icon.arrow_right", false, true);

            BuildFooter(root);
        }

        private void BuildMiniWorld(RectTransform root)
        {
            _mini = L0UI.Node(root, "MiniWorld", 61.4f, 567.7f, 443.7f, 134.8f);
            var bg = L0UI.MakeImage(L0UI.Local(_mini, "Bg", -12f, -12f, 443.7f + 24f, 134.8f + 24f), Color.white, "png.outer.card_frame", true);
            var maskRoot = L0UI.Local(_mini, "Mask", 2f, 2f, 439.7f, 130.8f);
            L0UI.MakeImage(maskRoot, Color.white, "ui.rounded.16", true);
            var mask = maskRoot.gameObject.GetOrAdd<Mask>();
            mask.showMaskGraphic = false;
            var artArea = L0UI.Local(maskRoot, "ArtArea", 108f, 0f, 224f, 130.8f);
            var artRt = L0UI.LocalFull(artArea, "Art");
            _miniArt = artRt.gameObject.GetOrAdd<RawImage>();
            artRt.gameObject.GetOrAdd<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            _miniArt.raycastTarget = false;

            _miniTitle = L0UI.LTxt(_mini, "Title", "Mini World", 12.3f, 106.0f, 378f, 18f, 14.3f, L0Colors.Hex("#35594e"), TextAlignmentOptions.Left, true, false);

            var rewards = L0UI.LImg(_mini, "Rewards", 443.7f - 128f, 9f, 118f, 34f, new Color(1f, 0.976f, 0.914f, 0.79f), "ui.rounded.18", true);
            _miniRewards = rewards;
            for (int i = 0; i < 3; i++)
                _miniStars[i] = L0UI.LSvg(rewards.transform, "Star" + i, 8f + i * 34f, 5f, 24f, 24f, L0Colors.Hex("#b59b60"), "ui.icon.star", false, true);

            _miniGo = L0UI.LImg(_mini, "Go", 443.7f - 46f, 134.8f - 46f, 38f, 38f, L0Colors.Hex("#7a956a"), "ui.rounded.48", true);
            L0UI.LSvg(_miniGo.transform, "Icon", 7f, 7f, 24f, 24f, L0Colors.Paper, "ui.icon.arrow_right", false, true);

            _miniLock = L0UI.MakeImage(L0UI.Local(_mini, "LockBg", 443.7f - 77f, 7f, 69f, 30f), Color.white, "png.outer.lock_pill", true);
            L0UI.LSvg(_miniLock.transform, "Lock", 8f, 8f, 14f, 14f, L0Colors.Hex("#879b74"), "ui.icon.lock", false, true);
            L0UI.LSvg(_miniLock.transform, "Star", 24f, 7.5f, 14.8f, 14.8f, L0Colors.Hex("#dfb53b"), "ui.icon.star_filled", false, true);
            _miniLockText = L0UI.LTxt(_miniLock.transform, "Count", "5", 42f, 0f, 24f, 30f, 13.3f, L0Colors.Hex("#879b74"), TextAlignmentOptions.Left, true);

            var btn = _mini.gameObject.GetOrAdd<UIButtonSuper>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => OpenV14Scene("Assets/Level0Assets/Scenes/V14/L0MiniWorld.unity", "L0MiniWorld"));
            _mini.gameObject.GetOrAdd<L0ButtonFeel>();
        }

        private void BuildTheater(RectTransform root)
        {
            _theater = L0UI.Node(root, "Theater", 518.9f, 567.7f, 443.7f, 134.8f);
            var bg = L0UI.MakeImage(L0UI.Local(_theater, "Bg", -12f, -12f, 443.7f + 24f, 134.8f + 24f), Color.white, "png.outer.card_frame", true);
            var maskRoot = L0UI.Local(_theater, "Mask", 2f, 2f, 439.7f, 130.8f);
            L0UI.MakeImage(maskRoot, Color.white, "ui.rounded.16", true);
            var mask = maskRoot.gameObject.GetOrAdd<Mask>();
            mask.showMaskGraphic = false;
            var artArea = L0UI.Local(maskRoot, "ArtArea", 108f, 0f, 224f, 130.8f);
            var artRt = L0UI.LocalFull(artArea, "Art");
            _theaterArt = artRt.gameObject.GetOrAdd<RawImage>();
            artRt.gameObject.GetOrAdd<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            _theaterArt.raycastTarget = false;

            _theaterTitle = L0UI.LTxt(_theater, "Title", "Small Theater", 12.3f, 106.0f, 378f, 18f, 14.3f, L0Colors.Hex("#35594e"), TextAlignmentOptions.Left, true, false);
            _theaterGo = L0UI.LImg(_theater, "Go", 443.7f - 46f, 134.8f - 46f, 38f, 38f, L0Colors.Hex("#7a956a"), "ui.rounded.48", true);
            L0UI.LSvg(_theaterGo.transform, "Icon", 7f, 7f, 24f, 24f, L0Colors.Paper, "ui.icon.play", false, true);

            _theaterLock = L0UI.MakeImage(L0UI.Local(_theater, "LockBg", 443.7f - 77f, 7f, 69f, 30f), Color.white, "png.outer.lock_pill", true);
            L0UI.LSvg(_theaterLock.transform, "Lock", 8f, 8f, 14f, 14f, L0Colors.Hex("#879b74"), "ui.icon.lock", false, true);
            L0UI.LSvg(_theaterLock.transform, "Star", 24f, 7.5f, 14.8f, 14.8f, L0Colors.Hex("#dfb53b"), "ui.icon.star_filled", false, true);
            _theaterLockText = L0UI.LTxt(_theaterLock.transform, "Count", "7", 42f, 0f, 24f, 30f, 13.3f, L0Colors.Hex("#879b74"), TextAlignmentOptions.Left, true);

            var btn = _theater.gameObject.GetOrAdd<UIButtonSuper>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => OpenV14Scene("Assets/Level0Assets/Scenes/V14/L0SmallTheater.unity", "L0SmallTheater"));
            _theater.gameObject.GetOrAdd<L0ButtonFeel>();
        }

        private void OpenV14Scene(string path, string sceneName)
        {
            var lesson = new L0StoryLessonConfig
            {
                label = sceneName,
                scenePath = path,
                sceneName = sceneName,
                unlocked = true
            };
            if (_ctx.StoryHost != null) _ctx.StoryHost.OpenStoryScene(lesson);
            else _ctx.Say(_ctx.Text("Story host unavailable", "场景宿主不可用"));
        }

        private void SelectPagerUnit(int index)
        {
            _ctx.State.selectedUnitIndex = Mathf.Clamp(index, 0, Mathf.Max(0, L0Data.VisibleUnitCount(_ctx.State, _ctx.Config) - 1));
            _ctx.Save();
            _ctx.Router.RefreshCurrent();
        }

        private void BuildFooter(RectTransform root)
        {
            _pagerRoot = root;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var bar = L0UI.Btn(root, "Pager" + i, 369.5f + i * 81.9f, 708.6f, 74.8f, 44f, new Color(1, 1, 1, 0.01f), 8, null, () => SelectPagerUnit(idx));
                _pagerBars.Add(L0UI.LImg(bar.transform, "Bar", 0f, 20f, 74.8f, 4f, L0Colors.Hex("#627759"), "ui.rounded.8", true));
                _pagerButtons.Add(bar);
            }
            _pagerLabel = L0UI.Txt(root, "PagerLabel", "1 / 3", 624.4f, 722.6f, 40f, 16f, 12.3f, L0Colors.Hex("#36594a"), TextAlignmentOptions.Left, false);
            var info = L0UI.Btn(root, "Info", 952.3f, 704.8f, 44f, 44f, new Color(1f, 1f, 1f, 0.001f), 22, null, () => _ctx.Say(_ctx.Text("Vala L0 v1.3.3 · Framework Demo", "Vala L0 v1.3.3 · 框架演示")));
            L0UI.LSvg(info.transform, "Icon", 11f, 11f, 22f, 22f, L0Colors.Hex("#36594a"), "ui.icon.info", false, true);
        }

        private void SyncLanguageToggle(bool animate)
        {
            bool en = _ctx.IsEnglish;
            var target = new Vector2((en ? 71.7f : 2f) * L0UI.Scale, -6f * L0UI.Scale);
            _langThumbTween?.Kill();
            _langThumbTween = null;
            if (animate)
                _langThumbTween = _langThumb.DOAnchorPos(target, 0.18f).SetEase(Ease.OutQuad).SetLink(_langThumb.gameObject);
            else
                _langThumb.anchoredPosition = target;
            _langZhLabel.color = en ? L0Colors.Hex("#54674f") : L0Colors.Hex("#2e5141");
            _langEnLabel.color = en ? L0Colors.Hex("#2e5141") : L0Colors.Hex("#54674f");
        }

        private void SwitchLanguage(string lang)
        {
            _animatingLangToggle = true;
            try
            {
                if (!_ctx.SetLanguage(lang)) return;
            }
            finally
            {
                _animatingLangToggle = false;
            }
            _langHintRoot.gameObject.SetActive(true);
            _langHintText.text = lang == "en" ? "Switch to All-English mode" : "中文引导用户探索，英文承担教学主体";
            _langHintTween?.Kill();
            _langHintTween = DOVirtual.DelayedCall(lang == "en" ? 4f : 5.5f, HideLanguageHint, true).SetLink(gameObject);
            _ctx.Audio?.PlayVoice(lang == "en" ? "lang_en" : "lang_zh");
        }

        private void HideLanguageHint()
        {
            _langHintTween?.Kill();
            _langHintTween = null;
            _langHintRoot.gameObject.SetActive(false);
        }

        public override void OnHide()
        {
            HideLanguageHint();
            _ctx?.Audio?.StopVoice();
        }

        public override void OnShow()
        {
            var st = _ctx.State;
            int visibleCount = L0Data.VisibleUnitCount(st, _ctx.Config);
            st.selectedUnitIndex = Mathf.Clamp(st.selectedUnitIndex, 0, visibleCount - 1);
            int unitIndex = st.selectedUnitIndex;
            var unit = L0Data.Units[unitIndex];
            int stars = st.UnitStars(unitIndex);
            bool lockedUnit = !L0Data.IsUnitUnlocked(unitIndex, st, _ctx.Config);
            bool forced = _ctx.Config != null && _ctx.Config.IsUnitForceUnlocked(unitIndex);
            bool preview = !lockedUnit && !forced && (unit.status == "preview" || (st.previewOnly != null && unitIndex < st.previewOnly.Length && st.previewOnly[unitIndex]));

            _title.text = unitIndex == 0 ? _ctx.Text(unit.title, "Luna 的温暖小窝") : unit.title;
            _stars.text = stars.ToString();
            _maxStars.text = "/ " + unit.maxStars;
            _pouchCount.text = st.totalStars.ToString();
            _cardsCount.text = (st.collectedWords != null ? st.collectedWords.Count : 0).ToString();
            SyncLanguageToggle(_animatingLangToggle);
            _knowledgeLabel.text = _ctx.Text("Unit Vocabulary", "单元知识");
            _storiesLabel.text = _ctx.Text("Stories", "故事绘本");
            _playLabel.text = _ctx.Text("Play Park", "游乐园");
            _bonusLabel.text = _ctx.Text("Little Surprises", "小惊喜");

            for (int i = 0; i < 3; i++)
            {
                int storyIndex = i;
                var lesson = _ctx.Config != null ? _ctx.Config.GetStoryLesson(unitIndex, storyIndex) : null;
                bool storyUnlocked = lesson != null && lesson.unlocked;
                L0TileState state;
                if (storyUnlocked) state = st.IsStoryDone(unitIndex, storyIndex) ? L0TileState.Done : L0TileState.Current;
                else state = preview ? L0TileState.Preview : (lockedUnit ? L0TileState.Locked : L0TileState.Future);
                string titleOverride = unitIndex == 0 && i < ZhStoryTitles.Length && !_ctx.IsEnglish ? ZhStoryTitles[i] : null;
                _stories[i].SetData(unit.stories[i], i + 1, state, unit.requiredStars, () =>
                {
                    if (!storyUnlocked)
                        _ctx.Say(preview ? _ctx.Text("Preview only", "预览，课程待开放") : _ctx.Text("Story is locked", "该绘本尚未解锁"));
                    else if (lesson.HasScene)
                        _ctx.StoryHost?.OpenStoryScene(lesson);
                    else
                        _ctx.Say(_ctx.Text("No scene assigned for this story", "该绘本尚未配置跳转场景"));
                }, _ctx.Config != null ? _ctx.Config.animators?.tileCurrent : null, titleOverride);
            }

            var miniSprite = _ctx.Sprite("png.outer.mini_world_art");
            SetContainedArt(_miniArt, miniSprite);
            var theaterSprite = _ctx.Sprite("png.outer.theater_art");
            SetContainedArt(_theaterArt, theaterSprite);

            bool miniUnlocked = !lockedUnit && stars >= 5;
            _miniLock.gameObject.SetActive(!miniUnlocked);
            _miniGo.gameObject.SetActive(miniUnlocked);
            _miniArt.color = miniUnlocked ? Color.white : new Color(0.88f, 0.88f, 0.88f, 0.75f);
            _miniTitle.color = miniUnlocked ? L0Colors.Hex("#35594e") : L0Colors.Hex("#829582");
            _miniTitle.text = _ctx.Text("Mini World", "迷你屋");
            if (_miniRewards != null) _miniRewards.gameObject.SetActive(miniUnlocked);
            for (int i = 0; i < 3; i++) _miniStars[i].gameObject.SetActive(miniUnlocked);

            bool theaterUnlocked = !lockedUnit && stars >= 7;
            _theaterLock.gameObject.SetActive(!theaterUnlocked);
            _theaterGo.gameObject.SetActive(theaterUnlocked);
            _theaterArt.color = theaterUnlocked ? Color.white : new Color(0.88f, 0.88f, 0.88f, 0.75f);
            _theaterTitle.color = theaterUnlocked ? L0Colors.Hex("#35594e") : L0Colors.Hex("#829582");
            _theaterTitle.text = _ctx.Text("Small Theater", "小剧场");

            bool gamesUnlocked = !lockedUnit && !preview && stars >= 3;
            for (int i = 0; i < 4; i++)
            {
                int gameIndex = i;
                var gameState = _ctx.State;
                int practice = gameState.GamePracticeCount(i);
                bool completed = gameState.GameStars(i) > 0;
                string gameTitle = unitIndex == 0 && i < ZhGameTitles.Length && !_ctx.IsEnglish ? ZhGameTitles[i] : null;
                _games[i].SetData(L0Data.Games[i], !gamesUnlocked, 3, () =>
                {
                    if (!gamesUnlocked)
                    {
                        _ctx.Say(_ctx.Text("Requires 3 stars in this unit", "需要 3 颗星解锁"));
                        return;
                    }
                    gameState.selectedGame = gameIndex;
                    _ctx.Save();
                    _ctx.Router.Show(L0Screen.Arcade);
                }, practice, L0ArcadeData.Get(i).practiceTotal, completed, gameState.GameBestSeconds(i),
                    gameState.GameBestScore(i), gameState.GameAttempts(i), gameTitle);
            }

            L0UI.SyncUnitPager(_pagerRoot, _pagerButtons, _pagerBars, visibleCount, unitIndex, SelectPagerUnit);
            _pagerLabel.text = (unitIndex + 1) + " / " + visibleCount;
        }

        private T Find<T>() where T : L0ScreenBase => _ctx.Router.Screens.Find(s => s is T) as T;

        private static void SetContainedArt(RawImage art, Sprite sprite)
        {
            if (sprite == null || sprite.texture == null) return;
            art.texture = sprite.texture;
            art.uvRect = new Rect(0f, 0f, 1f, 1f);
            art.GetComponent<AspectRatioFitter>().aspectRatio = sprite.texture.width / (float)sprite.texture.height;
        }
    }
}
