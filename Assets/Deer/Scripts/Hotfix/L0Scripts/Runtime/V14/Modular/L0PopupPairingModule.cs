using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace L0Demo.V14
{
    public class L0PopupPairingModule : L0PopupModuleBase
    {
        [Header("Config")]
        public L0PairingSettings config = new L0PairingSettings();

        public override L0PopupModuleSettings Settings => config;

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0PairingSettings s)
            {
                config = (L0PairingSettings)s.Clone();
                SyncArrayLengths();
                if (Application.isPlaying) ApplyInspectorToView();
            }
        }

        [Header("Layout")]
        public L0PairingLayout layout = new L0PairingLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);

        [Header("Bindings")]
        public RectTransform leftColumn;
        public RectTransform linesLayer;
        public RectTransform rightColumn;
        public Sprite cardSprite;
        public Sprite dotSprite;
        public Button[] leftButtons = new Button[0];
        public Button[] rightButtons = new Button[0];
        public Image[] leftBackgrounds = new Image[0];
        public Image[] rightBackgrounds = new Image[0];
        public Image[] leftImages = new Image[0];
        public L0SpriteSequencePlayer[] leftSequencePlayers = new L0SpriteSequencePlayer[0];
        public TMP_Text[] wordLabels = new TMP_Text[0];

        [SerializeField, HideInInspector] private int _lastSpritesLength = -1;
        [SerializeField, HideInInspector] private int _lastWordsLength = -1;
        private int _selectedLeft = -1;
        private int _selectedRight = -1;
        private bool _allMatched;
        private bool[] _matchedLeft = new bool[0];
        private bool[] _matchedRight = new bool[0];
        private bool[] _startedLeft = new bool[0];
        private Vector2?[] _baseLeft = new Vector2?[8];
        private Vector2?[] _baseRight = new Vector2?[8];
        private readonly List<GameObject> _lines = new List<GameObject>();
        private readonly Dictionary<RectTransform, Coroutine> _shakeRoutines = new Dictionary<RectTransform, Coroutine>();

        public override bool IsPassed => _allMatched;
        private int Count => Mathf.Min(config.sprites != null ? config.sprites.Length : 0, config.words != null ? config.words.Length : 0);

        private static Type _buttonComponentType;
        private static Type ButtonComponentType
        {
            get
            {
                if (_buttonComponentType == null)
                {
                    _buttonComponentType = typeof(Button);
                    var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                    for (int i = 0; i < assemblies.Length; i++)
                    {
                        var candidate = assemblies[i].GetType("UIButtonSuper");
                        if (candidate != null && typeof(Button).IsAssignableFrom(candidate))
                        {
                            _buttonComponentType = candidate;
                            break;
                        }
                    }
                }
                return _buttonComponentType;
            }
        }

        private void Reset()
        {
            layout.preferredWidth = 365f;
            SyncArrayLengths();
            UpdatePreferredHeight();
        }

        private void Awake()
        {
            SyncArrayLengths();
            BindButtons();
            if (Application.isPlaying) ApplyInspectorToView();
        }

        private void OnEnable()
        {
            BindButtons();
            if (Application.isPlaying) ApplyInspectorToView();
        }

        protected override void OnValidate()
        {
            layout.preferredWidth = Mathf.Max(320f, layout.preferredWidth);
            layout.rowHeight = Mathf.Max(40f, layout.rowHeight);
            layout.rowSpacing = Mathf.Max(0f, layout.rowSpacing);
            ClampSettings();
        }


        private void SyncArrayLengths()
        {
            if (config.sprites == null) config.sprites = new Sprite[0];
            if (config.words == null) config.words = new string[0];
            if (_lastSpritesLength < 0) _lastSpritesLength = config.sprites.Length;
            if (_lastWordsLength < 0) _lastWordsLength = config.words.Length;
            if (config.sprites.Length == config.words.Length)
            {
                _lastSpritesLength = config.sprites.Length;
                _lastWordsLength = config.words.Length;
                return;
            }

            int target;
            if (config.sprites.Length != _lastSpritesLength) target = config.sprites.Length;
            else target = config.words.Length;
            Array.Resize(ref config.sprites, target);
            Array.Resize(ref config.words, target);
            _lastSpritesLength = target;
            _lastWordsLength = target;
        }

        private void UpdatePreferredHeight()
        {
            int count = Count;
            layout.preferredHeight = count * layout.rowHeight + Mathf.Max(0, count - 1) * layout.rowSpacing;
        }

        private void BindButtons()
        {
            if (leftButtons != null)
            {
                for (int i = 0; i < leftButtons.Length; i++)
                {
                    int idx = i;
                    if (leftButtons[i] == null) continue;
                    leftButtons[i].onClick.RemoveAllListeners();
                    leftButtons[i].onClick.AddListener(() => OnLeftClicked(idx));
                }
            }
            if (rightButtons != null)
            {
                for (int i = 0; i < rightButtons.Length; i++)
                {
                    int idx = i;
                    if (rightButtons[i] == null) continue;
                    rightButtons[i].onClick.RemoveAllListeners();
                    rightButtons[i].onClick.AddListener(() => OnRightClicked(idx));
                }
            }
        }

        public override void ApplyInspectorToView()
        {
            EnsureRowViews();
            int count = Count;
            for (int i = 0; i < Mathf.Max(leftButtons.Length, rightButtons.Length); i++)
            {
                bool active = i < count;
                if (i < leftButtons.Length && leftButtons[i] != null) leftButtons[i].gameObject.SetActive(active);
                if (i < rightButtons.Length && rightButtons[i] != null) rightButtons[i].gameObject.SetActive(active);
                if (!active) continue;
                if (i < leftImages.Length && leftImages[i] != null)
                {
                    leftImages[i].sprite = config.sprites[i];
                    leftImages[i].enabled = config.sprites[i] != null;
                    leftImages[i].preserveAspect = true;
                }
                if (i < leftSequencePlayers.Length)
                {
                    var player = leftSequencePlayers[i];
                    if (player == null && i < leftImages.Length && leftImages[i] != null)
                    {
                        player = leftImages[i].GetComponent<L0SpriteSequencePlayer>();
                        if (player == null && CanCreateChildren()) player = leftImages[i].gameObject.AddComponent<L0SpriteSequencePlayer>();
                        leftSequencePlayers[i] = player;
                    }
                    if (player != null)
                    {
                        player.targetImage = i < leftImages.Length ? leftImages[i] : player.targetImage;
                        player.ApplyConfig(config.sprites[i], config.useSpriteSheetAnimation, config.columns, config.rows, config.fps, null, false);
                        if (Application.isPlaying && i < _startedLeft.Length && _startedLeft[i]) player.StartLoop();
                    }
                }
                if (i < wordLabels.Length && wordLabels[i] != null)
                    wordLabels[i].text = config.words[i] ?? string.Empty;
            }
            UpdatePreferredHeight();
        }

        private bool CanCreateChildren()
        {
#if UNITY_EDITOR
            if (PrefabUtility.IsPartOfPrefabAsset(gameObject) && PrefabStageUtility.GetPrefabStage(gameObject) == null)
                return false;
#endif
            return true;
        }

        private void EnsureRowViews()
        {
            int count = Count;
            EnsureArraySizes(count);
            if (!CanCreateChildren() || leftColumn == null || rightColumn == null) return;
            bool created = false;
            for (int i = 0; i < count; i++)
            {
                if (leftButtons[i] == null)
                {
                    CreateLeftRow(i);
                    created = true;
                }
                if (rightButtons[i] == null)
                {
                    CreateRightRow(i);
                    created = true;
                }
            }
            if (created) BindButtons();
        }

        private void EnsureArraySizes(int count)
        {
            int size = Mathf.Max(count, 3);
            ResizeIfNeeded(ref leftButtons, size);
            ResizeIfNeeded(ref rightButtons, size);
            ResizeIfNeeded(ref leftBackgrounds, size);
            ResizeIfNeeded(ref rightBackgrounds, size);
            ResizeIfNeeded(ref leftImages, size);
            ResizeIfNeeded(ref leftSequencePlayers, size);
            ResizeIfNeeded(ref wordLabels, size);
        }

        private static void ResizeIfNeeded<T>(ref T[] array, int size)
        {
            if (array == null) array = new T[size];
            else if (array.Length < size) Array.Resize(ref array, size);
        }

        private void CreateLeftRow(int i)
        {
            var go = new GameObject("Left" + i, typeof(RectTransform), typeof(Image), ButtonComponentType);
            var rt = (RectTransform)go.transform;
            rt.SetParent(leftColumn, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(layout.leftColumnWidth - 10f, layout.rowHeight);
            rt.anchoredPosition = new Vector2(5f, -i * (layout.rowHeight + layout.rowSpacing));
            var bg = go.GetComponent<Image>();
            bg.sprite = cardSprite;
            bg.type = Image.Type.Simple;
            bg.color = Color.white;
            var button = go.GetComponent<Button>();
            button.targetGraphic = bg;
            var img = CreateChildImage(rt, "Image");
            Stretch(img.rectTransform, 8f, -8f, -8f, 8f);
            var player = img.gameObject.AddComponent<L0SpriteSequencePlayer>();
            player.targetImage = img;
            player.playOnAwake = false;
            leftButtons[i] = button;
            leftBackgrounds[i] = bg;
            leftImages[i] = img;
            leftSequencePlayers[i] = player;
        }

        private void CreateRightRow(int i)
        {
            var go = new GameObject("Right" + i, typeof(RectTransform), typeof(Image), ButtonComponentType);
            var rt = (RectTransform)go.transform;
            rt.SetParent(rightColumn, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(layout.rightColumnWidth - 8f, layout.rowHeight);
            rt.anchoredPosition = new Vector2(4f, -i * (layout.rowHeight + layout.rowSpacing));
            var bg = go.GetComponent<Image>();
            bg.sprite = cardSprite;
            bg.type = Image.Type.Simple;
            bg.color = Color.white;
            var button = go.GetComponent<Button>();
            button.targetGraphic = bg;
            var text = CreateChildText(rt, "Word");
            Stretch(text.rectTransform, 8f, -4f, -8f, 4f);
            rightButtons[i] = button;
            rightBackgrounds[i] = bg;
            wordLabels[i] = text;
        }

        private static Image CreateChildImage(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            return img;
        }

        private TMP_Text CreateChildText(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TMP_Text>();
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 24f;
            text.fontStyle = FontStyles.Bold;
            text.color = L0V14Spec.WarmInk;
            text.raycastTarget = false;
            return text;
        }

        private static void Stretch(RectTransform rt, float left, float top, float right, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(right, top);
        }

        private void OnLeftClicked(int idx)
        {
            if (!ConsumeClick(leftButtons != null && idx >= 0 && idx < leftButtons.Length ? leftButtons[idx] : null)) return;
            if (!Application.isPlaying || !ValidIndex(idx)) return;
            StartLeftSequence(idx);
            if (IsMatchedLeft(idx)) return;
            if (_selectedRight >= 0)
            {
                TryMatch(idx, _selectedRight);
                return;
            }
            if (_selectedLeft == idx)
            {
                ClearSelection();
                return;
            }
            ClearSelection();
            _selectedLeft = idx;
            PressVisual(true, idx, true);
            SetBackground(true, idx, L0V14Spec.ValaSelectedBg);
            HighlightUnmatchedRight(true);
        }

        private void StartLeftSequence(int idx)
        {
            if (_startedLeft.Length < Count) Array.Resize(ref _startedLeft, Count);
            _startedLeft[idx] = true;
            if (leftSequencePlayers != null && idx < leftSequencePlayers.Length && leftSequencePlayers[idx] != null)
                leftSequencePlayers[idx].StartLoop();
        }

        private void OnRightClicked(int idx)
        {
            if (!ConsumeClick(rightButtons != null && idx >= 0 && idx < rightButtons.Length ? rightButtons[idx] : null)) return;
            if (!Application.isPlaying || !ValidIndex(idx) || IsMatchedRight(idx)) return;
            if (_selectedLeft >= 0)
            {
                TryMatch(_selectedLeft, idx);
                return;
            }
            if (_selectedRight == idx)
            {
                ClearSelection();
                return;
            }
            ClearSelection();
            _selectedRight = idx;
            PressVisual(false, idx, true);
            SetBackground(false, idx, L0V14Spec.ValaSelectedBg);
            HighlightUnmatchedLeft(true);
        }

        private bool ValidIndex(int idx) => idx >= 0 && idx < Count;
        private bool IsMatchedLeft(int idx) => idx < _matchedLeft.Length && _matchedLeft[idx];
        private bool IsMatchedRight(int idx) => idx < _matchedRight.Length && _matchedRight[idx];

        private void TryMatch(int left, int right)
        {
            bool correct = config.sprites[left] != null && config.pairs != null && config.pairs.TryGetValue(config.sprites[left], out string expected) &&
                           string.Equals(expected?.Trim(), config.words[right]?.Trim(), StringComparison.OrdinalIgnoreCase);
            if (correct) ApplyMatch(left, right);
            else ApplyMismatch(left, right);
        }

        private void ApplyMatch(int left, int right)
        {
            EnsureMatchedArrays();
            _matchedLeft[left] = true;
            _matchedRight[right] = true;
            ClearSelection();
            PressVisual(true, left, false);
            PressVisual(false, right, false);
            SetBackground(true, left, L0V14Spec.ValaCorrectBg);
            SetBackground(false, right, L0V14Spec.ValaCorrectBg);
            if (leftButtons[left] != null) leftButtons[left].interactable = false;
            if (rightButtons[right] != null) rightButtons[right].interactable = false;
            CreateConnection(left, right);

            bool all = Count > 0;
            for (int i = 0; i < Count; i++) all &= _matchedLeft[i] && _matchedRight[i];
            if (all)
            {
                _allMatched = true;
                NotifyPassStateChanged();
            }
        }

        private void ApplyMismatch(int left, int right)
        {
            ClearSelection();
            StartShake(true, left);
            StartShake(false, right);
        }

        private void EnsureMatchedArrays()
        {
            int count = Count;
            if (_matchedLeft.Length < count) Array.Resize(ref _matchedLeft, count);
            if (_matchedRight.Length < count) Array.Resize(ref _matchedRight, count);
        }

        private void ClearSelection()
        {
            if (_selectedLeft >= 0)
            {
                PressVisual(true, _selectedLeft, false);
                if (!IsMatchedLeft(_selectedLeft)) SetBackground(true, _selectedLeft, Color.white);
            }
            if (_selectedRight >= 0)
            {
                PressVisual(false, _selectedRight, false);
                if (!IsMatchedRight(_selectedRight)) SetBackground(false, _selectedRight, Color.white);
            }
            _selectedLeft = -1;
            _selectedRight = -1;
            HighlightUnmatchedLeft(false);
            HighlightUnmatchedRight(false);
        }

        private void HighlightUnmatchedLeft(bool active)
        {
            Color c = active ? L0V14Spec.Hex("#F3EEFF") : Color.white;
            for (int i = 0; i < Count; i++)
                if (!IsMatchedLeft(i) && i != _selectedLeft) SetBackground(true, i, c);
        }

        private void HighlightUnmatchedRight(bool active)
        {
            Color c = active ? L0V14Spec.Hex("#F3EEFF") : Color.white;
            for (int i = 0; i < Count; i++)
                if (!IsMatchedRight(i) && i != _selectedRight) SetBackground(false, i, c);
        }

        private void SetBackground(bool left, int idx, Color color)
        {
            var arr = left ? leftBackgrounds : rightBackgrounds;
            if (arr != null && idx < arr.Length && arr[idx] != null) arr[idx].color = color;
        }

        private RectTransform ButtonRt(bool left, int idx)
        {
            var arr = left ? leftButtons : rightButtons;
            return arr != null && idx < arr.Length && arr[idx] != null ? arr[idx].transform as RectTransform : null;
        }

        private Vector2 BasePos(bool left, int idx)
        {
            var rt = ButtonRt(left, idx);
            if (rt == null) return Vector2.zero;
            if (left) EnsureCapacity(ref _baseLeft, idx + 1);
            else EnsureCapacity(ref _baseRight, idx + 1);
            var cache = left ? _baseLeft : _baseRight;
            if (!cache[idx].HasValue) cache[idx] = rt.anchoredPosition;
            return cache[idx].Value;
        }

        private static void EnsureCapacity<T>(ref T[] array, int size)
        {
            if (array == null) array = new T[size];
            else if (array.Length < size) Array.Resize(ref array, size);
        }

        private void PressVisual(bool left, int idx, bool pressed)
        {
            var rt = ButtonRt(left, idx);
            if (rt == null) return;
            Vector2 bp = BasePos(left, idx);
            rt.anchoredPosition = pressed ? bp + new Vector2(0f, -4f) : bp;
            rt.localScale = pressed ? Vector3.one * 0.96f : Vector3.one;
        }

        private void StartShake(bool left, int idx)
        {
            var rt = ButtonRt(left, idx);
            if (rt == null) return;
            rt.anchoredPosition = BasePos(left, idx);
            rt.localScale = Vector3.one;
            if (_shakeRoutines.TryGetValue(rt, out var running) && running != null) StopCoroutine(running);
            _shakeRoutines[rt] = StartCoroutine(ShakeRoutine(left, idx, rt));
        }

        private IEnumerator ShakeRoutine(bool left, int idx, RectTransform rt)
        {
            Vector2 bp = BasePos(left, idx);
            SetBackground(left, idx, L0V14Spec.ValaWrongBg);
            float elapsed = 0f;
            const float duration = 0.6f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float x = Mathf.Sin(t * Mathf.PI * 6f) * (1f - t) * 13f;
                rt.anchoredPosition = bp + new Vector2(x, 0f);
                yield return null;
            }
            rt.anchoredPosition = bp;
            rt.localScale = Vector3.one;
            bool matched = left ? IsMatchedLeft(idx) : IsMatchedRight(idx);
            if (!matched) SetBackground(left, idx, Color.white);
            _shakeRoutines.Remove(rt);
        }

        private float RowCenterY(int row)
        {
            return -(row * (layout.rowHeight + layout.rowSpacing) + layout.rowHeight * 0.5f);
        }

        private void CreateConnection(int left, int right)
        {
            if (linesLayer == null) return;
            Vector2 a = new Vector2(layout.leftColumnWidth, RowCenterY(left));
            Vector2 b = new Vector2(layout.leftColumnWidth + layout.lineChannelWidth, RowCenterY(right));
            var root = new GameObject("Line_" + left + "_" + right, typeof(RectTransform));
            var rt = (RectTransform)root.transform;
            rt.SetParent(linesLayer, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;

            Vector2 delta = b - a;
            float length = delta.magnitude;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            var lineGo = new GameObject("Line", typeof(RectTransform), typeof(Image));
            var lineRt = (RectTransform)lineGo.transform;
            lineRt.SetParent(rt, false);
            lineRt.anchorMin = lineRt.anchorMax = new Vector2(0f, 1f);
            lineRt.pivot = new Vector2(0f, 0.5f);
            lineRt.anchoredPosition = a;
            lineRt.sizeDelta = new Vector2(length, 4f);
            lineRt.localRotation = Quaternion.Euler(0f, 0f, angle);
            var img = lineGo.GetComponent<Image>();
            img.color = L0V14Spec.ValaGreen;
            img.raycastTarget = false;

            CreateDot(rt, a);
            CreateDot(rt, b);
            _lines.Add(root);
            if (Application.isPlaying) StartCoroutine(LineGrowRoutine(lineRt));
        }

        private void CreateDot(Transform parent, Vector2 pos)
        {
            var go = new GameObject("Dot", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(12f, 12f);
            var img = go.GetComponent<Image>();
            img.sprite = dotSprite;
            img.color = L0V14Spec.ValaGreen;
            img.raycastTarget = false;
        }

        private IEnumerator LineGrowRoutine(RectTransform line)
        {
            float elapsed = 0f;
            while (elapsed < 0.25f)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / 0.25f);
                line.localScale = new Vector3(t, 1f, 1f);
                yield return null;
            }
            line.localScale = Vector3.one;
        }

        public override void OnHelpRequested(int helpLevel)
        {
            EnsureMatchedArrays();
            for (int i = 0; i < Count; i++)
            {
                if (IsMatchedLeft(i) || config.sprites[i] == null) continue;
                for (int j = 0; j < Count; j++)
                {
                    if (IsMatchedRight(j)) continue;
                    if (config.pairs != null && config.pairs.TryGetValue(config.sprites[i], out string expected) &&
                        string.Equals(expected?.Trim(), config.words[j]?.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        SetBackground(true, i, L0V14Spec.ValaHintBg);
                        SetBackground(false, j, L0V14Spec.ValaHintBg);
                        return;
                    }
                }
            }
        }

        public override void ResetModule()
        {
            ClearClickCooldowns();
            StopAllCoroutines();
            _shakeRoutines.Clear();
            _selectedLeft = -1;
            _selectedRight = -1;
            _allMatched = false;
            if (_startedLeft.Length < Count) Array.Resize(ref _startedLeft, Count);
            for (int i = 0; i < _startedLeft.Length; i++) _startedLeft[i] = false;
            if (leftSequencePlayers != null)
                for (int i = 0; i < leftSequencePlayers.Length; i++)
                    if (leftSequencePlayers[i] != null) leftSequencePlayers[i].StopAtFirstFrame();
            EnsureMatchedArrays();
            for (int i = 0; i < _matchedLeft.Length; i++) _matchedLeft[i] = false;
            for (int i = 0; i < _matchedRight.Length; i++) _matchedRight[i] = false;
            for (int i = _lines.Count - 1; i >= 0; i--)
            {
                if (_lines[i] == null) continue;
                if (Application.isPlaying) Destroy(_lines[i]);
                else DestroyImmediate(_lines[i]);
            }
            _lines.Clear();
            for (int i = 0; i < Count; i++)
            {
                PressVisual(true, i, false);
                PressVisual(false, i, false);
                SetBackground(true, i, Color.white);
                SetBackground(false, i, Color.white);
                if (leftButtons != null && i < leftButtons.Length && leftButtons[i] != null) leftButtons[i].interactable = true;
                if (rightButtons != null && i < rightButtons.Length && rightButtons[i] != null) rightButtons[i].interactable = true;
                _baseLeft[i] = null;
                _baseRight[i] = null;
            }
        }
    }
}
