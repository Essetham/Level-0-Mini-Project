using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0StarLibraryScreen : L0ScreenBase
    {
        public override L0Screen Id => L0Screen.StarLibrary;

        private L0DemoContext _ctx;
        private RectTransform _root;
        private RectTransform _content;
        private ScrollRect _scroll;
        private Image _progressFill;
        private TextMeshProUGUI _balance;
        private readonly List<L0WorldCard> _cards = new List<L0WorldCard>();
        private readonly List<int> _cardWorldIndices = new List<int>();

        private RectTransform _detail;
        private CanvasGroup _detailGroup;
        private RawImage _detailCover;
        private TextMeshProUGUI _detailTitle;
        private TextMeshProUGUI _detailDesc;
        private TextMeshProUGUI _detailStars;
        private TextMeshProUGUI _detailNumber;
        private Image _detailMilestone;
        private TextMeshProUGUI _detailMilestoneText;
        private TextMeshProUGUI _detailPreviewLabel;

        public override void Build(L0DemoContext ctx)
        {
            _ctx = ctx;
            _root = (RectTransform)transform;

            L0UI.FullImg(_root, "Bg", L0Colors.Hex("#faf5e5"));
            L0UI.FullImg(_root, "Paper", new Color(1f, 1f, 1f, 0.55f), "ui.paper");

            var back = L0UI.Btn(_root, "Back", 41f, 23.5f, 65.5f, 65.5f, Color.white, 32, "png.outer.back_circle", () => _ctx.Router.Show(L0Screen.Library));
            L0UI.LSvg(back.transform, "Icon", 20f, 20f, 25f, 25f, L0Colors.Hex("#6f6544"), "ui.icon.back", false, true);
            L0UI.Txt(_root, "Title", "Star Library", 121.8f, 33.2f, 500f, 46.2f, 35.8f, L0Colors.Hex("#36594b"), TextAlignmentOptions.Left, true, false);

            var count = L0UI.Node(_root, "StarCount", 826.6f, 23.5f, 156.4f, 65.5f);
            L0UI.MakeImage(L0UI.LocalFull(count, "Pill"), Color.white, "png.outer.stat_pill", true);
            L0UI.LImg(count, "BalanceIcon", 16.9f, 12.3f, 41f, 41f, Color.white, "ui.pouch.stars", false, true);
            _balance = L0UI.LTxt(count, "Balance", "3 / 200", 67f, 12f, 88f, 42f, 25f, L0Colors.Hex("#36594b"), TextAlignmentOptions.Left, true, false);

            BuildGrid();
            BuildDetail();

            L0UI.Img(_root, "ProgressTrack", 59.4f, 727f, 905.2f, 5.1f, L0Colors.Hex("#e4e6cd"), "ui.rounded.8", true);
            _progressFill = L0UI.Img(_root, "ProgressFill", 59.4f, 727f, 905.2f, 5.1f, L0Colors.Hex("#dfb948"), "ui.rounded.8", true);
            L0UI.SetFill(_progressFill, 59.4f, 727f, 905.2f, 5.1f, 0f);
        }

        private void BuildGrid()
        {
            var viewport = L0UI.Node(_root, "Viewport", 0f, 148.5f, 1024f, 527.4f);
            viewport.gameObject.GetOrAdd<RectMask2D>();
            _scroll = viewport.gameObject.GetOrAdd<ScrollRect>();
            _scroll.viewport = viewport;
            _scroll.horizontal = true;
            _scroll.vertical = false;
            _scroll.inertia = true;
            _scroll.decelerationRate = 0.06f;
            _scroll.movementType = ScrollRect.MovementType.Elastic;
            _scroll.elasticity = 0.1f;
            _scroll.scrollSensitivity = 40f;

            float contentWidth = 118.8f + 10f * 281.6f + 9f * 22.5f;
            _content = L0UI.Local(viewport, "Content", 0f, 0f, contentWidth, 527.4f);
            var grid = _content.gameObject.GetOrAdd<GridLayoutGroup>();
            grid.cellSize = new Vector2(281.6f * L0UI.Scale, 238.6f * L0UI.Scale);
            grid.spacing = new Vector2(22.5f * L0UI.Scale, 20.5f * L0UI.Scale);
            grid.padding = new RectOffset(Mathf.RoundToInt(59.4f * L0UI.Scale), Mathf.RoundToInt(59.4f * L0UI.Scale), 20, 20);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 10;
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
            _scroll.content = _content;

            for (int row = 0; row < 2; row++)
            {
                for (int col = 0; col < 10; col++)
                {
                    int wi = row * 10 + col;
                    if (wi >= L0Data.Worlds.Length) continue;
                    var card = L0WorldCard.Create(_content, _ctx);
                    _cards.Add(card);
                    _cardWorldIndices.Add(wi);
                }
            }

            _scroll.onValueChanged.AddListener(_ =>
            {
                float ratio = Mathf.Clamp01(_scroll.horizontalNormalizedPosition);
                L0UI.SetFill(_progressFill, 59.4f, 727f, 905.2f, 5.1f, ratio);
            });
        }

        private void BuildDetail()
        {
            _detail = L0UI.Full(_root, "Detail");
            _detailGroup = _detail.gameObject.GetOrAdd<CanvasGroup>();
            L0UI.FullImg(_detail, "Bg", L0Colors.Hex("#faf5e5"));
            L0UI.FullImg(_detail, "Paper", new Color(1f, 1f, 1f, 0.55f), "ui.paper");

            var back = L0UI.Btn(_detail, "Back", 30f, 23f, 45f, 45f, L0Colors.Hex("#eff0db"), 22, "ui.rounded.48", ShowGrid);
            L0UI.LSvg(back.transform, "Icon", 11f, 11f, 23f, 23f, L0Colors.Hex("#728963"), "ui.icon.arrow_left", false, true);

            L0UI.Img(_detail, "CoverShadow", 61.4f, 186f, 470f, 368.6f, L0Colors.Hex("#c4cda6"), "ui.rounded.24", true);
            var cover = L0UI.Node(_detail, "Cover", 61.4f, 180f, 470f, 368.6f);
            L0UI.MakeImage(cover, Color.white, "ui.rounded.24", true);
            cover.gameObject.GetOrAdd<Mask>().showMaskGraphic = false;
            var artRt = L0UI.Full(cover, "Art");
            _detailCover = artRt.gameObject.GetOrAdd<RawImage>();
            artRt.gameObject.GetOrAdd<L0CoverImage>();
            _detailCover.raycastTarget = false;
            L0UI.LImg(cover, "NumberBg", 12f, 12f, 38f, 24f, new Color(1f, 0.984f, 0.929f, 0.92f), "ui.rounded.12", true);
            _detailNumber = L0UI.LTxt(cover, "Number", "01", 12f, 12f, 38f, 24f, 11.5f, L0Colors.Hex("#758364"), TextAlignmentOptions.Center, true, false);

            L0UI.Img(_detail, "PreviewTag", 580f, 180f, 70f, 22f, new Color(1f, 0.97f, 0.91f, 0.7f), "ui.rounded.12", true);
            _detailPreviewLabel = L0UI.Txt(_detail, "PreviewLabel", "Preview", 580f, 180f, 70f, 22f, 11f, L0Colors.Hex("#8a977b"), TextAlignmentOptions.Center, false, false);
            _detailTitle = L0UI.Txt(_detail, "Title", "", 580f, 214f, 380f, 90f, 39.9f, L0Colors.Hex("#36594b"), TextAlignmentOptions.TopLeft, true, true);
            _detailDesc = L0UI.Txt(_detail, "Desc", "", 580f, 310f, 380f, 80f, 16.4f, L0Colors.Hex("#7b8e6d"), TextAlignmentOptions.TopLeft, false, true);

            _detailMilestone = L0UI.Img(_detail, "Milestone", 580f, 410f, 140f, 36f, L0Colors.Hex("#f3f0dc"), "ui.rounded.18", true);
            L0UI.LSvg(_detailMilestone.transform, "Lock", 8f, 9f, 18f, 18f, L0Colors.Hex("#82916d"), "ui.icon.lock_badge", false, true);
            L0UI.LSvg(_detailMilestone.transform, "Star", 30f, 9f, 18f, 18f, L0Colors.GoldBright, "ui.icon.star_badge", false, true);
            _detailMilestoneText = L0UI.LTxt(_detailMilestone.transform, "Text", "8", 54f, 4f, 60f, 28f, 18f, L0Colors.Hex("#82916d"), TextAlignmentOptions.Left, true, false);

            L0UI.Svg(_detail, "RewardStar", 580f, 470f, 20f, 20f, L0Colors.GoldBright, "ui.icon.star_badge", false, true);
            _detailStars = L0UI.Txt(_detail, "Reward", "10 stars to find", 608f, 462f, 220f, 30f, 14f, L0Colors.Hex("#8b9779"), TextAlignmentOptions.Left, false, false);

            _detail.gameObject.SetActive(false);
        }

        public void OpenWithPouch()
        {
            _ctx.Router.Show(L0Screen.Pouch);
        }

        public override void OnShow()
        {
            var st = _ctx.State;
            var title = _root.Find("Title") as RectTransform;
            if (title != null)
            {
                var label = title.GetComponent<TextMeshProUGUI>();
                if (label != null) label.text = _ctx.Text("Star Library", "绘本馆");
            }
            _balance.text = st.totalStars + " <size=18>/ 200</size>";
            if (_ctx.Router.ReturningFromPouch) return;
            _detail.gameObject.SetActive(false);

            int next = NextWorldIndex(st.totalStars);
            for (int i = 0; i < _cards.Count; i++)
            {
                var w = L0Data.Worlds[_cardWorldIndices[i]];
                bool isNext = _cardWorldIndices[i] == next;
                _cards[i].SetData(w, st.totalStars, isNext, () => ShowDetail(w));
                _cards[i].PlayIntro(i * 0.02f);
            }
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_content);
            float max = Mathf.Max(0f, _content.rect.width - _scroll.viewport.rect.width);
            _scroll.horizontalNormalizedPosition = InitialScrollPosition(next, max / L0UI.Scale);
            L0UI.SetFill(_progressFill, 59.4f, 727f, 905.2f, 5.1f, _scroll.horizontalNormalizedPosition);
        }

        public static int NextWorldIndex(int totalStars)
        {
            for (int i = 0; i < L0Data.Worlds.Length; i++)
                if (L0Data.Worlds[i].requiredStars > totalStars) return i;
            return -1;
        }

        public static float InitialScrollPosition(int nextWorldIndex, float maxScroll)
        {
            int id = nextWorldIndex >= 0 ? L0Data.Worlds[nextWorldIndex].id : 20;
            int column = (id - 1) % 10;
            float offset = Mathf.Max(0f, (column - 1) * (281.6f + 22.5f));
            return maxScroll > 0f ? Mathf.Clamp01(offset / maxScroll) : 0f;
        }

        private void ShowDetail(L0WorldDef world)
        {
            _detail.gameObject.SetActive(true);
            var sprite = _ctx.Sprite(world.artKey);
            if (sprite != null) _detailCover.GetComponent<L0CoverImage>().Set(sprite.texture, 1f - world.coverFocusY, new Vector2(470f, 368.6f));
            _detailNumber.text = world.id.ToString("00");
            _detailTitle.text = world.title;
            _detailDesc.text = world.description;
            bool unlocked = _ctx.State.totalStars >= world.requiredStars;
            _detailMilestone.color = unlocked ? L0Colors.Hex("#e8edcf") : L0Colors.Hex("#f3f0dc");
            _detailMilestone.transform.Find("Lock").gameObject.SetActive(!unlocked);
            _detailMilestone.transform.Find("Star").gameObject.SetActive(!unlocked);
            _detailPreviewLabel.text = _ctx.Text("Preview", "预览");
            _detailMilestoneText.text = unlocked ? _ctx.Text("Unlocked", "已解锁") : world.requiredStars.ToString();
            _detailStars.text = world.maxStars + " stars to find";
            _detail.SetAsLastSibling();
            _detailGroup.DOKill();
            _detailGroup.alpha = 0f;
            _detail.anchoredPosition = new Vector2(40f, 0f);
            _detailGroup.DOFade(1f, 0.25f);
            _detail.DOAnchorPos(Vector2.zero, 0.28f).SetEase(Ease.OutCubic);
            _detail.localScale = Vector3.one * 0.98f;
            _detail.DOScale(1f, 0.28f).SetEase(Ease.OutCubic);
        }

        private void ShowGrid()
        {
            _detailGroup.DOKill();
            _detailGroup.DOFade(0f, 0.18f).OnComplete(() => _detail.gameObject.SetActive(false));
        }
    }
}
