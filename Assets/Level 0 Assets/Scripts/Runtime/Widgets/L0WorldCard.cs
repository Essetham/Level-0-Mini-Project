using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0WorldCard : MonoBehaviour
    {
        private L0DemoContext _ctx;
        private RawImage _cover;
        private Image _bg;
        private Image _border;
        private Image _shadow;
        private TextMeshProUGUI _number;
        private Image _next;
        private TextMeshProUGUI _title;
        private Image _milestoneBg;
        private Graphic _check;
        private Graphic _lock;
        private Graphic _star;
        private TextMeshProUGUI _threshold;
        private TextMeshProUGUI _unlocked;
        private L0WorldDef _world;
        private int _totalStars;

        public static L0WorldCard Create(Transform parent, L0DemoContext ctx)
        {
            var rt = L0UI.Local(parent, "WorldCard", 0, 0, 281.6f, 238.6f);
            var card = rt.gameObject.GetOrAdd<L0WorldCard>();
            card._ctx = ctx;

            card._border = L0UI.MakeImage(L0UI.Local(rt, "Border", -12f, -12f, 305.6f, 262.6f), Color.white, "png.outer.card_frame", true);
            card._bg = L0UI.LImg(rt, "Bg", 2f, 2f, 277.6f, 234.6f, new Color(1f, 1f, 1f, 0.001f), "ui.rounded.16", true);
            var cover = L0UI.Local(rt, "Cover", 6f, 6f, 269.6f, 153.6f);
            L0UI.MakeImage(cover, Color.white, "ui.rounded.16", true);
            cover.gameObject.GetOrAdd<Mask>().showMaskGraphic = false;
            var artRt = L0UI.LocalFull(cover, "Art");
            card._cover = artRt.gameObject.GetOrAdd<RawImage>();
            artRt.gameObject.GetOrAdd<L0CoverImage>();
            card._cover.raycastTarget = false;

            L0UI.LImg(rt, "NumberBg", 12f, 12f, 38f, 24f, new Color(1f, 0.984f, 0.929f, 0.92f), "ui.rounded.12", true);
            card._number = L0UI.LTxt(rt, "Number", "01", 12f, 12f, 38f, 24f, 11.5f, L0Colors.Hex("#758364"), TextAlignmentOptions.Center, true, false);

            card._next = L0UI.LImg(rt, "Next", 281.6f - 58f, 12f, 46f, 22f, L0Colors.Hex("#e8c65b"), "ui.rounded.12", true);
            L0UI.LTxt(card._next.transform, "Label", "Next", 0f, 0f, 46f, 22f, 11f, L0Colors.Hex("#655931"), TextAlignmentOptions.Center, true, false);

            card._title = L0UI.LTxt(rt, "Title", "", 12f, 164f, 258f, 34f, 15.36f, L0Colors.Ink, TextAlignmentOptions.TopLeft, true, true);

            card._milestoneBg = L0UI.MakeImage(L0UI.Local(rt, "Milestone", 12f, 204f, 76f, 26f), Color.white, "png.outer.lock_pill", true);
            card._check = L0UI.LSvg(card._milestoneBg.transform, "Check", 7f, 5f, 16f, 16f, L0Colors.Hex("#688255"), "ui.icon.check_badge", false, true);
            card._lock = L0UI.LSvg(card._milestoneBg.transform, "Lock", 7f, 5f, 16f, 16f, L0Colors.Hex("#82916d"), "ui.icon.lock_badge", false, true);
            card._star = L0UI.LSvg(card._milestoneBg.transform, "Star", 26f, 5f, 16f, 16f, L0Colors.GoldBright, "ui.icon.star_badge", false, true);
            card._threshold = L0UI.LTxt(card._milestoneBg.transform, "Threshold", "8", 45f, 2f, 26f, 22f, 13f, L0Colors.Hex("#82916d"), TextAlignmentOptions.Left, true, false);
            card._unlocked = L0UI.LTxt(card._milestoneBg.transform, "Unlocked", "已解锁", 27f, 2f, 60f, 22f, 13f, L0Colors.Hex("#688255"), TextAlignmentOptions.Left, true, false);

            L0UI.MakeButton(rt, card._border, null);
            rt.gameObject.GetOrAdd<L0TapRipple>();
            return card;
        }

        public void SetData(L0WorldDef world, int totalStars, bool isNext, System.Action onClick)
        {
            _world = world;
            _totalStars = totalStars;
            bool unlocked = totalStars >= world.requiredStars;

            var sprite = _ctx.Sprite(world.artKey);
            if (sprite != null) _cover.GetComponent<L0CoverImage>().Set(sprite.texture, 1f - world.coverFocusY, new Vector2(269.6f, 153.6f));
            _number.text = world.id.ToString("00");
            _title.text = world.title;
            _next.gameObject.SetActive(isNext);

            if (!unlocked) L0UI.SetSprite(_milestoneBg, "png.outer.lock_pill");
            _milestoneBg.enabled = !unlocked;
            _check.gameObject.SetActive(unlocked);
            if (unlocked)
            {
                _check.transform.localScale = Vector3.one * 0.5f;
                _check.transform.DOScale(1.1f, 0.2f).OnComplete(() => _check.transform.DOScale(1f, 0.14f));
            }
            _unlocked.text = _ctx.Text("Unlocked", "已解锁");
            var nextLabel = _next.transform.Find("Label")?.GetComponent<TextMeshProUGUI>();
            if (nextLabel != null) nextLabel.text = _ctx.Text("Next", "待解锁");
            _unlocked.gameObject.SetActive(unlocked);
            _lock.gameObject.SetActive(!unlocked);
            _star.gameObject.SetActive(!unlocked);
            _threshold.gameObject.SetActive(!unlocked);
            _threshold.text = world.requiredStars.ToString();
            _milestoneBg.rectTransform.sizeDelta = new Vector2((unlocked ? 92f : 76f) * L0UI.Scale, 26f * L0UI.Scale);

            _cover.color = unlocked ? Color.white : new Color(0.86f, 0.86f, 0.86f, 0.78f);
            L0UI.SetSprite(_border, isNext ? "png.outer.card_frame_gold" : "png.outer.card_frame");
            _border.type = Image.Type.Sliced;
            _border.preserveAspect = false;
            _border.color = Color.white;
            if (_shadow != null) _shadow.gameObject.SetActive(false);

            var btn = GetComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                if (!unlocked)
                {
                    _lock.rectTransform.DOKill();
                    _lock.rectTransform.DOShakeAnchorPos(0.42f, new Vector2(10f, 0f), 14, 90f, false, true);
                    int remaining = world.requiredStars - totalStars;
                    if (remaining > 0) _ctx.Audio?.PlayVoice("roadmap_lock_" + Mathf.Min(remaining, 160));
                    int left = Mathf.Max(0, world.requiredStars - totalStars);
                    _ctx.Say(_ctx.Text("Needs " + left + (left == 1 ? " more star" : " more stars"), "还差 " + left + " 颗星"));
                    return;
                }
                onClick?.Invoke();
            });
        }

        public void PlayIntro(float delay)
        {
            var cg = GetComponent<CanvasGroup>();
            if (cg == null) cg = gameObject.GetOrAdd<CanvasGroup>();
            cg.alpha = 0f;
            transform.localScale = Vector3.one * 0.92f;
            var seq = DOTween.Sequence();
            seq.AppendInterval(delay);
            seq.Append(cg.DOFade(1f, 0.22f));
            seq.Join(transform.DOScale(1f, 0.28f).SetEase(Ease.OutBack));
        }
    }
}
