using DG.Tweening;
using TMPro;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0GameTile : MonoBehaviour
    {
        private L0DemoContext _ctx;
        private RawImage _art;
        private SVGImage _vectorArt;
        private Image _htmlArt;
        private TextMeshProUGUI _title;
        private Image _titleBg;
        private Image _goBg;
        private Image _newBadge;
        private TextMeshProUGUI _record;
        private SVGImage _starOutline;
        private Image _starFilled;
        private Image _lockBg;
        private TextMeshProUGUI _lockText;
        private RectTransform _root;
        private bool _locked;
        private Vector2 _artSize;

        public static L0GameTile Create(Transform parent, float x, float y, float w, float h, L0DemoContext ctx)
        {
            var rt = L0UI.Local(parent, "GameTile", x, y, w, h);
            var tile = rt.gameObject.GetOrAdd<L0GameTile>();
            tile._ctx = ctx;
            tile._root = rt;

            var bg = L0UI.MakeImage(L0UI.Local(rt, "Bg", -12f, -12f, w + 24f, h + 24f), Color.white, "png.outer.card_frame", true);
            var maskRoot = L0UI.Local(rt, "Mask", 2f, 2f, w - 4f, h - 4f);
            L0UI.MakeImage(maskRoot, Color.white, "ui.rounded.16", true);
            var artMask = maskRoot.gameObject.GetOrAdd<Mask>();
            artMask.showMaskGraphic = false;
            var artRt = L0UI.LocalFull(maskRoot, "Art");
            tile._art = artRt.gameObject.GetOrAdd<RawImage>();
            artRt.gameObject.GetOrAdd<L0CoverImage>();
            tile._art.raycastTarget = false;
            var vectorRt = L0UI.LocalFull(artRt, "Vector");
            tile._vectorArt = vectorRt.gameObject.GetOrAdd<SVGImage>();
            tile._vectorArt.raycastTarget = false;
            tile._vectorArt.preserveAspect = true;
            tile._vectorArt.enabled = false;
            var htmlRt = L0UI.LocalFull(artRt, "HtmlArt");
            tile._htmlArt = htmlRt.gameObject.GetOrAdd<Image>();
            tile._htmlArt.raycastTarget = false;
            tile._htmlArt.preserveAspect = true;
            tile._htmlArt.enabled = false;
            tile._artSize = new Vector2(w, h);

            tile._newBadge = L0UI.LImg(rt, "New", 8f, 8f, 25f, 19f, L0Colors.Hex("#f4c46d"), "ui.rounded.8", true);
            L0UI.LTxt(tile._newBadge.transform, "Label", "NEW", 0f, 0f, 25f, 19f, 7f, L0Colors.Hex("#6c5025"), TextAlignmentOptions.Center, true, false);
            tile._starOutline = L0UI.LocalSvg(rt, "StarOutline", 179f, 9f, 24f, 24f, "vec.icon.star", L0Colors.Hex("#c59c58"));
            tile._starFilled = L0UI.LImg(rt, "StarFilled", 179f, 9f, 24f, 24f, Color.white, "ui.star", false, true);

            tile._titleBg = L0UI.LImg(rt, "TitleBg", 6f, h - 34f, w - 42f, 28f, new Color(1f, 0.984f, 0.929f, 0.0f), "ui.rounded.8", true);
            tile._title = L0UI.LTxt(rt, "Title", "", 11.2f, 127f, 171f, 16f, 12.5f, L0Colors.Ink, TextAlignmentOptions.Left, true, false);
            tile._record = L0UI.LTxt(rt, "Record", "", 11.2f, 142f, w - 44f, 14f, 9f, L0Colors.Hex("#617758"), TextAlignmentOptions.Left, false, false);

            tile._goBg = L0UI.LImg(rt, "GoBg", w - 33f, h - 33f, 23f, 23f, L0Colors.Hex("#7a956a"), "ui.rounded.48", true);
            L0UI.LSvg(tile._goBg.transform, "Icon", 5f, 5f, 13f, 13f, L0Colors.Paper, "ui.icon.play", false, true);

            tile._lockBg = L0UI.MakeImage(L0UI.Local(rt, "LockBg", w - 61f, 6f, 56f, 25f), Color.white, "png.outer.lock_pill", true);
            L0UI.LSvg(tile._lockBg.transform, "Lock", 7f, 6.5f, 12f, 12f, L0Colors.Hex("#879b74"), "ui.icon.lock", false, true);
            L0UI.LSvg(tile._lockBg.transform, "Star", 21f, 6.2f, 12.3f, 12.3f, L0Colors.Hex("#dfb53b"), "ui.icon.star_filled", false, true);
            tile._lockText = L0UI.LTxt(tile._lockBg.transform, "Count", "3", 36f, 0f, 18f, 25f, 11.3f, L0Colors.Hex("#879b74"), TextAlignmentOptions.Left, true);

            L0UI.MakeButton(rt, bg, null);
            rt.gameObject.GetOrAdd<L0TapRipple>();
            L0Anim.Play(tile._newBadge.gameObject, ctx.Config != null ? ctx.Config.animators?.newBadgePulse : null);
            return tile;
        }

        public void SetData(L0GameDef game, bool locked, int threshold, System.Action onClick,
                            int practiceDone = 0, int practiceTotal = 0, bool completed = false, float bestSeconds = -1f,
                            int bestScore = -1, int attempts = 0, string titleOverride = null)
        {
            _locked = locked;
            _vectorArt.enabled = false;
            _art.enabled = false;
            L0UI.SetPng(_htmlArt, "png.cover." + game.id);
            _title.text = string.IsNullOrEmpty(titleOverride) ? game.title : titleOverride;
            bool en = _ctx != null && _ctx.IsEnglish;
            string record = bestScore >= 0 ? bestScore + " pts" :
                bestSeconds >= 0f ? bestSeconds.ToString("0.0") + "s" :
                completed ? (en ? "Complete" : "已完成") : (en ? "Practice " : "练习 ") + practiceDone + " / " + Mathf.Max(1, practiceTotal);
            _record.text = attempts > 0 ? record + " · " + attempts + (en ? "×" : "次") : record;
            _starOutline.gameObject.SetActive(!locked && !completed);
            _starFilled.gameObject.SetActive(!locked && completed);
            _newBadge.gameObject.SetActive(!locked && !completed && practiceDone == 0);
            if (!locked && !completed && practiceDone == 0)
            {
                _newBadge.transform.localScale = Vector3.one * 0.6f;
                _newBadge.transform.DOScale(1.1f, 0.18f).OnComplete(() => _newBadge.transform.DOScale(1f, 0.12f));
            }
            _lockBg.gameObject.SetActive(locked);
            _lockText.text = threshold.ToString();
            _titleBg.gameObject.SetActive(!locked);
            _record.gameObject.SetActive(!locked);
            _goBg.gameObject.SetActive(!locked);
            _art.color = locked ? new Color(0.85f, 0.85f, 0.85f, 0.7f) : Color.white;
            _vectorArt.color = _art.color;
            _htmlArt.color = _art.color;
            _title.color = locked ? L0Colors.Hex("#829582") : L0Colors.Ink;
            _record.color = completed ? L0Colors.Hex("#8a6d25") : L0Colors.Hex("#617758");

            var btn = GetComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                if (_locked)
                {
                    _root.DOShakeAnchorPos(0.4f, new Vector2(9f, 0f), 14, 90f, false, true);
                }
                onClick?.Invoke();
            });
        }
    }
}
