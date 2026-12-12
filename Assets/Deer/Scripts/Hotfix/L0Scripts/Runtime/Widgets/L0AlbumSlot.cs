using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0AlbumSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private L0DemoContext _ctx;
        private RectTransform _root;
        private Image _dashed;
        private RawImage _silhouette;
        private RectTransform _card;
        private RawImage _cardArt;
        private TextMeshProUGUI _cardLabel;
        private L0WordDef _word;
        private bool _placed;

        public L0WordDef Word => _word;
        public bool Placed => _placed;
        public RectTransform Rect => _root;

        public static L0AlbumSlot Create(Transform parent, float x, float y, float w, float h, L0DemoContext ctx)
        {
            var rt = L0UI.Node(parent, "AlbumSlot", x, y, w, h);
            var slot = rt.gameObject.GetOrAdd<L0AlbumSlot>();
            slot._ctx = ctx;
            slot._root = rt;

            slot._dashed = L0UI.LFullImg(rt, "Dashed", L0Colors.Hex("#c8b98f"), "ui.dashed.15");
            slot._dashed.type = Image.Type.Sliced;

            var sil = L0UI.Local(rt, "Silhouette", w * 0.09f, h * 0.11f, w * 0.82f, h * 0.78f);
            var silArt = L0UI.LocalFull(sil, "Art");
            slot._silhouette = silArt.gameObject.GetOrAdd<RawImage>();
            silArt.gameObject.GetOrAdd<L0SheetImage>();
            slot._silhouette.color = new Color(0f, 0f, 0f, 0.11f);
            slot._silhouette.raycastTarget = false;

            slot._card = L0UI.Local(rt, "Card", 4f, 4f, w - 8f, h - 8f);
            L0UI.LFullImg(slot._card, "Bg", L0Colors.Hex("#fff3d8"), "ui.rounded.16");
            var cardArt = L0UI.Local(slot._card, "Art", 6f, 6f, w - 20f, h - 40f);
            var cardArtRt = L0UI.LocalFull(cardArt, "Art");
            slot._cardArt = cardArtRt.gameObject.GetOrAdd<RawImage>();
            cardArtRt.gameObject.GetOrAdd<L0SheetImage>();
            slot._cardArt.raycastTarget = false;
            slot._cardLabel = L0UI.LTxt(slot._card, "Label", "", 8f, h - 36f, w - 24f, 28f, 13f, L0Colors.Ink, TextAlignmentOptions.Center, true, false);

            var btn = rt.gameObject.GetOrAdd<UIButtonSuper>();
            btn.targetGraphic = slot._dashed;
            btn.transition = Selectable.Transition.None;
            rt.gameObject.GetOrAdd<L0ButtonFeel>();
            rt.gameObject.GetOrAdd<L0TapRipple>();
            return slot;
        }

        public void SetData(L0WordDef word, bool placed, System.Action onClick)
        {
            _word = word;
            _placed = placed;
            _silhouette.gameObject.SetActive(!placed);
            _card.gameObject.SetActive(placed);

            var sprite = word != null ? _ctx.Sprite(word.sheetKey) : null;
            if (sprite != null)
            {
                int cols = word.frameCount == 6 ? 3 : 2;
                int rows = 2;
                _silhouette.GetComponent<L0SheetImage>().Set(sprite.texture, cols, rows, word.posterFrame);
                _cardArt.GetComponent<L0SheetImage>().Set(sprite.texture, cols, rows, word.posterFrame);
            }
            _cardLabel.text = word != null ? word.id : "";
            _card.localRotation = Quaternion.Euler(0f, 0f, placed ? -0.7f : 0f);
            _card.localScale = Vector3.one;

            var btn = GetComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => onClick?.Invoke());
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!_placed) return;
            _card.DOKill();
            _card.DOScale(1.04f, 0.15f).SetEase(Ease.OutQuad);
            _card.DORotate(new Vector3(0f, 0f, 0.8f), 0.15f).SetEase(Ease.OutQuad);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (!_placed) return;
            _card.DOKill();
            _card.DOScale(1f, 0.15f).SetEase(Ease.OutQuad);
            _card.DORotate(new Vector3(0f, 0f, -0.7f), 0.15f).SetEase(Ease.OutQuad);
        }

        public void Flash()
        {
            _card.localScale = Vector3.one * 1.055f;
            _card.DOScale(1f, 0.42f).SetEase(Ease.OutBack);
        }
    }
}
