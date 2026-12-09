using DG.Tweening;
using TMPro;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0StoryTile : MonoBehaviour
    {
        private L0DemoContext _ctx;
        private RawImage _art;
        private Image _border;
        private Image _overlay;
        private Graphic _check;
        private Image _starBg;
        private Graphic _star;
        private Image _goBg;
        private Graphic _goIcon;
        private Image _lockBg;
        private TextMeshProUGUI _lockText;
        private Graphic _lockIcon;
        private Graphic _lockStar;
        private TextMeshProUGUI _number;
        private Image _numberBg;
        private TextMeshProUGUI _title;
        private Image _titleBg;
        private RectTransform _root;
        private Tween _pulse;
        private Vector2 _artSize;

        public static L0StoryTile Create(Transform parent, float x, float y, float w, float h, L0DemoContext ctx)
        {
            var rt = L0UI.Node(parent, "StoryTile", x, y, w, h);
            var tile = rt.gameObject.GetOrAdd<L0StoryTile>();
            tile._ctx = ctx;
            tile._root = rt;

            tile._border = L0UI.MakeImage(L0UI.Local(rt, "Border", -12f, -12f, w + 24f, h + 24f), Color.white, "png.outer.card_frame", true);
            var inner = L0UI.Local(rt, "Inner", 2f, 2f, w - 4f, h - 4f);
            L0UI.MakeImage(inner, Color.white, "ui.rounded.16", true);
            var innerMask = inner.gameObject.GetOrAdd<Mask>();
            innerMask.showMaskGraphic = false;
            var artRt = L0UI.LocalFull(inner, "Art");
            tile._art = artRt.gameObject.GetOrAdd<RawImage>();
            artRt.gameObject.GetOrAdd<L0CoverImage>();
            tile._art.raycastTarget = false;
            tile._artSize = new Vector2(w - 4f, h - 4f);

            tile._overlay = L0UI.LFullImg(rt, "StateOverlay", new Color(1f, 0.996f, 0.94f, 0f));
            tile._check = L0UI.LSvg(rt, "DoneSpark", w - 31f, 12f, 18f, 18f, L0Colors.GoldBright, "ui.icon.star_filled", false, true);

            tile._numberBg = L0UI.LImg(rt, "NumberBg", 8.7f, 8.6f, 21.4f, 15.3f, new Color(1f, 0.984f, 0.929f, 0.93f), "ui.rounded.8", true);
            tile._number = L0UI.LTxt(rt, "Number", "01", 8.7f, 8.6f, 21.4f, 15.3f, 9.2f, L0Colors.Hex("#7c8f70"), TextAlignmentOptions.Center, true);

            tile._starBg = L0UI.LImg(rt, "StarBg", w - 35.8f, 8.6f, 27.1f, 27.1f, L0Colors.Hex("#fffdf2"), "ui.rounded.48", true);
            tile._star = L0UI.LSvg(rt, "Star", w - 32.75f, 11.65f, 21f, 21f, L0Colors.GoldBright, "ui.icon.star", false, true);

            tile._titleBg = L0UI.LImg(rt, "TitleBg", 8.7f, h - 33.0f, 244.7f, 24.8f, new Color(1f, 0.984f, 0.929f, 0.96f), "ui.rounded.8", true);
            tile._title = L0UI.LTxt(rt, "Title", "", 13.7f, h - 33.0f, 236f, 24.8f, 12.5f, L0Colors.Ink, TextAlignmentOptions.Left, true, false);

            tile._goBg = L0UI.LImg(rt, "GoBg", w - 36.8f, h - 34.6f, 27.6f, 27.6f, L0Colors.Hex("#7a956a"), "ui.rounded.48", true);
            tile._goIcon = L0UI.LSvg(rt, "GoIcon", w - 30f, h - 27.8f, 14f, 14f, L0Colors.Paper, "ui.icon.play", false, true);

            tile._lockBg = L0UI.MakeImage(L0UI.Local(rt, "LockBg", w - 91f, 7f, 82f, 32f), Color.white, "png.outer.lock_pill", true);
            tile._lockIcon = L0UI.LSvg(tile._lockBg.transform, "Lock", 7f, 7f, 16f, 16f, L0Colors.Hex("#879b74"), "ui.icon.lock", false, true);
            tile._lockStar = L0UI.LSvg(tile._lockBg.transform, "Star", 27f, 7f, 16f, 16f, L0Colors.GoldBright, "ui.icon.star", false, true);
            tile._lockText = L0UI.LTxt(tile._lockBg.transform, "Count", "8", 46f, 2f, 30f, 26f, 15f, L0Colors.Hex("#879b74"), TextAlignmentOptions.Left, true);

            L0UI.MakeButton(rt, tile._border, null);
            rt.gameObject.GetOrAdd<L0TapRipple>();
            return tile;
        }

        public void SetData(L0StoryDef story, int number, L0TileState state, int threshold, System.Action onClick, RuntimeAnimatorController currentAnimator = null, string titleOverride = null)
        {
            _number.text = number.ToString("00");
            _title.text = string.IsNullOrEmpty(titleOverride) ? story.title : titleOverride;
            var sprite = _ctx.Sprite(story.artKey);
            if (sprite != null) _art.GetComponent<L0CoverImage>().Set(sprite.texture, 0.2f, _artSize);

            bool done = state == L0TileState.Done;
            bool current = state == L0TileState.Current;
            bool locked = state == L0TileState.Locked;
            bool future = state == L0TileState.Future;
            bool preview = state == L0TileState.Preview;

            bool veiled = locked || future || preview;
            _overlay.gameObject.SetActive(done || veiled);
            _overlay.color = done ? new Color(1f, 0.96f, 0.76f, 0.10f) : new Color(1f, 0.996f, 0.94f, veiled ? 0.38f : 0f);
            _check.gameObject.SetActive(false);
            L0UI.SetSprite(_border, current ? "png.outer.card_frame_gold" : "png.outer.card_frame");
            _border.type = Image.Type.Sliced;
            _border.preserveAspect = false;
            _border.color = Color.white;
            _titleBg.gameObject.SetActive(true);
            _title.color = L0Colors.Ink;
            _number.color = L0Colors.Hex("#7c8f70");
            _numberBg.color = new Color(1f, 0.984f, 0.929f, 0.93f);

            _starBg.gameObject.SetActive(!locked);
            _star.gameObject.SetActive(!locked);
            L0UI.SetIcon(_star, done ? "ui.icon.star_filled" : "ui.icon.star");
            _star.color = done ? L0Colors.GoldBright : L0Colors.Hex("#c5b070");

            _goBg.gameObject.SetActive(!locked);
            _goBg.color = done ? new Color(0.255f, 0.396f, 0.306f, 0.6f)
                         : (future ? new Color(0.64f, 0.69f, 0.58f, 1f) : L0Colors.Hex("#7a956a"));
            L0UI.SetIcon(_goIcon, done ? "ui.icon.replay" : (future ? "ui.icon.lock" : "ui.icon.play"));
            _goIcon.gameObject.SetActive(!locked);

            _lockBg.gameObject.SetActive(locked);
            _lockText.text = threshold.ToString();
            _lockIcon.gameObject.SetActive(locked);
            _lockStar.gameObject.SetActive(locked);

            if (preview) _art.color = new Color(0.72f, 0.72f, 0.72f, 0.9f);
            else if (locked || future) _art.color = new Color(0.85f, 0.85f, 0.85f, 0.75f);
            else _art.color = Color.white;

            var btn = GetComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                if (locked || future) Shake();
                if (done) _goIcon.transform.DORotate(new Vector3(0f, 0f, -360f), 0.45f, RotateMode.FastBeyond360).SetEase(Ease.OutCubic);
                onClick?.Invoke();
            });

            _pulse?.Kill();
            var animator = GetComponent<Animator>();
            if (current && currentAnimator != null)
            {
                L0Anim.Play(gameObject, currentAnimator);
            }
            else
            {
                if (animator != null) { animator.enabled = false; animator.runtimeAnimatorController = null; }
                transform.localScale = Vector3.one;
            }

            _check.transform.localScale = Vector3.one;
            _check.transform.localRotation = Quaternion.identity;
        }

        public void Shake()
        {
            _root.DOKill();
            _root.DOShakeAnchorPos(0.4f, new Vector2(10f, 0f), 14, 90f, false, true);
        }
    }
}
