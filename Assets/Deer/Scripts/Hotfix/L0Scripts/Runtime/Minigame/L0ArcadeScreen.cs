using System;
using DG.Tweening;
using TMPro;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0ArcadeScreen : L0ScreenBase
    {
        public override L0Screen Id => L0Screen.Arcade;

        private L0DemoContext _ctx;
        private RectTransform _frame;
        private RectTransform _content;
        private TextMeshProUGUI _title;
        private Button _pauseButton;
        private SVGImage _pauseIcon;
        private L0ArcadeGameBase _game;
        private int _index;
        private bool _challenge;
        private bool _starting;
        private bool _resultOpen;
        private bool _paused;
        private bool _magicAssist;
        private L0ArcadeBackdrop _lobbyBackdrop;
        private L0ArcadeBackdrop _gateBackdrop;
        private L0ArcadeBackdrop _pauseBackdrop;
        private L0ArcadeBackdrop _resultBackdrop;

        private static readonly Color Ink = L0Colors.Ink;
        private static readonly Color Muted = L0Colors.Hex("#63745c");
        private static readonly Color Green = L0Colors.Hex("#7a956a");
        private static readonly Color Gold = L0Colors.Hex("#e4bf4c");

        public override void Build(L0DemoContext ctx)
        {
            _ctx = ctx;
            _frame = L0UI.Node(transform, "Frame", 0, 0, 1024, 768);
            _content = L0UI.Local(_frame, "Content", 0, 0, 1024, 768);
            var header = L0UI.Local(_frame, "Header", 0, 0, 1024, 77);
            var back = L0UI.LBtn(header, "Back", 33.4f, 13.4f, 50, 50, L0Colors.Paper, 25, "ui.rounded.48", BackToBook);
            L0UI.LocalSvg(back.transform, "Icon", 14, 14, 23, 23, "vec.icon.back", Ink);
            _title = L0UI.LTxt(header, "Title", "", 98, 20, 500, 38, 25.6f, Ink, TextAlignmentOptions.Left, true, false);
            if (ctx.Config.arcadeHeadingFont != null) _title.font = ctx.Config.arcadeHeadingFont;
            _title.fontStyle = FontStyles.Normal;
            _title.fontWeight = FontWeight.Regular;
            _title.characterSpacing = -2.5f;
            var sound = L0UI.LBtn(header, "Sound", 940.6f, 13.4f, 50, 50, L0Colors.Paper, 25, "ui.rounded.48", ToggleSound);
            L0UI.LocalSvg(sound.transform, "Icon", 14, 14, 23, 23, "vec.icon.sound", Ink);
            _pauseButton = L0UI.LBtn(header, "Pause", 875.6f, 13.4f, 50, 50, L0Colors.Paper, 25, "ui.rounded.48", TogglePause);
            _pauseIcon = L0UI.LocalSvg(_pauseButton.transform, "Icon", 14, 14, 23, 23, "vec.icon.pause", Ink);
            _pauseButton.gameObject.SetActive(false);
        }

        public override void OnShow()
        {
            _index = Mathf.Clamp(_ctx.State.selectedGame, 0, 3);
            ShowIntro();
        }

        public override void OnHide()
        {
            CloseResult();
            ClosePause();
            StopGame();
        }

        private void RefreshHeader()
        {
            var info = L0ArcadeData.Get(_index);
            if (_title != null) _title.text = info.title;
            _title.fontSize = 25.6f * L0UI.Scale;
            _title.color = _index == 3 ? L0Colors.Hex("#ffecd0") : _index == 2 ? L0Colors.Paper : Ink;
            var soundIcon = _frame.Find("Header/Sound/Icon");
            if (soundIcon != null)
            {
                var svg = soundIcon.GetComponent<Unity.VectorGraphics.SVGImage>();
                if (svg != null) svg.color = _ctx.State.soundMuted ? new Color(0.55f, 0.55f, 0.55f, 1f) : Ink;
            }
        }

        private void ToggleSound()
        {
            SetSoundMuted(!_ctx.State.soundMuted);
        }

        private void SetSoundMuted(bool muted)
        {
            _ctx.Audio.SetMuted(muted);
            _ctx.Save();
            RefreshHeader();
            if (_game != null) _game.OnSoundChanged();
        }

        private void BackToBook()
        {
            CloseResult();
            StopGame();
            _ctx.Router.Show(L0Screen.Book);
        }

        private static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
                Destroy(t.GetChild(i).gameObject);
        }

        private void ShowIntro()
        {
            CloseResult();
            StopGame();
            Clear(_content);
            RefreshHeader();
            var info = L0ArcadeData.Get(_index);
            int practice = _ctx.State.GamePracticeCount(_index);
            bool ready = practice >= info.practiceTotal;
            if (_index < 2)
            {
                BeginGame(false, ready);
                return;
            }
            if (_index == 3)
            {
                BeginGame(false, true);
                return;
            }
            if (!ready && _index != 3)
            {
                BeginGame(false);
                return;
            }
            bool dark = _index >= 2;
            L0UI.LFullImg(_content, "Background", dark ? L0Colors.Hex(_index == 2 ? "#512c35" : "#301e2b") : L0Colors.Hex("#f6f2e6"));
            L0UI.LocalPng(_content, "Cover", 307, 135, 410, 274, "png.cover." + info.id);
            Color text = dark ? L0Colors.Paper : Ink;
            L0UI.LTxt(_content, "IntroTitle", info.title, 202, 435, 620, 46, 29, text, TextAlignmentOptions.Center, true, false);
            L0UI.LTxt(_content, "IntroHint", ready ? _ctx.Text("Ready for the challenge?", "准备好挑战了吗？") : _ctx.Text(info.subtitleEn, info.subtitle), 202, 481, 620, 42, 17, text, TextAlignmentOptions.Center, false, true);
            var primary = L0UI.LBtn(_content, "Primary", 377, 548, 270, 64, Gold, 30, "ui.rounded.48", ready ? (Action)StartChallenge : StartPractice);
            L0UI.LTxt(primary.transform, "Label", ready ? _ctx.Text("Challenge", "开始挑战") : _ctx.Text("Start practice", "开始练习"), 0, 0, 270, 64, 21, Ink, TextAlignmentOptions.Center, true, false);
            if (ready)
            {
                var replay = L0UI.LBtn(_content, "Replay", 407, 626, 210, 48, L0Colors.Paper, 24, "ui.rounded.48", StartPractice);
                L0UI.LTxt(replay.transform, "Label", _ctx.Text("Replay practice", "再练一次"), 0, 0, 210, 48, 16, Ink, TextAlignmentOptions.Center, true, false);
            }
        }

        private void StartPractice()
        {
            BeginGame(false);
        }

        private void StartChallenge()
        {
            var info = L0ArcadeData.Get(_index);
            if (_ctx.State.GamePracticeCount(_index) < info.practiceTotal)
            {
                _ctx.Say(_ctx.Text("Finish practice first to unlock the challenge", "先完成练习，才能解锁挑战"));
                return;
            }
            _ctx.State.AddGameAttempt(_index);
            _ctx.Save();
            BeginGame(true);
        }

        private void BeginGame(bool challenge, bool lobby = false, string magicAssist = null)
        {
            StopGame();
            Clear(_content);
            _challenge = challenge;
            _magicAssist = _index == 3 && !string.IsNullOrEmpty(magicAssist);
            _resultOpen = false;
            RefreshHeader();
            L0UI.LFullImg(_content, "Background", _index == 2 ? L0Colors.Hex("#512c35") :
                _index == 3 ? L0Colors.Hex("#301e2b") : L0Colors.Hex("#f6f2e6"));
            var root = L0UI.Local(_content, "GameRoot", 0f, 77f, 1024f, 691f);
            switch (_index)
            {
                case 0: _game = root.gameObject.GetOrAdd<L0GameListen>(); break;
                case 1: _game = root.gameObject.GetOrAdd<L0GameTeddy>(); break;
                case 2: _game = root.gameObject.GetOrAdd<L0GameDessert>(); break;
                default: _game = root.gameObject.GetOrAdd<L0GameMagic>(); break;
            }
            _game.Init(_ctx, this, root);
            _game.Finished += OnGameFinished;
            _game.Prepare(challenge);
            if (_magicAssist) ((L0GameMagic)_game).ConfigureAssist(magicAssist);
            if (lobby)
            {
                _starting = true;
                var overlay = _index == 3
                    ? L0UI.Local(_frame, "MagicLobby", 0, 0, 1024, 768)
                    : L0UI.Local(_content, "Lobby", 0, 77, 1024, 691);
                var blocker = L0UI.LFullImg(overlay, "Blocker", Color.clear);
                blocker.raycastTarget = true;
                _game.PopulateLobby(overlay, StartPractice, StartChallenge);
                _lobbyBackdrop = CreateBackdrop(overlay, _index == 3 ? 6f : 7f);
                return;
            }
            if (_ctx.State.soundMuted && (_index == 0 || _index == 2))
            {
                _starting = true;
                var gate = L0UI.Local(_content, "SoundGate", 282, 260, 460, 250);
                L0UI.LFullImg(gate, "Panel", L0Colors.Paper, "ui.rounded.18");
                L0UI.LTxt(gate, "Title", _ctx.Text("Turn on sound", "开启声音"), 20, 30, 420, 48, 25, Ink, TextAlignmentOptions.Center, true, false);
                L0UI.LTxt(gate, "Hint", _ctx.Text("Listen to each word, or play with visual cues.", "听单词来玩，或静音使用视觉提示。"), 30, 84, 400, 45, 15, Muted, TextAlignmentOptions.Center, false, true);
                var enable = L0UI.LBtn(gate, "Enable", 55, 150, 165, 56, Gold, 28, "ui.rounded.48", () =>
                {
                    if (!_starting || _game == null) return;
                    SetSoundMuted(false);
                    StartPreparedGame();
                });
                L0UI.LTxt(enable.transform, "Label", _ctx.Text("Turn on sound", "开启声音"), 0, 0, 165, 56, 16, Ink, TextAlignmentOptions.Center, true, false);
                var muted = L0UI.LBtn(gate, "Muted", 240, 150, 165, 56, L0Colors.Hex("#e8e1cc"), 28, "ui.rounded.48", StartPreparedGame);
                L0UI.LTxt(muted.transform, "Label", _ctx.Text("Play muted", "静音游玩"), 0, 0, 165, 56, 16, Ink, TextAlignmentOptions.Center, true, false);
                _gateBackdrop = CreateBackdrop(gate, 7f);
            }
            else StartPreparedGame();
        }

        private void StartPreparedGame()
        {
            if (_game == null || _resultOpen) return;
            _starting = false;
            var gate = _content.Find("SoundGate");
            if (gate != null) { gate.gameObject.SetActive(false); Destroy(gate.gameObject); }
            CloseBackdrop(ref _gateBackdrop);
            _pauseButton.gameObject.SetActive(_index == 1 || _index == 2 || (_index == 0 && _challenge));
            _game.Begin(_challenge);
        }

        private void TogglePause()
        {
            if (_game == null || _starting || _resultOpen) return;
            _paused = !_paused;
            _game.SetPaused(_paused);
            L0UI.SetSvg(_pauseIcon, _paused ? "vec.icon.play" : "vec.icon.pause", Ink);
            ClosePause();
            if (!_paused) return;
            var overlay = L0UI.Local(_frame, "PauseOverlay", 0, 0, 1024, 768);
            var dim = L0UI.LFullImg(overlay, "Dim", new Color(0.14f, 0.10f, 0.12f, 0.66f));
            dim.raycastTarget = true;
            var panel = L0UI.Local(overlay, "Panel", 312, 205, 400, 358);
            L0UI.LFullImg(panel, "Background", L0Colors.Paper, "ui.rounded.18");
            L0UI.LTxt(panel, "Title", _ctx.Text("Paused", "已暂停"), 0, 30, 400, 50, 30, Ink, TextAlignmentOptions.Center, true, false);
            var resume = L0UI.LBtn(panel, "Resume", 83, 104, 234, 58, Gold, 29, "ui.rounded.48", TogglePause);
            L0UI.LTxt(resume.transform, "Label", _ctx.Text("Resume game", "继续游戏"), 0, 0, 234, 58, 20, Ink, TextAlignmentOptions.Center, true, false);
            var replay = L0UI.LBtn(panel, "Replay", 83, 178, 234, 58, Green, 29, "ui.rounded.48", () =>
            {
                ClosePause();
                if (_challenge) StartChallenge(); else StartPractice();
            });
            L0UI.LTxt(replay.transform, "Label", _ctx.Text("Play again", "再玩一次"), 0, 0, 234, 58, 20, L0Colors.Paper, TextAlignmentOptions.Center, true, false);
            var exit = L0UI.LBtn(panel, "Exit", 83, 252, 234, 58, L0Colors.Hex("#e8e1cc"), 29, "ui.rounded.48", () =>
            {
                ClosePause();
                BackToBook();
            });
            L0UI.LTxt(exit.transform, "Label", _ctx.Text("Back to the unit", "返回包裹"), 0, 0, 234, 58, 20, Ink, TextAlignmentOptions.Center, true, false);
            _pauseBackdrop = CreateBackdrop(overlay, 7f);
        }

        private void ClosePause()
        {
            if (_frame == null) return;
            var old = _frame.Find("PauseOverlay");
            if (old != null) { old.gameObject.SetActive(false); Destroy(old.gameObject); }
            CloseBackdrop(ref _pauseBackdrop);
        }

        private void StopGame()
        {
            _starting = false;
            _paused = false;
            CloseBackdrop(ref _lobbyBackdrop);
            CloseBackdrop(ref _gateBackdrop);
            var lobby = _frame != null ? _frame.Find("MagicLobby") : null;
            if (lobby != null) { lobby.gameObject.SetActive(false); Destroy(lobby.gameObject); }
            if (_pauseButton != null) _pauseButton.gameObject.SetActive(false);
            if (_pauseIcon != null) L0UI.SetSvg(_pauseIcon, "vec.icon.pause", Ink);
            if (_game != null)
            {
                _game.Finished -= OnGameFinished;
                _game.Stop();
                Destroy(_game.gameObject);
                _game = null;
            }
        }

        public void CompletePracticeUnit()
        {
            var info = L0ArcadeData.Get(_index);
            int n = _ctx.State.GamePracticeCount(_index);
            if (n < info.practiceTotal)
            {
                _ctx.State.SetGamePracticeCount(_index, n + 1);
                _ctx.Save();
            }
        }

        public void CompletePracticeUnit(int completedOrdinal)
        {
            var info = L0ArcadeData.Get(_index);
            int n = Mathf.Clamp(completedOrdinal, 0, info.practiceTotal);
            if (n > _ctx.State.GamePracticeCount(_index))
            {
                _ctx.State.SetGamePracticeCount(_index, n);
                _ctx.Save();
            }
        }

        public void DebugStart(bool challenge)
        {
            if (challenge) StartChallenge();
            else StartPractice();
        }

        public void DebugStep()
        {
            if (_game != null) _game.DebugStep();
        }

        private void OnGameFinished(bool success, float seconds)
        {
            if (_resultOpen || _game == null) return;
            _resultOpen = true;
            int score = _game.Score;
            string detail = _game.ResultDetail;
            _game.Finished -= OnGameFinished;
            _game.Stop();
            _pauseButton.gameObject.SetActive(false);
            if (_magicAssist && success)
            {
                _magicAssist = false;
                StartChallenge();
                return;
            }
            if (_index == 3 && !_challenge && success)
            {
                ShowIntro();
                return;
            }
            var info = L0ArcadeData.Get(_index);
            if (_challenge)
            {
                if (_index == 2) _ctx.State.SetGameBestScore(_index, score);
                if (success)
                {
                    if (_index == 3)
                    {
                        var magic = (L0GameMagic)_game;
                        if (!magic.RewardRecorded) magic.SetRewardAwarded(_ctx.State.AwardGameChallenge(_index));
                    }
                    else _ctx.State.AwardGameChallenge(_index);
                    if (_index < 2) _ctx.State.SetGameBest(_index, seconds);
                    if (_index != 3) _ctx.Audio.PlaySfx("success");
                }
                _ctx.Save();
            }
            RefreshHeader();
            ShowResult(success, seconds, score, info, detail);
        }

        private void ShowResult(bool success, float seconds, int score, L0GameInfo info, string detail)
        {
            var overlay = L0UI.LocalFull(_frame, "ResultOverlay");
            var dim = L0UI.LFullImg(overlay, "ResultDim", _index == 3
                ? L0Colors.Hex("#394b4260") : new Color(0.12f, 0.09f, 0.12f, 0.62f));
            dim.raycastTarget = true;

            if (_index == 3)
            {
                var magicResult = L0UI.Local(overlay, "ResultPanel", 174, success ? 200 : 144, 676, success ? 368 : 480);
                _game.PopulateResult(magicResult, success);
                _resultBackdrop = CreateBackdrop(overlay, 7f);
                return;
            }
            if (_index < 2)
            {
                ShowGameResult(overlay, success, seconds, detail);
                _resultBackdrop = CreateBackdrop(overlay, 7f);
                return;
            }
            var panel = L0UI.Local(overlay, "ResultPanel", 302, 184, 420, 392);
            L0UI.FullImg(panel, "Shadow", new Color(0.2f, 0.24f, 0.18f, 0.12f), "ui.rounded.18");
            L0UI.FullImg(panel, "Bg", new Color(1f, 0.984f, 0.929f, 1f), "ui.rounded.18");

            string title = success ? (_challenge ? _ctx.Text("Great job!", "太棒啦！") : _ctx.Text("Practice complete!", "练习完成！")) : _ctx.Text("Try again", "再试一次");
            L0UI.LTxt(panel, "Title", title, 0, 34, 420, 48, 30, success ? Ink : L0Colors.Hex("#a05b48"), TextAlignmentOptions.Center, true, false);
            var star = L0UI.LocalSvg(panel, "Star", 174, 96, 72, 72, "vec.icon.star", success && _challenge ? L0Colors.GoldBright : new Color(0.82f, 0.8f, 0.72f, 1f));
            star.transform.localScale = Vector3.one * 0.7f;
            star.transform.DOScale(1f, 0.32f).SetEase(Ease.OutBack).SetLink(panel.gameObject);
            string infoText = success
                ? (_challenge ? _ctx.Text(info.title + " complete!", info.title + " 完成！") + (_index == 2 ? "\n" + score + " points" : _index < 2 ? "\n" + seconds.ToString("0.0") + " s" : "") : _ctx.Text("Practice complete. Ready for the challenge!", "练习完成，可以去挑战啦！"))
                : (_index == 2 && _challenge ? score + " points / 180\n" + _ctx.Text("Try again", "再试一次吧") : _ctx.Text("Challenge not finished\nTry again", "本次挑战没有完成\n再试一次吧"));
            L0UI.LTxt(panel, "Info", infoText, 40, 184, 340, 80, 17, Muted, TextAlignmentOptions.Center, false, true);

            var again = L0UI.LBtn(panel, "Again", 48, 300, 150, 56, Green, 28, "ui.rounded.48", () =>
            {
                CloseResult();
                if (_challenge) StartChallenge();
                else StartPractice();
            });
            L0UI.LTxt(again.transform, "Label", success ? _ctx.Text("Play again", "再玩一次") : _ctx.Text("Retry", "重试"), 0, 0, 150, 56, 18, L0Colors.Paper, TextAlignmentOptions.Center, true, false);

            var home = L0UI.LBtn(panel, "Home", 222, 300, 150, 56, new Color(0.88f, 0.86f, 0.76f, 1f), 28, "ui.rounded.48", () =>
            {
                CloseResult();
                ShowIntro();
            });
            L0UI.LTxt(home.transform, "Label", _ctx.Text("Back", "返回"), 0, 0, 150, 56, 18, Ink, TextAlignmentOptions.Center, true, false);
            _resultBackdrop = CreateBackdrop(overlay, 7f);
        }

        private void ShowGameResult(RectTransform overlay, bool success, float seconds, string detail)
        {
            var panel = L0UI.Local(overlay, "ResultPanel", 192, 118, 640, 532);
            L0UI.LFullImg(panel, "Background", new Color(1f, .984f, .929f, 1f), "ui.rounded.18");
            L0UI.LTxt(panel, "Title", success ? (_challenge ? _ctx.Text("Great job!", "太棒啦！") : _ctx.Text("Practice complete!", "练习完成！")) : _ctx.Text("Try again", "再试一次"), 30, 20, 580, 46, 28, Ink, TextAlignmentOptions.Center, true, false);
            var art = L0UI.Local(panel, "Art", 80, 78, 480, 210);
            _game.PopulateResult(art, success);
            string text = detail;
            if (_challenge) text += (string.IsNullOrEmpty(text) ? "" : "\n") + seconds.ToString("0.0") + " s";
            L0UI.LTxt(panel, "Info", text, 40, 300, 560, 74, 18, Muted, TextAlignmentOptions.Center, false, true);
            var again = L0UI.LBtn(panel, "Again", 112, 424, 190, 58, Green, 29, "ui.rounded.48", () =>
            {
                CloseResult();
                if (_challenge) StartChallenge(); else StartPractice();
            });
            L0UI.LTxt(again.transform, "Label", success ? _ctx.Text("Play again", "再玩一次") : _ctx.Text("Retry", "重试"), 0, 0, 190, 58, 18, L0Colors.Paper, TextAlignmentOptions.Center, true, false);
            var home = L0UI.LBtn(panel, "Home", 338, 424, 190, 58, L0Colors.Hex("#e8e1cc"), 29, "ui.rounded.48", () =>
            {
                CloseResult();
                ShowIntro();
            });
            L0UI.LTxt(home.transform, "Label", _ctx.Text("Back", "返回"), 0, 0, 190, 58, 18, Ink, TextAlignmentOptions.Center, true, false);
        }

        private void CloseResult()
        {
            _resultOpen = false;
            if (_frame == null) return;
            var overlay = _frame.Find("ResultOverlay");
            if (overlay != null) { overlay.gameObject.SetActive(false); Destroy(overlay.gameObject); }
            CloseBackdrop(ref _resultBackdrop);
        }

        internal void ExitArcade() => BackToBook();
        internal void ToggleArcadeSound() => ToggleSound();
        internal bool AwardMagicChallenge()
        {
            if (_index != 3 || !_challenge || _game == null || _resultOpen) return false;
            bool awarded = _ctx.State.AwardGameChallenge(3);
            _ctx.Save();
            return awarded;
        }
        internal void PracticeMagicFailure(string word)
        {
            CloseResult();
            BeginGame(false, false, word);
        }

        private L0ArcadeBackdrop CreateBackdrop(RectTransform overlay, float sigma)
        {
            var canvas = GetComponentInParent<Canvas>();
            var camera = canvas != null ? canvas.worldCamera : null;
            var backdrop = L0ArcadeBackdrop.Create(overlay, camera, _ctx.Config.arcadeBlurMaterial, sigma);
            if (backdrop == null) throw new InvalidOperationException("Live arcade backdrop could not be created.");
            return backdrop;
        }

        private static void CloseBackdrop(ref L0ArcadeBackdrop backdrop)
        {
            if (backdrop == null) return;
            backdrop.gameObject.SetActive(false);
            Destroy(backdrop.gameObject);
            backdrop = null;
        }
    }
}
