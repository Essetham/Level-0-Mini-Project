using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>Shared scene shell for the v1.4 story / mini-world / theater scenes.</summary>
    public abstract class L0V14SceneBase : MonoBehaviour
    {
        protected L0V14Content Content;
        protected L0V14AudioLibrary AudioLib;
        protected L0V14ArtLibrary ArtLib;
        protected L0DemoState State;
        protected AudioSource Voice;
        protected AudioSource Sfx;
        protected Canvas Canvas;
        protected RectTransform Root;
        protected RectTransform ModalLayer;
        protected TextMeshProUGUI ToastLabel;
        protected RectTransform Header;
        protected TextMeshProUGUI HeaderTitle;
        protected Button LanguageButton;
        protected TextMeshProUGUI LanguageLabel;
        protected Button KnowledgeButton;
        protected Button ParentButton;
        protected TextMeshProUGUI StarLabel;

        private RectTransform _modalCard;
        private RectTransform _toastRoot;
        private Coroutine _toastRoutine;

        public bool English => State != null && State.IsEnglish;

        protected virtual void Awake()
        {
            State = L0SaveService.Load();
            Content = L0V14Content.Load();
            AudioLib = Resources.Load<L0V14AudioLibrary>("L0V14/L0V14Audio");
            ArtLib = Resources.Load<L0V14ArtLibrary>("L0V14/L0V14Art");

            EnsureCamera();
            EnsureEventSystem();
            Canvas = BuildCanvas();
            Root = L0UI.Full(Canvas.transform, "Root");

            Voice = gameObject.AddComponent<AudioSource>();
            Voice.playOnAwake = false;
            Sfx = gameObject.AddComponent<AudioSource>();
            Sfx.playOnAwake = false;

            L0UI.BeginBuild();
            try
            {
                BuildShell();
                Build();
            }
            finally
            {
                L0UI.EndBuild();
            }
        }

        protected abstract void Build();

        // ---------------------------------------------------------------- shell
        private void EnsureCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("L0 Camera", typeof(Camera));
                cam = go.GetComponent<Camera>();
            }
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = L0Colors.Paper;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;
            if (cam.GetComponent<L0AspectFitter>() == null) cam.gameObject.AddComponent<L0AspectFitter>();
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current == null && UnityEngine.Object.FindObjectOfType<EventSystem>(true) == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private Canvas BuildCanvas()
        {
            var existing = transform.Find("V14 Canvas");
            var go = existing != null ? existing.gameObject : new GameObject("V14 Canvas", typeof(RectTransform));
            if (existing == null) go.transform.SetParent(transform, false);
            var canvas = go.GetOrAdd<Canvas>();
            var scaler = go.GetOrAdd<CanvasScaler>();
            go.GetOrAdd<GraphicRaycaster>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(2048f, 1536f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        protected virtual void BuildShell()
        {
            L0UI.FullImg(Root, "Backdrop", L0Colors.Paper, "ui.paper", true);

            Header = L0UI.Node(Root, "Header", 0f, 0f, 1024f, 72f);
            L0UI.FullImg(Header, "Bar", new Color(1f, 0.984f, 0.929f, 0.9f));

            var back = L0UI.LBtn(Header, "Back", 30f, 12f, 47f, 47f, new Color(1f, 0.984f, 0.929f, 0.81f), 24, "ui.rounded.48", GoBack);
            L0UI.LSvg(back.transform, "Icon", 12f, 12f, 23f, 23f, L0Colors.Ink, "ui.icon.back", false, true);

            HeaderTitle = L0UI.LTxt(Header, "Title", "", 96f, 16f, 480f, 40f, 24f, L0Colors.Ink, TextAlignmentOptions.Left, true);
            StarLabel = L0UI.LTxt(Header, "Stars", "", 0f, 18f, 120f, 34f, 18f, L0Colors.Gold, TextAlignmentOptions.Left, true);
            L0UI.Place((RectTransform)StarLabel.transform, 560f, 19f, 120f, 34f);

            KnowledgeButton = L0UI.LBtn(Header, "Knowledge", 690f, 14f, 92f, 42f, new Color(1f, 0.992f, 0.969f, 0.92f), 20, "ui.rounded.18", OpenKnowledge);
            L0UI.LTxt(KnowledgeButton.transform, "Label", "知识", 0f, 8f, 92f, 26f, 16f, L0Colors.Ink, TextAlignmentOptions.Center, true);

            ParentButton = L0UI.LBtn(Header, "Parent", 790f, 14f, 92f, 42f, new Color(1f, 0.992f, 0.969f, 0.92f), 20, "ui.rounded.18", OpenParent);
            L0UI.LTxt(ParentButton.transform, "Label", "家长", 0f, 8f, 92f, 26f, 16f, L0Colors.Ink, TextAlignmentOptions.Center, true);

            LanguageButton = L0UI.LBtn(Header, "Language", 890f, 14f, 104f, 42f, new Color(1f, 0.992f, 0.969f, 0.92f), 20, "ui.rounded.18", ToggleLanguage);
            LanguageLabel = L0UI.LTxt(LanguageButton.transform, "Label", "", 0f, 8f, 104f, 26f, 16f, L0Colors.Ink, TextAlignmentOptions.Center, true);

            ModalLayer = L0UI.Full(Root, "ModalLayer");
            ModalLayer.gameObject.SetActive(false);
            ModalLayer.SetAsLastSibling();

            _toastRoot = L0UI.Node(Root, "ToastRoot", 262f, 660f, 500f, 46f);
            L0UI.FullImg(_toastRoot, "Bg", new Color(0.2f, 0.29f, 0.24f, 0.86f), "ui.rounded.18", true);
            ToastLabel = L0UI.LTxt(_toastRoot, "Label", "", 0f, 0f, 500f, 46f, 20f, L0Colors.Paper, TextAlignmentOptions.Center, true);
            _toastRoot.gameObject.SetActive(false);
            _toastRoot.SetAsLastSibling();
            RefreshHeader();
        }

        protected void RefreshHeader()
        {
            if (State == null) State = L0SaveService.Load();
            if (LanguageLabel != null) LanguageLabel.text = English ? "ABC" : "双语";
            if (StarLabel != null) StarLabel.text = "★ " + State.totalStars;
        }

        protected void SetTitle(string en, string zh)
        {
            if (HeaderTitle != null) HeaderTitle.text = English ? en : (string.IsNullOrEmpty(zh) ? en : zh);
        }

        protected string Tr(string en, string zh)
        {
            if (English || string.IsNullOrEmpty(zh)) return en;
            return zh;
        }

        protected void GoBack()
        {
            if (L0StorySceneHost.IsStorySceneLoaded) L0StorySceneHost.ReturnToBook();
            else SceneManager.LoadScene("L0Demo");
        }

        protected void ToggleLanguage()
        {
            State.language = English ? "zh" : "en";
            L0SaveService.Save(State);
            RefreshHeader();
            OnLanguageChanged();
        }

        protected virtual void OnLanguageChanged()
        {
            Rebuild();
        }

        protected void Rebuild()
        {
            for (int i = Root.childCount - 1; i >= 0; i--)
                Destroy(Root.GetChild(i).gameObject);
            L0UI.BeginBuild();
            try
            {
                BuildShell();
                Build();
            }
            finally
            {
                L0UI.EndBuild();
            }
        }

        // ---------------------------------------------------------------- audio
        protected AudioClip Clip(string file)
        {
            return AudioLib != null ? AudioLib.Get(file) : null;
        }

        protected void PlayVoice(string file, string fallback = null)
        {
            var clip = Clip(file);
            if (clip == null && !string.IsNullOrEmpty(fallback)) clip = Clip(fallback);
            Voice.Stop();
            if (clip == null) return;
            Voice.clip = clip;
            Voice.Play();
        }

        protected void PlaySfx(string file)
        {
            var clip = Clip(file);
            if (clip == null) return;
            Sfx.PlayOneShot(clip);
        }

        protected void StopVoice() => Voice.Stop();

        // ---------------------------------------------------------------- ui
        protected void Toast(string message)
        {
            if (_toastRoutine != null) StopCoroutine(_toastRoutine);
            _toastRoot.gameObject.SetActive(true);
            ToastLabel.text = message;
            _toastRoutine = StartCoroutine(HideToast());
        }

        private IEnumerator HideToast()
        {
            yield return new WaitForSecondsRealtime(1.6f);
            _toastRoot.gameObject.SetActive(false);
        }

        protected RectTransform OpenModal(string name, float w, float h)
        {
            ModalLayer.gameObject.SetActive(true);
            for (int i = ModalLayer.childCount - 1; i >= 0; i--)
                Destroy(ModalLayer.GetChild(i).gameObject);

            var dim = L0UI.FullImg(ModalLayer, "Dim", new Color(0.16f, 0.21f, 0.17f, 0.55f));
            dim.raycastTarget = true;

            _modalCard = L0UI.Node(ModalLayer, name, (1024f - w) * 0.5f, (768f - h) * 0.5f, w, h);
            L0UI.FullImg(_modalCard, "Bg", L0Colors.PaperWarm, "ui.rounded.18", true);
            return _modalCard;
        }

        protected void CloseModal()
        {
            if (ModalLayer == null) return;
            ModalLayer.gameObject.SetActive(false);
            for (int i = ModalLayer.childCount - 1; i >= 0; i--)
                Destroy(ModalLayer.GetChild(i).gameObject);
        }

        protected Button ModalButton(Transform parent, string label, float x, float y, float w, float h, Action onClick)
        {
            var b = L0UI.LBtn(parent, label, x, y, w, h, L0Colors.GreenButton, 22, "ui.rounded.18", onClick);
            L0UI.LTxt(b.transform, "Label", label, 0f, (h - 26f) * 0.5f, w, 26f, 18f, L0Colors.Paper, TextAlignmentOptions.Center, true);
            return b;
        }

        protected void OpenKnowledge()
        {
            var card = OpenModal("Knowledge", 640f, 520f);
            L0UI.LTxt(card, "Title", Tr("Word list", "知识一览"), 30f, 24f, 420f, 40f, 24f, L0Colors.Ink, TextAlignmentOptions.Left, true);
            var close = L0UI.LBtn(card, "Close", 578f, 20f, 40f, 40f, new Color(1f, 0.984f, 0.929f, 0.9f), 20, "ui.rounded.48", CloseModal);
            L0UI.LSvg(close.transform, "Icon", 10f, 10f, 20f, 20f, L0Colors.Ink, "ui.icon.close", false, true);

            var words = L0Data.Words;
            for (int i = 0; i < words.Length; i++)
            {
                float x = 30f + (i % 3) * 194f;
                float y = 80f + (i / 3) * 58f;
                if (y > 450f) break;
                var word = words[i];
                var row = L0UI.LBtn(card, "Word" + i, x, y, 180f, 48f, new Color(1f, 0.992f, 0.969f, 0.9f), 14, "ui.rounded.18", null);
                var id = word.id;
                row.onClick.AddListener(() => PlayVoice("word-" + id + "_en.mp3", "word-" + id + ".mp3"));
                L0UI.LTxt(row.transform, "En", word.id, 10f, 4f, 160f, 22f, 16f, L0Colors.Ink, TextAlignmentOptions.Left, true);
                L0UI.LTxt(row.transform, "Zh", word.zh + "  " + word.ipa, 10f, 24f, 160f, 20f, 12f, L0Colors.Muted, TextAlignmentOptions.Left);
            }
        }

        protected void OpenParent()
        {
            var card = OpenModal("Parent", 560f, 380f);
            L0UI.LTxt(card, "Title", Tr("Parent tools", "家长工具"), 30f, 24f, 400f, 40f, 24f, L0Colors.Ink, TextAlignmentOptions.Left, true);
            var close = L0UI.LBtn(card, "Close", 498f, 20f, 40f, 40f, new Color(1f, 0.984f, 0.929f, 0.9f), 20, "ui.rounded.48", CloseModal);
            L0UI.LSvg(close.transform, "Icon", 10f, 10f, 20f, 20f, L0Colors.Ink, "ui.icon.close", false, true);

            var muted = L0UI.LBtn(card, "Sound", 30f, 90f, 220f, 48f, L0Colors.GreenButton, 18, "ui.rounded.18", () =>
            {
                State.soundMuted = !State.soundMuted;
                L0SaveService.Save(State);
                Toast(State.soundMuted ? Tr("Sound off", "已静音") : Tr("Sound on", "已开启声音"));
            });
            L0UI.LTxt(muted.transform, "Label", Tr("Sound on/off", "声音开关"), 0f, 12f, 220f, 26f, 16f, L0Colors.Paper, TextAlignmentOptions.Center, true);

            var reset = L0UI.LBtn(card, "Reset", 30f, 160f, 220f, 48f, new Color(0.85f, 0.6f, 0.5f), 18, "ui.rounded.18", () =>
            {
                PlayerPrefs.DeleteKey("l0v14.story.lesson1");
                PlayerPrefs.DeleteKey("l0v14.story.lesson2");
                PlayerPrefs.DeleteKey("l0v14.story.story3");
                PlayerPrefs.DeleteKey("l0v14.miniworld");
                PlayerPrefs.Save();
                Toast(Tr("Story progress reset", "故事进度已重置"));
            });
            L0UI.LTxt(reset.transform, "Label", Tr("Reset story progress", "重置故事进度"), 0f, 12f, 220f, 26f, 16f, L0Colors.Paper, TextAlignmentOptions.Center, true);

            L0UI.LTxt(card, "Stats",
                Tr("Stars " + State.totalStars + " / " + (L0Data.UnitCount * 10) + "\nWords " + State.collectedWords.Count + " / " + L0Data.Words.Length,
                   "星星 " + State.totalStars + " / " + (L0Data.UnitCount * 10) + "\n单词 " + State.collectedWords.Count + " / " + L0Data.Words.Length),
                290f, 100f, 240f, 120f, 18f, L0Colors.Ink, TextAlignmentOptions.TopLeft, false);
        }
    }
}
