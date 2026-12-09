using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0WordAlbumScreen : L0ScreenBase
    {
        public override L0Screen Id => L0Screen.Album;

        private L0DemoContext _ctx;
        private RectTransform _root;
        private L0AlbumSlot[] _slots = new L0AlbumSlot[8];
        private TextMeshProUGUI _pageLabel;
        private TextMeshProUGUI _title;
        private TextMeshProUGUI _count;
        private TextMeshProUGUI _totalCount;
        private TextMeshProUGUI _pocketCount;
        private GameObject _pocketBadge;
        private Button _pageLeft;
        private Button _pageRight;
        private bool _turning;

        private RectTransform _gridRoot;
        private CanvasGroup _gridGroup;

        private RectTransform _focus;
        private CanvasGroup _focusGroup;
        private RectTransform _cardTurner;
        private RectTransform _front;
        private RectTransform _back;
        private RawImage _frontArt;
        private TextMeshProUGUI _frontLabel;
        private TextMeshProUGUI _backWord;
        private TextMeshProUGUI _backZh;
        private TextMeshProUGUI _flipLabel;
        private TextMeshProUGUI _placeLabel;
        private TextMeshProUGUI _backIpa;
        private Button _place;
        private bool _flipped;
        private L0WordDef _focusWord;
        private Vector2 _cardBase;

        private static readonly float[] SlotX = { 114.7f, 296.7f, 557.6f, 739.6f };
        private static readonly float[] SlotY = { 163.8f, 401.4f };
        private static readonly int[] SlotCol = { 0, 1, 0, 1, 2, 3, 2, 3 };
        private static readonly int[] SlotRow = { 0, 0, 1, 1, 0, 0, 1, 1 };

        public override void Build(L0DemoContext ctx)
        {
            _ctx = ctx;
            _root = (RectTransform)transform;

            L0UI.FullImg(_root, "Paper", Color.white, "ui.paper");

            var back = L0UI.Btn(_root, "Back", 41f, 23.5f, 65.5f, 65.5f, Color.white, 32, "png.outer.back_circle", () => _ctx.Router.Show(L0Screen.Library));
            L0UI.LSvg(back.transform, "Icon", 20f, 20f, 25f, 25f, L0Colors.Hex("#6f6544"), "ui.icon.back", false, true);

            _title = L0UI.Txt(_root, "Title", "My Cards", 121.8f, 33.2f, 400f, 46.2f, 35.8f, L0Colors.Hex("#36594b"), TextAlignmentOptions.Left, true, false);

            var countBg = L0UI.MakeImage(L0UI.Node(_root, "CountBg", 838.7f, 23.5f, 144.4f, 65.5f), Color.white, "png.outer.stat_pill", true);
            L0UI.LImg(countBg.transform, "Icon", 16.8f, 12.3f, 41f, 41f, Color.white, "ui.card.stack", false, true);
            _count = L0UI.LTxt(countBg.transform, "Count", "0", 67f, 8f, 38f, 50f, 28f, L0Colors.Hex("#4b5b35"), TextAlignmentOptions.Left, true);
            _totalCount = L0UI.LTxt(countBg.transform, "Total", "/ 24", 101f, 14f, 50f, 42f, 18f, L0Colors.Hex("#6e7657"), TextAlignmentOptions.Left, false);

            L0UI.Img(_root, "Book", 61.4f, 122.9f, 901.1f, 563.2f, Color.white, "ui.book.open", false, false);

            _gridRoot = L0UI.Full(_root, "GridRoot");
            _gridGroup = _gridRoot.gameObject.GetOrAdd<CanvasGroup>();
            for (int i = 0; i < 8; i++)
                _slots[i] = L0AlbumSlot.Create(_gridRoot, SlotX[SlotCol[i]], SlotY[SlotRow[i]], 169.7f, 213f, ctx);

            _pageLeft = L0UI.Btn(_root, "PageLeft", 8.2f, 389.1f, 48.1f, 65.5f, Color.white, 20, "png.outer.page_tab_left", () => TurnPage(-1));
            L0UI.LSvg(_pageLeft.transform, "Icon", 16f, 22f, 20f, 20f, L0Colors.Hex("#879263"), "ui.icon.arrow_left", false, true);
            _pageRight = L0UI.Btn(_root, "PageRight", 967.7f, 389.1f, 48.1f, 65.5f, Color.white, 20, "png.outer.page_tab_right", () => TurnPage(1));
            L0UI.LSvg(_pageRight.transform, "Icon", 12f, 22f, 20f, 20f, L0Colors.Hex("#879263"), "ui.icon.arrow_right", false, true);
            _pageLeft.gameObject.GetOrAdd<CanvasGroup>();
            _pageRight.gameObject.GetOrAdd<CanvasGroup>();

            _pageLabel = L0UI.Txt(_root, "PageLabel", "朋友与日常 1 / 4", 828.6f, 711.1f, 150f, 23.1f, 15.36f, L0Colors.Hex("#879263"), TextAlignmentOptions.Left, false, false);

            var pocket = L0UI.Btn(_root, "Pocket", 430f, 670f, 164f, 80f, new Color(1, 1, 1, 0.01f), 16, null, OpenPocket);
            pocket.gameObject.GetOrAdd<L0TapRipple>();
            L0UI.FullImg(pocket.transform, "Art", Color.white, "ui.card.pocket", false);
            var badge = L0UI.LImg(pocket.transform, "Badge", 118f, 8f, 32f, 32f, L0Colors.Hex("#f4c46d"), "ui.rounded.48", true);
            _pocketBadge = badge.gameObject;
            _pocketCount = L0UI.LTxt(badge.transform, "Count", "0", 0f, 0f, 32f, 32f, 16f, L0Colors.Hex("#6c5025"), TextAlignmentOptions.Center, true);

            BuildFocus();
        }

        private void BuildFocus()
        {
            _focus = L0UI.Full(_root, "Focus");
            _focusGroup = _focus.gameObject.GetOrAdd<CanvasGroup>();
            var dim = L0UI.FullImg(_focus, "Dim", new Color(0.14f, 0.19f, 0.13f, 0.55f));
            dim.raycastTarget = true;
            var close = L0UI.Btn(_focus, "Close", 940f, 80f, 44f, 44f, new Color(1f, 0.97f, 0.88f, 0.95f), 22, "ui.rounded.48", CloseFocus);
            L0UI.LSvg(close.transform, "Icon", 11f, 11f, 22f, 22f, L0Colors.Hex("#4b5b35"), "ui.icon.close", false, true);

            _cardTurner = L0UI.Node(_focus, "Card", 342f, 120f, 340f, 426f);
            _cardBase = _cardTurner.anchoredPosition;
            var shadow = L0UI.Full(_cardTurner, "Shadow");
            shadow.anchoredPosition = new Vector2(0f, -14f);
            var simg = shadow.gameObject.GetOrAdd<Image>();
            simg.sprite = _ctx.Sprite("ui.rounded.24");
            simg.type = Image.Type.Sliced;
            simg.color = new Color(0f, 0f, 0f, 0.22f);
            simg.raycastTarget = false;
            shadow.SetAsFirstSibling();

            _front = L0UI.Full(_cardTurner, "Front");
            L0UI.FullImg(_front, "Bg", L0Colors.Hex("#fff3d8"), "ui.rounded.24");
            var art = L0UI.Local(_front, "Art", 12f, 12f, 316f, 316f);
            var artRt = L0UI.LocalFull(art, "Art");
            _frontArt = artRt.gameObject.GetOrAdd<RawImage>();
            artRt.gameObject.GetOrAdd<L0SheetImage>();
            _frontArt.raycastTarget = false;
            _frontLabel = L0UI.LTxt(_front, "Label", "sleep", 12f, 344f, 316f, 52f, 24f, L0Colors.Ink, TextAlignmentOptions.Center, true, false);

            _back = L0UI.Full(_cardTurner, "Back");
            L0UI.FullImg(_back, "Bg", L0Colors.Hex("#fff3d8"), "ui.rounded.24");
            _backWord = L0UI.LTxt(_back, "Word", "sleep", 20f, 40f, 300f, 70f, 40f, L0Colors.Ink, TextAlignmentOptions.Center, true, false);
            _backZh = L0UI.LTxt(_back, "Zh", "睡觉", 20f, 130f, 300f, 60f, 24f, L0Colors.Muted, TextAlignmentOptions.Center, false, false);
            _backIpa = L0UI.LTxt(_back, "Ipa", "/sliːp/", 20f, 200f, 300f, 40f, 18f, L0Colors.Hex("#8b8968"), TextAlignmentOptions.Center, false, false);

            var flip = L0UI.Btn(_focus, "Flip", 430f, 590f, 160f, 48f, L0Colors.Hex("#7a9467"), 18, "ui.rounded.18", FlipCard);
            _flipLabel = L0UI.LTxt(flip.transform, "Label", "翻面", 0f, 0f, 160f, 48f, 18f, L0Colors.Paper, TextAlignmentOptions.Center, true, false);

            _place = L0UI.Btn(_focus, "Place", 620f, 590f, 160f, 48f, L0Colors.Hex("#b28736"), 18, "ui.rounded.18", PlaceCard);
            _placeLabel = L0UI.LTxt(_place.transform, "Label", "归位", 0f, 0f, 160f, 48f, 18f, L0Colors.Paper, TextAlignmentOptions.Center, true, false);

            _focus.gameObject.SetActive(false);
        }

        public override void OnShow()
        {
            _turning = false;
            _gridRoot.anchoredPosition = Vector2.zero;
            _gridGroup.alpha = 1f;
            _focus.gameObject.SetActive(false);
            Refresh();
        }

        public override void OnHide()
        {
            _gridRoot.DOKill();
            _gridGroup.DOKill();
            _turning = false;
        }

        private void Refresh()
        {
            var st = _ctx.State;
            int page = Mathf.Clamp(st.albumPage, 0, L0Data.AlbumPageCount - 1);
            for (int i = 0; i < 8; i++)
            {
                int wordIndex = page * 8 + i;
                var word = wordIndex < L0Data.Words.Length ? L0Data.Words[wordIndex] : null;
                bool placed = word != null && st.PlacedWord(word.id);
                _slots[i].SetData(word, placed, () =>
                {
                    if (placed) OpenFocus(word, false);
                    else if (word != null && st.OwnsWord(word.id)) OpenFocus(word, true);
                });
            }
            string[] zhThemes = { "朋友与日常", "动作与位置", "自然与方位", "游戏与动作" };
            string[] enThemes = { "Friends & Daily", "Moves & Places", "Nature & Position", "Play & Motion" };
            int themeIndex = Mathf.Clamp(page, 0, zhThemes.Length - 1);
            string theme = _ctx.IsEnglish ? enThemes[themeIndex] : zhThemes[themeIndex];
            _pageLabel.text = theme + "  " + (page + 1) + " / " + L0Data.AlbumPageCount;
            if (_title != null) _title.text = _ctx.Text("My Cards", "单词本");
            _count.text = st.ActiveCollectedWordCount().ToString();
            _totalCount.text = "/ " + L0Data.Words.Length;
            int unplaced = st.ActiveUnplacedWordCount();
            _pocketCount.text = unplaced.ToString();
            _pocketBadge.SetActive(unplaced > 0);
            _pageLeft.interactable = page > 0 && !_turning;
            _pageRight.interactable = page < L0Data.AlbumPageCount - 1 && !_turning;
            _pageLeft.GetComponent<CanvasGroup>().alpha = page > 0 ? 1f : 0.35f;
            _pageRight.GetComponent<CanvasGroup>().alpha = page < L0Data.AlbumPageCount - 1 ? 1f : 0.35f;
        }

        private void TurnPage(int delta)
        {
            var st = _ctx.State;
            int target = Mathf.Clamp(st.albumPage + delta, 0, L0Data.AlbumPageCount - 1);
            if (_turning || target == st.albumPage) return;
            _turning = true;
            _pageLeft.interactable = false;
            _pageRight.interactable = false;
            _gridRoot.DOKill();
            _gridGroup.DOKill();
            _gridGroup.DOFade(0f, 0.12f);
            _gridRoot.DOAnchorPos(new Vector2(-30f * delta * L0UI.Scale, 0f), 0.12f).OnComplete(() =>
            {
                st.albumPage = target;
                _ctx.Save();
                Refresh();
                _gridRoot.anchoredPosition = new Vector2(30f * delta * L0UI.Scale, 0f);
                _gridGroup.DOFade(1f, 0.18f);
                _gridRoot.DOAnchorPos(Vector2.zero, 0.2f).SetEase(Ease.OutQuad).OnComplete(() =>
                {
                    _turning = false;
                    Refresh();
                });
            });
            _ctx.Audio?.PlaySfx("page");
        }

        private L0AlbumSlot SlotFor(L0WordDef word)
        {
            if (word == null) return null;
            foreach (var s in _slots) if (s.Word != null && s.Word.id == word.id) return s;
            return null;
        }

        private Vector2 ToLocal(RectTransform space, RectTransform target)
        {
            if (target == null) return Vector2.zero;
            var canvas = space.GetComponentInParent<Canvas>();
            Vector3 world = target.TransformPoint(target.rect.center);
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(canvas != null ? canvas.worldCamera : null, world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screen, canvas != null ? canvas.worldCamera : null, out var local);
            return local;
        }

        private void OpenPocket()
        {
            var st = _ctx.State;
            foreach (var w in L0Data.Words)
            {
                if (st.OwnsWord(w.id) && !st.PlacedWord(w.id))
                {
                    OpenFocus(w, true);
                    return;
                }
            }
            _ctx.Say(st.ActiveCollectedWordCount() == 0 ? _ctx.Text("No cards collected yet", "还没有收集到单词卡") : _ctx.Text("All cards placed", "所有卡片都已归位"));
        }

        private void OpenFocus(L0WordDef word, bool placeMode)
        {
            if (word.page != _ctx.State.albumPage)
            {
                _ctx.State.albumPage = word.page;
                Refresh();
            }
            _focusWord = word;
            _flipped = false;
            _cardTurner.DOKill();
            _cardTurner.localRotation = Quaternion.identity;
            _front.gameObject.SetActive(true);
            _back.gameObject.SetActive(false);
            _focus.gameObject.SetActive(true);
            _focus.SetAsLastSibling();
            _focusGroup.DOKill();
            _focusGroup.alpha = 0f;
            _focusGroup.DOFade(1f, 0.18f);
            _place.gameObject.SetActive(placeMode);

            var slot = SlotFor(word);
            var pocket = _root.Find("Pocket") as RectTransform;
            Vector2 start = slot != null ? ToLocal(_focus, slot.Rect)
                           : (pocket != null ? ToLocal(_focus, pocket) : _cardBase);
            L0Fx.Fly(_cardTurner, start, _cardBase, 0.45f, 1f, 0.38f);

            var sprite = _ctx.Sprite(word.sheetKey);
            if (sprite != null)
            {
                int cols = word.frameCount == 6 ? 3 : 2;
                _frontArt.GetComponent<L0SheetImage>().Set(sprite.texture, cols, 2, word.posterFrame);
            }
            _frontLabel.text = word.id;
            _backWord.text = word.id;
            _backZh.text = word.zh;
            _backZh.gameObject.SetActive(!_ctx.IsEnglish);
            _flipLabel.text = _ctx.Text("Flip", "翻面");
            _placeLabel.text = _ctx.Text("Place", "归位");
            _backIpa.text = word.ipa;
            _ctx.Audio?.PlayVoice(word.id + "_en");
        }

        private void FlipCard()
        {
            _flipped = !_flipped;
            L0Fx.Flip(_cardTurner, _front.gameObject, _back.gameObject, _flipped, 0.3f);
            _ctx.Audio?.PlaySfx("page");
        }

        private void PlaceCard()
        {
            if (_focusWord == null) return;
            var word = _focusWord;
            var slot = SlotFor(word);
            Vector2 target = slot != null ? ToLocal(_focus, slot.Rect) : _cardBase;
            Vector2 burst = slot != null ? ToLocal(_root, slot.Rect) : Vector2.zero;
            L0Fx.Fly(_cardTurner, _cardTurner.anchoredPosition, target, 1f, 0.45f, 0.34f, () =>
            {
                var st = _ctx.State;
                if (!st.placedWords.Contains(word.id)) st.placedWords.Add(word.id);
                _ctx.Save();
                CloseFocus(true);
                Refresh();
                _ctx.Audio?.PlaySfx("success");
                if (slot != null)
                {
                    slot.Flash();
                    L0Fx.GoldBurst(_root, burst, 10);
                }
            });
        }

        private void CloseFocus() => CloseFocus(false);

        private void CloseFocus(bool instant)
        {
            if (instant)
            {
                _focus.gameObject.SetActive(false);
            }
            else
            {
                _focusGroup.DOKill();
                _focusGroup.DOFade(0f, 0.16f).OnComplete(() => _focus.gameObject.SetActive(false));
            }
            _ctx.Audio?.PlaySfx("page");
        }
    }
}
