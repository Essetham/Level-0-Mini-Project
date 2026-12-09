using System.Collections;
using DG.Tweening;
using TMPro;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0GameDessert : L0ArcadeGameBase
    {
        private static readonly Color Ink = L0Colors.Hex("#533b36");
        private static readonly Color Cream = L0Colors.Hex("#fff0d3");
        private const float CargoX = 501f;
        private const float CargoY = 169f;
        private readonly System.Random _random = new System.Random();
        private readonly Button[] _answers = new Button[2];
        private readonly Image[] _answerArt = new Image[2];
        private readonly TextMeshProUGUI[] _answerText = new TextMeshProUGUI[2];
        private readonly string[] _choices = new string[2];
        private RectTransform _cargo;
        private Image _pastry;
        private Image _guest;
        private TextMeshProUGUI _cue;
        private TextMeshProUGUI _scoreText;
        private TextMeshProUGUI _timeText;
        private TextMeshProUGUI _deadlineText;
        private RectTransform _guide;
        private Image _deadlineLamp;
        private Image _rail;
        private int _order;
        private int _round;
        private int _phase;
        private int _score;
        private int _streak;
        private int _responseSeconds = 6;
        private float _responseRemaining;
        private float _elapsed;
        private float _revealRemaining;
        private bool _accepting;
        private bool _transition;

        public override string Title => "Dessert Shop";
        public override int Score => _score;

        public override void Begin(bool challenge)
        {
            Challenge = challenge;
            int completed = Ctx.State.GamePracticeCount(2);
            _order = !challenge && completed < L0ArcadeData.DessertWords.Length ? completed : 0;
            BuildUI();
            BeginOrder();
        }

        public override void DebugStep()
        {
            if (!_accepting || Paused || Stopped || FinishedOnce) return;
            string expected = L0ArcadeData.DessertWords[_order];
            Choose(_choices[0] == expected ? 0 : 1);
        }

        public override void OnSoundChanged()
        {
            if (_cue == null || Stopped || FinishedOnce) return;
            _cue.gameObject.SetActive(Ctx.State.soundMuted || _phase < 2 || _revealRemaining > 0f);
        }

        private void BuildUI()
        {
            L0UI.LFullImg(Root, "Background", L0Colors.Hex("#512c35"));
            L0UI.LImg(Root, "RailTrack", 266, 38, 492, 19, L0Colors.Hex("#7b4b4d"), "ui.rounded.12", true);
            _rail = L0UI.LImg(Root, "Rail", 266, 43, 492, 9, L0Colors.Hex("#d7a970"), "ui.rounded.8", true);
            _scoreText = L0UI.LTxt(Root, "Score", "0 / 180", 765, 34, 140, 28, 14, Cream, TextAlignmentOptions.Left, true, false);
            _timeText = L0UI.LTxt(Root, "Time", "", 112, 34, 130, 28, 14, Cream, TextAlignmentOptions.Right, true, false);
            _deadlineLamp = L0UI.LImg(Root, "DeadlineLamp", 799, 82, 29, 29, L0Colors.Hex("#aed18b"), "ui.circle");
            _deadlineText = L0UI.LTxt(Root, "Deadline", "", 832, 82, 58, 29, 16, Cream, TextAlignmentOptions.Left, true, false);
            _deadlineLamp.gameObject.SetActive(Challenge);
            _deadlineText.gameObject.SetActive(Challenge);

            L0UI.LocalSvg(Root, "Shop", 47, 130, 930, 331, "vec.dessert.shop", null, false);
            _guest = L0UI.LocalPng(Root, "Guest", 276, 197, 326, 222, "png.guest.rabbit");
            _cargo = L0UI.Local(Root, "Cargo", CargoX, CargoY, 419, 331);
            _pastry = L0UI.LocalPng(_cargo, "Pastry", 20, -3.5f, 381, 286, "png.dessert.close");

            var replay = L0UI.LBtn(Root, "Replay", 473, 467, 78, 37, L0Colors.Hex("#a47c72"), 18, "ui.rounded.48", Replay);
            L0UI.LocalSvg(replay.transform, "Icon", 25, 6, 28, 25, "vec.icon.sound", Cream);
            _cue = L0UI.LTxt(Root, "Cue", "", 338, 464, 135, 38, 18, Cream, TextAlignmentOptions.Right, true, false);
            for (int i = 0; i < 2; i++)
            {
                int choice = i;
                var bg = L0UI.LImg(Root, "Answer" + i, 205 + i * 320, 512, 294, 135,
                    L0Colors.Hex("#f5e5d7"), "ui.rounded.18", true);
                _answers[i] = L0UI.MakeButton(bg.rectTransform, bg, () => Choose(choice));
                _answerArt[i] = L0UI.LocalPng(bg.transform, "Art", 65, 6, 164, 123, "png.dessert.open");
                _answerText[i] = L0UI.LTxt(bg.transform, "Word", "", 8, 32, 278, 70, 25, Ink, TextAlignmentOptions.Center, true, false);
            }
            _guide = L0UI.Local(Root, "Guide", 0, 512, 48, 48);
            L0UI.LocalSvg(_guide, "Mark", 7, 7, 34, 34, "vec.icon.hand", L0Colors.Hex("#b27443"));
            _timeText.gameObject.SetActive(Challenge);
        }

        private void BeginOrder()
        {
            if (Stopped || FinishedOnce) return;
            if (!Challenge && _order >= L0ArcadeData.DessertWords.Length)
            {
                Finish(true, _elapsed);
                return;
            }
            _transition = true;
            _accepting = false;
            _phase = Challenge ? L0ArcadeRules.DessertPhase(_elapsed) : 0;
            _revealRemaining = 1.25f;
            _deadlineText.text = _responseSeconds.ToString();
            _deadlineLamp.color = L0Colors.Hex("#aed18b");
            string word = L0ArcadeData.DessertWords[_order];
            string other = L0ArcadeData.DessertWords[_order ^ 1];
            int pairStart = L0ArcadeRules.DessertPairStart(_order);
            _choices[0] = L0ArcadeData.DessertWords[pairStart];
            _choices[1] = L0ArcadeData.DessertWords[pairStart + 1];
            if (Challenge && _phase > 0 && _random.Next(2) == 1)
            {
                string first = _choices[0];
                _choices[0] = _choices[1];
                _choices[1] = first;
            }
            if (!Challenge)
            {
                _scoreText.text = _order + " / " + L0ArcadeData.DessertWords.Length;
                _rail.rectTransform.sizeDelta = new Vector2(492f * L0UI.Scale * _order / L0ArcadeData.DessertWords.Length, 9f * L0UI.Scale);
            }
            _guide.gameObject.SetActive(!Challenge);
            _guide.anchoredPosition = new Vector2((205f + (_choices[0] == word ? 0 : 320f) + 238f) * L0UI.Scale, -512f * L0UI.Scale);
            L0UI.SetPng(_guest, "png.guest." + L0ArcadeData.DessertGuests[_order]);
            L0UI.SetPng(_pastry, "png.dessert." + other);
            _cue.text = word.ToUpperInvariant();
            _cue.gameObject.SetActive(true);
            bool picture = _phase == 0 || (_phase == 1 && _round % 2 == 0);
            for (int i = 0; i < 2; i++)
            {
                L0UI.SetPng(_answerArt[i], "png.dessert." + _choices[i]);
                _answerArt[i].gameObject.SetActive(picture);
                _answerText[i].text = _choices[i];
                _answerText[i].gameObject.SetActive(!picture);
                _answers[i].interactable = false;
                _answerArt[i].transform.DOKill();
                _answerArt[i].transform.localRotation = Quaternion.identity;
                if (_phase == 1 && picture)
                    _answerArt[i].transform.DOLocalRotate(new Vector3(0, 0, i == 0 ? 3 : -3), .5f)
                        .SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine).SetId(this).SetLink(gameObject);
            }
            _cargo.localScale = Vector3.one;
            _cargo.anchoredPosition = new Vector2((CargoX + 205f) * L0UI.Scale, -CargoY * L0UI.Scale);
            _cargo.DOAnchorPosX(CargoX * L0UI.Scale, .45f).SetEase(Ease.OutCubic).SetId(this).SetLink(gameObject);
            PlayWord(word);
            StartCoroutine(EnableAnswers());
        }

        private IEnumerator EnableAnswers()
        {
            yield return WaitGameSeconds(.48f);
            if (Stopped || FinishedOnce) yield break;
            _responseRemaining = _responseSeconds;
            _transition = false;
            _accepting = true;
            foreach (var answer in _answers) answer.interactable = true;
        }

        private void Replay()
        {
            if (Stopped || FinishedOnce || Paused || _transition) return;
            PlayWord(L0ArcadeData.DessertWords[_order]);
            _revealRemaining = 1.25f;
            _cue.gameObject.SetActive(true);
            if (_phase == 2)
                for (int i = 0; i < 2; i++) _answerText[i].text = _choices[i];
        }

        private void Choose(int index)
        {
            if (!_accepting || Paused || Stopped || FinishedOnce) return;
            bool correct = _choices[index] == L0ArcadeData.DessertWords[_order];
            _accepting = false;
            foreach (var answer in _answers) answer.interactable = false;
            if (!correct)
            {
                Sfx("tap");
                _answers[index].transform.DOShakeRotation(.3f, new Vector3(0, 0, 6), 9, 90f)
                    .SetId(this).SetLink(gameObject);
                if (!Challenge)
                {
                    _transition = true;
                    StartCoroutine(Retry());
                    return;
                }
                _streak = 0;
                _responseSeconds = L0ArcadeRules.DessertResponseSeconds(_responseSeconds, false);
                StartCoroutine(Ship(false));
                return;
            }
            Sfx("success");
            L0UI.SetPng(_pastry, "png.dessert." + L0ArcadeData.DessertWords[_order]);
            if (Challenge)
            {
                _score += L0ArcadeRules.DessertPoints(_streak);
                _streak++;
                _responseSeconds = L0ArcadeRules.DessertResponseSeconds(_responseSeconds, true);
                _scoreText.text = _score + " / 180";
            }
            else Screen.CompletePracticeUnit(_order + 1);
            StartCoroutine(Ship(true));
        }

        private IEnumerator Retry()
        {
            _cargo.DOAnchorPosX((CargoX + 80f) * L0UI.Scale, .2f).SetEase(Ease.InQuad).SetId(this).SetLink(gameObject);
            yield return WaitGameSeconds(.2f);
            if (Stopped || FinishedOnce) yield break;
            _cargo.DOAnchorPosX(CargoX * L0UI.Scale, .3f).SetEase(Ease.OutCubic).SetId(this).SetLink(gameObject);
            yield return WaitGameSeconds(.3f);
            if (Stopped || FinishedOnce) yield break;
            _transition = false;
            _accepting = true;
            foreach (var answer in _answers) answer.interactable = true;
        }

        private IEnumerator Ship(bool correct)
        {
            _transition = true;
            yield return WaitGameSeconds(correct ? .32f : .25f);
            if (Stopped || FinishedOnce) yield break;
            _cargo.DOAnchorPosX((correct ? 210f : CargoX + 205f) * L0UI.Scale, .55f).SetEase(Ease.InCubic).SetId(this).SetLink(gameObject);
            if (correct) _cargo.DOScale(.4f, .55f).SetEase(Ease.InCubic).SetId(this).SetLink(gameObject);
            yield return WaitGameSeconds(.58f);
            if (Stopped || FinishedOnce) yield break;
            _round++;
            if (Challenge)
            {
                int next = _random.Next(L0ArcadeData.DessertWords.Length - 1);
                _order = next >= _order ? next + 1 : next;
            }
            else _order++;
            BeginOrder();
        }

        private void Update()
        {
            if (Stopped || FinishedOnce || Paused) return;
            if (_revealRemaining > 0f)
            {
                _revealRemaining -= Time.unscaledDeltaTime;
                if (_phase == 2 && _revealRemaining <= 0f)
                {
                    if (!Ctx.State.soundMuted) _cue.gameObject.SetActive(false);
                    for (int i = 0; i < 2; i++) _answerText[i].text = i == 0 ? "1" : "2";
                }
            }
            if (!Challenge) return;
            _elapsed += Time.unscaledDeltaTime;
            float remaining = Mathf.Max(0f, 50f - _elapsed);
            _timeText.text = Mathf.CeilToInt(remaining) + "s";
            _rail.rectTransform.sizeDelta = new Vector2(492f * L0UI.Scale * Mathf.Clamp01(remaining / 50f), 9f * L0UI.Scale);
            if (remaining <= 0f)
            {
                _accepting = false;
                Finish(_score >= 180, 50f);
                return;
            }
            if (!_accepting) return;
            _responseRemaining -= Time.unscaledDeltaTime;
            _deadlineText.text = Mathf.CeilToInt(Mathf.Max(0f, _responseRemaining)).ToString();
            _deadlineLamp.color = _responseRemaining > 3f ? L0Colors.Hex("#aed18b") :
                _responseRemaining > 1.5f ? L0Colors.Hex("#e6c573") : L0Colors.Hex("#df8177");
            if (_responseRemaining > 0f) return;
            _accepting = false;
            foreach (var answer in _answers) answer.interactable = false;
            _streak = 0;
            _responseSeconds = L0ArcadeRules.DessertResponseSeconds(_responseSeconds, false);
            StartCoroutine(Ship(false));
        }
    }
}
