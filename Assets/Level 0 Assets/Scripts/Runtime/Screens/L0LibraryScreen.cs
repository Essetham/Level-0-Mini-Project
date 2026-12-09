using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0LibraryScreen : L0ScreenBase
    {
        public override L0Screen Id => L0Screen.Library;

        private L0DemoContext _ctx;
        private Image _poster;
        private Image _paper;
        private Image _sceneTint;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _synopsis;
        private TextMeshProUGUI _headerStars;
        private TextMeshProUGUI _starCount;
        private TextMeshProUGUI _starMax;
        private Image _starFill;
        private TextMeshProUGUI _pagerLabel;
        private readonly List<Button> _pagerButtons = new List<Button>();
        private readonly List<Image> _pagerBars = new List<Image>();
        private RectTransform _pagerRoot;
        private Button _go;
        private TextMeshProUGUI _goLabel;
        private RectTransform _copyRoot;
        private RectTransform _goalRoot;
        private Image _goalArt;
        private Image _goalPreview;
        private readonly Graphic[] _goalSlots = new Graphic[3];
        private TextMeshProUGUI _goalRecommendLabel;
        private TextMeshProUGUI _goalTitle;
        private TextMeshProUGUI _goalRemaining;
        private TextMeshProUGUI _goalRemainingNumber;
        private TextMeshProUGUI _goalRemainingSuffix;
        private Graphic _goalShortfallStar;
        private TextMeshProUGUI _goalHint;
        private TextMeshProUGUI _goalLockedLabel;
        private Image _goalFill;
        private TextMeshProUGUI _previewTag;
        private Image _previewBg;
        private Button _leftEdge;
        private Button _rightEdge;
        private TextMeshProUGUI _wordCount;
        private Tweener _countTween;
        private int _displayedStars;
        private float _lastNavTime = -1f;
        private readonly System.Collections.Generic.List<GameObject> _copyExtras = new System.Collections.Generic.List<GameObject>();

        public override void Build(L0DemoContext ctx)
        {
            _ctx = ctx;
            var root = (RectTransform)transform;

            _paper = L0UI.FullImg(root, "Paper", Color.white, "ui.paper");
            _poster = L0UI.FullImg(root, "Poster", Color.white, "unit.luna.poster");
            _sceneTint = L0UI.FullImg(root, "SceneTint", new Color(1f, 1f, 1f, 0f));

            BuildGoal(root);
            BuildHeader(root);
            BuildCopy(root);
            BuildFooter(root);
            BuildEdges(root);
        }

        private void BuildHeader(RectTransform root)
        {
            var starBtn = L0UI.Btn(root, "StarPouch", 810.5f, 21.5f, 86.1f, 53.2f, new Color(1, 1, 1, 0.01f), 16, "ui.rounded.16", () =>
            {
                var star = Find<L0StarLibraryScreen>();
                if (star != null)
                {
                    _ctx.Router.Show(L0Screen.StarLibrary);
                    star.OpenWithPouch();
                }
            });
            L0UI.LImg(starBtn.transform, "Icon", 9.2f, 5.1f, 38.9f, 43f, Color.white, "ui.pouch.stars", false, true);
            _headerStars = L0UI.LTxt(starBtn.transform, "Count", "3", 54.8f, 12.3f, 48f, 28.7f, 28.7f, L0Colors.Hex("#55724f"), TextAlignmentOptions.Left, true);

            var cardBtn = L0UI.Btn(root, "Cards", 915.1f, 21.5f, 79.2f, 53.2f, new Color(1, 1, 1, 0.01f), 16, "ui.rounded.16", () =>
            {
                _ctx.Router.Show(L0Screen.Album);
            });
            L0UI.LImg(cardBtn.transform, "Icon", 9.2f, 5.1f, 37.4f, 43f, Color.white, "ui.card.stack", false, true);
            _wordCount = L0UI.LTxt(cardBtn.transform, "Count", "0", 53.2f, 12.3f, 48f, 28.7f, 28.7f, L0Colors.Hex("#55724f"), TextAlignmentOptions.Left, true);

            int unit = _ctx.State != null ? _ctx.State.selectedUnitIndex : 0;
            bool parcelOpen = _ctx.State != null && _ctx.State.parcelOpened != null
                && unit >= 0 && unit < _ctx.State.parcelOpened.Length && _ctx.State.parcelOpened[unit];
            if (!parcelOpen)
            {
                var parcelBtn = L0UI.Btn(root, "Parcel", 706f, 21.5f, 86.1f, 53.2f, new Color(1, 1, 1, 0.01f), 16, "ui.rounded.16", () =>
                {
                    L0Demo.V14.L0V14Parcel.Show(_ctx, root, _ctx.State.selectedUnitIndex, () => _ctx.Router.RefreshCurrent());
                });
                L0UI.LImg(parcelBtn.transform, "Icon", 6f, 13f, 34f, 27f, Color.white, "png.outer.parcel_sealed_box", false, true);
                L0UI.LTxt(parcelBtn.transform, "Label", "包裹", 38f, 13f, 44f, 28f, 15f, L0Colors.Hex("#55724f"), TextAlignmentOptions.Left, true);
            }
        }

        private void BuildCopy(RectTransform root)
        {
            _copyRoot = L0UI.Node(root, "Copy", 614.4f, 176.6f, 332.8f, 121.5f);
            _title = L0UI.LTxt(_copyRoot, "Title", "Luna’s Warm Cocoon", 0f, 0f, 332.8f, 46f, 33.5f, L0Colors.Hex("#35584b"), TextAlignmentOptions.Left, true, false);
            _synopsis = L0UI.LTxt(_copyRoot, "Synopsis", "Wake up, Luna! Let’s play.", 0f, 64.5f, 332.8f, 32f, 18.4f, L0Colors.Hex("#6e896f"), TextAlignmentOptions.TopLeft, false, true);
            _previewTag = L0UI.Txt(root, "PreviewTag", "Preview", 700f, 228f, 90f, 24f, 13f, L0Colors.Hex("#768b70"), TextAlignmentOptions.Center, true);
            _previewBg = L0UI.Img(root, "PreviewBg", 700f, 228f, 90f, 24f, new Color(1f, 0.97f, 0.91f, 0.65f), "ui.rounded.12", true);
            _previewBg.transform.SetSiblingIndex(_previewTag.transform.GetSiblingIndex());

            // Star progress
            _copyExtras.Add(L0UI.Img(root, "StarIcon", 614f, 354f, 20f, 20f, Color.white, "ui.star", false, true).gameObject);
            _starCount = L0UI.Txt(root, "StarCount", "3", 640f, 350f, 38f, 28f, 17f, L0Colors.Hex("#946b2e"), TextAlignmentOptions.Left, true);
            _copyExtras.Add(_starCount.gameObject);
            _starMax = L0UI.Txt(root, "StarMax", "/ 10", 664f, 352f, 55f, 24f, 14f, L0Colors.Hex("#8d8059"), TextAlignmentOptions.Left, false);
            _copyExtras.Add(_starMax.gameObject);
            _copyExtras.Add(L0UI.Img(root, "Track", 614.4f, 385f, 225.3f, 7f, L0Colors.Hex("#e4e6cd"), "ui.rounded.8", true).gameObject);
            _starFill = L0UI.Img(root, "Fill", 614.4f, 385f, 70f, 7f, L0Colors.GoldBright, "ui.rounded.8", true);
            _copyExtras.Add(_starFill.gameObject);

            _go = L0UI.Btn(root, "Go", 614f, 524f, 164f, 58f, Color.white, 18, "png.outer.go_btn", OnGo);
            _copyExtras.Add(_go.gameObject);
            L0Anim.Play(_poster.gameObject, _ctx.Config != null ? _ctx.Config.animators?.posterDrift : null);
            _goLabel = L0UI.LTxt(_go.transform, "Label", "GO!", 0f, 0f, 164.8f, 61.1f, 23f, L0Colors.Paper, TextAlignmentOptions.Center, true);
        }

        private void BuildGoal(RectTransform root)
        {
            _goalRoot = L0UI.Node(root, "Goal", 0f, 0f, 1024f, 768f);
            L0UI.FullImg(_goalRoot, "Bg", L0Colors.Hex("#faf6e9"));

            var previewFrame = L0UI.Img(_goalRoot, "PreviewFrame", 133f, 76.8f, 281.8f, 207.7f, L0Colors.Hex("#fff8e6"), "ui.rounded.18", true);
            previewFrame.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -4f);
            _goalPreview = L0UI.Img(_goalRoot, "PreviewArt", 140.9f, 84.8f, 265.8f, 191.8f, Color.white, "unit.nia.poster", false, true);
            _goalPreview.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -4f);

            _goalArt = L0UI.Img(_goalRoot, "LockedParcel", 71.7f, 202.3f, 409.6f, 315.6f, Color.white, "png.outer.parcel_locked_box", false, false);

            for (int i = 0; i < 3; i++)
                _goalSlots[i] = L0UI.Svg(_goalRoot, "GoalStar" + i, 223.5f + i * 36.8f, 538.9f, 32.3f, 32.3f, L0Colors.Hex("#b7c19d"), "ui.icon.star", false, true);
            _goalShortfallStar = L0UI.Svg(_goalRoot, "ShortfallStar", 279f, 585f, 18f, 18f, L0Colors.GoldBright, "ui.icon.star_filled", false, true);
            _goalRemaining = L0UI.Txt(_goalRoot, "Remaining", "还差", 240.3f, 583.9f, 34f, 23f, 13.8f, L0Colors.Hex("#68765c"), TextAlignmentOptions.Center, true, false);
            _goalRemainingNumber = L0UI.Txt(_goalRoot, "RemainingNumber", "3", 299f, 583.9f, 15f, 23f, 20.5f, L0Colors.Hex("#68765c"), TextAlignmentOptions.Center, true, false);
            _goalRemainingSuffix = L0UI.Txt(_goalRoot, "RemainingSuffix", "", 314f, 583.9f, 70f, 23f, 12.5f, L0Colors.Hex("#68765c"), TextAlignmentOptions.Center, false, false);

            var card = L0UI.Node(_goalRoot, "RecommendCard", 609.3f, 258.6f, 286.7f, 297f);
            L0UI.MakeImage(L0UI.Local(card, "Frame", -12f, -12f, 310.7f, 321f), Color.white, "png.outer.card_frame", true);
            L0UI.LImg(card, "ReadyParcel", 8.1f, 8.1f, 270.4f, 249.9f, Color.white, "png.outer.parcel_sealed_box", false, false);
            var play = L0UI.LImg(card, "Play", 240.7f, 10.2f, 35.8f, 35.8f, L0Colors.Hex("#779064"), "ui.rounded.48", true);
            L0UI.LSvg(play.transform, "Icon", 11f, 10f, 15f, 16f, L0Colors.Paper, "ui.icon.play", false, true);
            _goalRecommendLabel = L0UI.LTxt(card, "Label", "去拆包裹", 8.1f, 264.7f, 270.4f, 24.1f, 15f, L0Colors.Hex("#60745c"), TextAlignmentOptions.Center, true, false);

            _goalTitle = L0UI.Txt(_goalRoot, "Title", "", 480f, 200f, 420f, 1f, 1f, new Color(0, 0, 0, 0), TextAlignmentOptions.Left, false, false);
            _goalHint = L0UI.Txt(_goalRoot, "Hint", "", 480f, 260f, 420f, 1f, 1f, new Color(0, 0, 0, 0), TextAlignmentOptions.Left, false, false);
            _goalFill = L0UI.Img(_goalRoot, "Fill", 480f, 368f, 1f, 1f, new Color(0, 0, 0, 0));
            _goalLockedLabel = L0UI.Txt(_goalRoot, "LockedLabel", "", 480f, 410f, 1f, 1f, 1f, new Color(0, 0, 0, 0), TextAlignmentOptions.Center, false, false);
            _goalRoot.gameObject.SetActive(false);
        }

        private void BuildFooter(RectTransform root)
        {
            _pagerRoot = root;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var bar = L0UI.Btn(root, "Pager" + i, 369f + i * 82f, 708.6f, 75f, 44f, new Color(1, 1, 1, 0.01f), 8, "ui.rounded.8", () => SelectUnit(idx));
                _pagerBars.Add(L0UI.LImg(bar.transform, "Bar", 0f, 19f, 75f, 5f, L0Colors.Hex("#627759"), "ui.rounded.8", true));
                _pagerButtons.Add(bar);
            }
            _pagerLabel = L0UI.Txt(root, "PagerLabel", "1 / 3", 624f, 723f, 60f, 20f, 12.3f, L0Colors.Hex("#63745c"), TextAlignmentOptions.Left, false);

            var info = L0UI.Btn(root, "Info", 952.3f, 704.8f, 44f, 44f, new Color(1f, 1f, 1f, 0.001f), 22, null, () => _ctx.Say(_ctx.Text("Vala L0 v1.3.3 · Framework Demo", "Vala L0 v1.3.3 · 框架演示")));
            L0UI.LSvg(info.transform, "Icon", 11f, 11f, 22f, 22f, L0Colors.Hex("#30483d"), "ui.icon.info", false, true);
        }

        private void BuildEdges(RectTransform root)
        {
            _leftEdge = L0UI.Btn(root, "EdgeLeft", 0f, 84.5f, 61.4f, 606.7f, new Color(1, 1, 1, 0.01f), 8, "ui.rounded.8", () => SelectUnit(_ctx.State.selectedUnitIndex - 1));
            L0UI.LSvg(_leftEdge.transform, "Icon", 17f, 290f, 27f, 27f, L0Colors.Hex("#536650"), "ui.icon.edge_left", false, true);
            _rightEdge = L0UI.Btn(root, "EdgeRight", 962.6f, 84.5f, 61.4f, 606.7f, new Color(1, 1, 1, 0.01f), 8, "ui.rounded.8", () => SelectUnit(_ctx.State.selectedUnitIndex + 1));
            L0UI.LSvg(_rightEdge.transform, "Icon", 17f, 290f, 27f, 27f, L0Colors.Hex("#536650"), "ui.icon.edge_right", false, true);
        }

        public override void OnShow()
        {
            var st = _ctx.State;
            int visibleCount = L0Data.VisibleUnitCount(st, _ctx.Config);
            st.selectedUnitIndex = Mathf.Clamp(st.selectedUnitIndex, 0, visibleCount - 1);
            var unit = L0Data.Units[st.selectedUnitIndex];
            bool locked = !L0Data.IsUnitUnlocked(st.selectedUnitIndex, st, _ctx.Config);
            bool forced = _ctx.Config != null && _ctx.Config.IsUnitForceUnlocked(st.selectedUnitIndex);
            bool preview = !locked && !forced && (unit.status == "preview" || st.previewOnly[st.selectedUnitIndex]);

            _paper.gameObject.SetActive(locked);
            _poster.gameObject.SetActive(!locked);
            _copyRoot.gameObject.SetActive(!locked);
            foreach (var go in _copyExtras) go.SetActive(!locked);
            _goalRoot.gameObject.SetActive(locked);
            _previewTag.gameObject.SetActive(preview && !locked);
            _previewBg.gameObject.SetActive(preview && !locked);
            _leftEdge.gameObject.SetActive(st.selectedUnitIndex > 0);
            _rightEdge.gameObject.SetActive(st.selectedUnitIndex < visibleCount - 1);

            L0UI.SetSprite(_poster, unit.posterKey);
            bool zh = !_ctx.IsEnglish;
            if (st.selectedUnitIndex == 0)
            {
                _title.text = zh ? "Luna 的温暖小窝" : unit.title;
                _synopsis.text = zh ? "叫醒 Luna，一起玩吧！" : unit.description;
            }
            else
            {
                _title.text = unit.title;
                _synopsis.text = unit.description;
            }

            int stars = st.UnitStars(st.selectedUnitIndex);
            _starMax.text = "/ " + unit.maxStars;
            AnimateStars(stars);
            L0UI.SetFill(_starFill, 614.4f, 385f, 225.3f, 7f, stars / (float)Mathf.Max(1, unit.maxStars));

            _go.interactable = !preview;
            _goLabel.text = preview ? _ctx.Text("Preview", "预览") : _ctx.Text("GO!", "进入");
            _go.image.color = preview ? new Color(0.72f, 0.75f, 0.66f, 1f) : Color.white;

            L0UI.SyncUnitPager(_pagerRoot, _pagerButtons, _pagerBars, visibleCount, st.selectedUnitIndex, SelectUnit);
            _pagerLabel.text = (st.selectedUnitIndex + 1) + " / " + visibleCount;

            _wordCount.text = st.ActiveCollectedWordCount().ToString();
            _headerStars.text = st.totalStars.ToString();
            _previewTag.text = _ctx.Text("Preview", "预览");
            _goalHint.text = _ctx.Text("Collect stars so the bear delivers your parcel.", "累计星星，小熊送来包裹。");
            _goalLockedLabel.text = _ctx.Text("Locked", "尚未解锁");

            if (locked)
            {
                _goalTitle.text = unit.title;
                int rem = Mathf.Max(0, unit.requiredStars - st.totalStars);
                LayoutGoalShortfall(rem);
                float ratio = unit.requiredStars > 0 ? Mathf.Clamp01(st.totalStars / (float)unit.requiredStars) : 1f;
                int filledSlots = Mathf.Clamp(Mathf.RoundToInt(ratio * _goalSlots.Length), 0, _goalSlots.Length);
                for (int i = 0; i < _goalSlots.Length; i++)
                {
                    bool filled = i < filledSlots;
                    L0UI.SetIcon(_goalSlots[i], filled ? "ui.icon.star_filled" : "ui.icon.star");
                    _goalSlots[i].color = filled ? L0Colors.GoldBright : L0Colors.Hex("#b7c19d");
                }
                if (_goalRecommendLabel != null)
                    _goalRecommendLabel.text = st.parcelOpened != null && st.selectedUnitIndex < st.parcelOpened.Length && st.parcelOpened[st.selectedUnitIndex]
                        ? _ctx.Text("Coming soon", "即将开放") : _ctx.Text("Open the parcel", "去拆包裹");
                if (_goalPreview != null) L0UI.SetSprite(_goalPreview, unit.posterKey, true);
            }
        }

        private void LayoutGoalShortfall(int remaining)
        {
            bool en = _ctx != null && _ctx.IsEnglish;
            _goalRemaining.text = en ? "Needs" : "还差";
            _goalRemainingNumber.text = remaining.ToString();
            _goalRemainingSuffix.text = en ? (remaining == 1 ? "more star" : "more stars") : "";

            float prefixW = en ? 40f : 31f;
            float starW = 18f;
            float numberW = 13f + Mathf.Max(0, remaining.ToString().Length - 1) * 9f;
            float suffixW = en ? 72f : 0f;
            float total = prefixW + 5f + starW + 4f + numberW + (en ? 5f + suffixW : 0f);
            float x = 276.45f - total * 0.5f;

            L0UI.Place((RectTransform)_goalRemaining.transform, x, 583.9f, prefixW, 23f);
            x += prefixW + 5f;
            L0UI.Place((RectTransform)_goalShortfallStar.transform, x, 586.4f, starW, 18f);
            x += starW + 4f;
            L0UI.Place((RectTransform)_goalRemainingNumber.transform, x, 583.9f, numberW, 23f);
            x += numberW + 5f;
            L0UI.Place((RectTransform)_goalRemainingSuffix.transform, x, 583.9f, suffixW, 23f);
            _goalRemainingSuffix.gameObject.SetActive(en);
        }

        private void AnimateStars(int target)
        {
            _countTween?.Kill();
            int from = _displayedStars;
            _displayedStars = target;
            if (from == target)
            {
                _starCount.text = target.ToString();
                return;
            }
            _countTween = DOTween.To(() => from, v => _starCount.text = Mathf.RoundToInt(v).ToString(), target, 0.9f)
                .SetEase(Ease.OutCubic);
        }

        private void SelectUnit(int index)
        {
            if (Time.unscaledTime - _lastNavTime < 0.25f)
            {
                Debug.LogWarning("[L0] duplicate navigation ignored -> " + index);
                return;
            }
            _lastNavTime = Time.unscaledTime;
            index = Mathf.Clamp(index, 0, Mathf.Max(0, L0Data.VisibleUnitCount(_ctx.State, _ctx.Config) - 1));
            if (index == _ctx.State.selectedUnitIndex) return;
            _ctx.Audio?.StopVoice();
            _ctx.State.selectedUnitIndex = index;
            _ctx.Save();
            _ctx.Router.RefreshCurrent();
        }

        private void OnGo()
        {
            var st = _ctx.State;
            var unit = L0Data.Units[st.selectedUnitIndex];
            bool unlocked = L0Data.IsUnitUnlocked(st.selectedUnitIndex, st, _ctx.Config);
            bool forced = _ctx.Config != null && _ctx.Config.IsUnitForceUnlocked(st.selectedUnitIndex);
            if (unlocked && !forced && (unit.status == "preview" || st.previewOnly[st.selectedUnitIndex]))
            {
                _ctx.Say(_ctx.Text("Preview only", "预览，课程待开放"));
                return;
            }
            if (!unlocked)
            {
                PlayUnlockHint();
                int rem = Mathf.Max(0, unit.requiredStars - _ctx.State.totalStars);
                _ctx.Say(_ctx.Text("Needs " + rem + (rem == 1 ? " more star" : " more stars"), "还差 " + rem + " 颗星"));
                return;
            }
            _ctx.Router.Show(L0Screen.Book);
        }

        private void PlayUnlockHint()
        {
            int remaining = L0Data.Units[_ctx.State.selectedUnitIndex].requiredStars - _ctx.State.totalStars;
            if (remaining > 0) _ctx.Audio?.PlayVoice("pouch_remaining_" + Mathf.Min(remaining, 8));
        }

        private T Find<T>() where T : L0ScreenBase => _ctx.Router.Screens.Find(s => s is T) as T;
    }
}
