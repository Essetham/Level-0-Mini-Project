using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>
    /// Universal scene-search magnifying glass module: a coherent full artwork with a
    /// draggable circular lens that magnifies around hotspots. Dwelling the lens on the
    /// correct target for holdToPassSeconds triggers the standard popup pass sequence.
    /// </summary>
    public class L0PopupSceneSearchModule : L0PopupModuleBase
    {
        public L0SceneSearchSettings config = new L0SceneSearchSettings();

        public override L0PopupModuleSettings Settings => config;

        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);

        [Header("Bindings")]
        public TMP_Text promptText;
        public RectTransform artworkFrame;
        public Image artworkImage;
        public RectTransform lensRoot;
        public RawImage lensRawImage;
        public RectTransform lensRing;
        public RectTransform hintRing;
        public RectTransform dockHandle;
        public RectTransform dockVisuals;
        public RectTransform gripHandle;
        public RectTransform gripConnector;
        public TMP_Text focusLabel;
        public RectTransform focusLabelRoot;
        public L0SceneSearchDragSurface dragSurface;
        public RawImage glowImage;

        [Header("Lens")]
        [Min(10f)] public float lensRadius = 90f;
        [Tooltip("Fixed upper-left offset from the pointer position to the lens center, in canvas units.")]
        public Vector2 lensPointerOffset = new Vector2(-70f, 70f);
        [Min(0.05f)] public float holdToPassSeconds = 0.45f;
        [Min(0.1f)] public float hintSeconds = 2.5f;
        [Tooltip("Exponential smoothing time constant (seconds, unscaled) for lens zoom/offset blending. Physical lens movement is immediate.")]
        [Min(0.01f)] public float renderDamping = 0.075f;

        private int _ownerPointerId = int.MinValue;
        private bool _passed;
        private L0SceneSearchAnswer _focusedAnswer = L0SceneSearchAnswer.None;
        private L0SceneSearchAnswer _stableAnswer = L0SceneSearchAnswer.None;
        private float _stableElapsed;
        private bool _wrongNotified;
        private float _hintRemaining;
        private Vector2 _lensCenterLocal = new Vector2(-9999f, -9999f);
        private Vector2 _curOffset, _desiredOffset;
        private float _curHalfHeight, _desiredHalfHeight;
        private Material _lensMat;
        private Material _glowMat;
        private float _glowElapsed = -1f;
        private Vector2 _uvMin = Vector2.zero, _uvMax = Vector2.one;

        public override bool IsPassed => _passed;
        public L0SceneSearchAnswer FocusedAnswer => _focusedAnswer;

        private void Reset()
        {
            layout.preferredWidth = 600f;
            layout.preferredHeight = 420f;
        }

        private void Awake()
        {
            if (dragSurface != null) dragSurface.module = this;
            if (lensRawImage != null && lensRawImage.material != null)
            {
                _lensMat = new Material(lensRawImage.material);
                lensRawImage.material = _lensMat;
            }
            if (glowImage != null && glowImage.material != null)
            {
                _glowMat = new Material(glowImage.material);
                glowImage.material = _glowMat;
                glowImage.raycastTarget = false;
                glowImage.gameObject.SetActive(false);
            }
            SetLensVisible(false);
            if (hintRing != null) hintRing.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_lensMat != null)
            {
                if (Application.isPlaying) Destroy(_lensMat);
                else DestroyImmediate(_lensMat);
                _lensMat = null;
            }
            if (_glowMat != null)
            {
                if (Application.isPlaying) Destroy(_glowMat);
                else DestroyImmediate(_glowMat);
                _glowMat = null;
            }
        }

        private void OnEnable()
        {
            if (dragSurface != null) dragSurface.module = this;
            EnsureDockPolish();
        }

        private void OnDisable()
        {
            CancelSearchInteraction();
            _hintRemaining = 0f;
            if (hintRing != null) hintRing.gameObject.SetActive(false);
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            lensRadius = Mathf.Max(10f, lensRadius);
            holdToPassSeconds = Mathf.Max(0.05f, holdToPassSeconds);
            renderDamping = Mathf.Max(0.01f, renderDamping);
#if UNITY_EDITOR
            if (!Application.isPlaying && config != null && config.scene != null
                && config.correctAnswer != L0SceneSearchAnswer.None
                && FindTarget(config.scene, config.correctAnswer) == null)
            {
                Debug.LogWarning($"[L0SceneSearch] {name}: correctAnswer {config.correctAnswer} has no matching target in scene '{config.scene.name}'.", this);
            }
#endif
        }

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0SceneSearchSettings s)
            {
                config = (L0SceneSearchSettings)s.Clone();
                if (Application.isPlaying) ResetModule();
                ApplyInspectorToView();
                EnsureDockPolish();
            }
        }

        public override void ApplyInspectorToView()
        {
            if (artworkImage != null)
            {
                artworkImage.sprite = config != null && config.scene != null ? config.scene.artwork : null;
                artworkImage.preserveAspect = true;
                artworkImage.raycastTarget = false;
                artworkImage.enabled = artworkImage.sprite != null;
                if (artworkImage.sprite != null) L0UIFeatherEffect.Apply(artworkImage);
            }
            if (lensRawImage != null)
            {
                var sp = artworkImage != null ? artworkImage.sprite : null;
                lensRawImage.texture = sp != null ? sp.texture : null;
                lensRawImage.raycastTarget = false;
                if (sp != null && sp.texture != null && sp.texture.width > 0 && sp.texture.height > 0)
                {
                    Rect tr = sp.textureRect;
                    _uvMin = new Vector2(tr.x / sp.texture.width, tr.y / sp.texture.height);
                    _uvMax = new Vector2((tr.x + tr.width) / sp.texture.width, (tr.y + tr.height) / sp.texture.height);
                }
                else
                {
                    _uvMin = Vector2.zero;
                    _uvMax = Vector2.one;
                }
            }
            var atlas = config != null && config.scene != null ? config.scene.maskAtlas : null;
            if (_glowMat != null)
            {
                if (atlas != null) _glowMat.SetTexture("_MaskTex", atlas);
                _glowMat.SetColor("_GlowColor", config != null ? config.openingGlowColor : Color.white);
                int count = config != null && config.scene != null && config.scene.targets != null ? config.scene.targets.Length : 0;
                if (count > 0) _glowMat.SetVector("_UnionRect", MaskTileRect(count, 0));
            }
            var fitter = artworkFrame != null ? artworkFrame.GetComponent<AspectRatioFitter>() : null;
            var sprite = artworkImage != null ? artworkImage.sprite : null;
            if (fitter != null && sprite != null && sprite.rect.height > 0.01f)
                fitter.aspectRatio = sprite.rect.width / sprite.rect.height;
            RefreshPrompt();
        }

        public override void ResetModule()
        {
            CancelSearchInteraction();
            _passed = false;
            _stableAnswer = L0SceneSearchAnswer.None;
            _stableElapsed = 0f;
            _wrongNotified = false;
            _hintRemaining = 0f;
            if (hintRing != null) hintRing.gameObject.SetActive(false);
            if (dockVisuals != null) dockVisuals.gameObject.SetActive(true);
            RefreshPrompt();
            StartOpeningGlow();
        }

        private void StartOpeningGlow()
        {
            bool canGlow = config != null && config.openingGlowEnabled
                && config.scene != null && config.scene.maskAtlas != null
                && glowImage != null && _glowMat != null;
            if (!canGlow)
            {
                _glowElapsed = -1f;
                if (glowImage != null) glowImage.gameObject.SetActive(false);
                return;
            }
            _glowElapsed = 0f;
            glowImage.gameObject.SetActive(true);
        }

        // normalized bottom-origin tile rect: index 0 = union silhouette, indices 1..N = JSON target order
        private static Vector4 MaskTileRect(int targetCount, int tileIndex)
        {
            int cols = Mathf.CeilToInt(Mathf.Sqrt(targetCount + 1));
            int rows = Mathf.CeilToInt((float)(targetCount + 1) / cols);
            int col = tileIndex % cols;
            int row = tileIndex / cols;
            return new Vector4((float)col / cols, (float)row / rows, 1f / cols, 1f / rows);
        }

        /// <summary>
        /// Changes the correct answer at runtime. Returns false without any mutation when the
        /// answer is None or has no matching target in the configured scene. On a valid change
        /// the module resets; if it had been passed, the pass is cleared and the host re-evaluates
        /// so a stale auto-dismiss during the pass delay is cancelled. Never mutates shared assets.
        /// </summary>
        public bool SetCorrectAnswer(L0SceneSearchAnswer answer)
        {
            if (answer == L0SceneSearchAnswer.None) return false;
            if (config == null || config.scene == null) return false;
            if (FindTarget(config.scene, answer) == null) return false;
            bool wasPassed = _passed;
            config.correctAnswer = answer;
            ResetModule();
            if (wasPassed) NotifyPassStateChanged();
            return true;
        }

        public override void OnHelpRequested(int helpLevel)
        {
            if (_passed) return;
            var target = config != null && config.scene != null ? FindTarget(config.scene, config.correctAnswer) : null;
            if (target == null || hintRing == null || artworkFrame == null) return;
            hintRing.anchoredPosition = NormalizedToLocal(artworkFrame.rect, target.center);
            hintRing.gameObject.SetActive(true);
            _hintRemaining = hintSeconds;
        }

        // adaptive half-height depends only on (target size in local units, lensRadius): cache the solve
        private static readonly System.Collections.Generic.Dictionary<System.ValueTuple<float, float, float>, float> _halfHeightCache
            = new System.Collections.Generic.Dictionary<System.ValueTuple<float, float, float>, float>();

        private static float GetCachedHalfHeight(Vector2 sizeLocal, float radius)
        {
            var key = System.ValueTuple.Create(sizeLocal.x, sizeLocal.y, radius);
            if (_halfHeightCache.TryGetValue(key, out float cached)) return cached;
            float solved = L0SceneSearchLensOptics.GetSamplingHalfHeight(sizeLocal, radius);
            _halfHeightCache[key] = solved;
            return solved;
        }

        // ---- focus resolution (pure) ----

        /// <summary>
        /// Resolves the closest in-radius target answer for a lens center expressed in the same
        /// local canvas units as the displayed artwork rect. Returns None when the lens center is
        /// outside the artwork rect or no target is within lensRadius. Deterministic: on ties the
        /// first configured target wins. Never conditioned on the correct answer.
        /// </summary>
        public static L0SceneSearchAnswer FindClosest(L0SceneSearchTarget[] targets, Vector2 lensCenter, Rect artworkRect, float lensRadius)
        {
            if (targets == null || targets.Length == 0) return L0SceneSearchAnswer.None;
            if (!artworkRect.Contains(lensCenter)) return L0SceneSearchAnswer.None;
            L0SceneSearchAnswer best = L0SceneSearchAnswer.None;
            float bestDist = float.MaxValue;
            for (int i = 0; i < targets.Length; i++)
            {
                var t = targets[i];
                if (t == null || t.answer == L0SceneSearchAnswer.None) continue;
                Vector2 p = NormalizedToLocal(artworkRect, t.center);
                float dx = p.x - lensCenter.x;
                float dy = p.y - lensCenter.y;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist <= lensRadius && dist < bestDist)
                {
                    bestDist = dist;
                    best = t.answer;
                }
            }
            return best;
        }

        private static Vector2 NormalizedToLocal(Rect rect, Vector2 normalized)
        {
            return new Vector2(
                rect.x + normalized.x * rect.width,
                rect.y + normalized.y * rect.height);
        }

        private static L0SceneSearchTarget FindTarget(L0SceneSearchScene scene, L0SceneSearchAnswer answer)
        {
            if (scene == null || scene.targets == null) return null;
            for (int i = 0; i < scene.targets.Length; i++)
                if (scene.targets[i] != null && scene.targets[i].answer == answer)
                    return scene.targets[i];
            return null;
        }

        // ---- drag handling ----

        public void HandleSearchPointerDown(int pointerId, Vector2 screenPosition, Camera eventCamera)
        {
            if (!Application.isPlaying) return;
            if (_ownerPointerId != int.MinValue) return; // ignore extra fingers
            _ownerPointerId = pointerId;
            _stableAnswer = L0SceneSearchAnswer.None;
            _stableElapsed = 0f;
            _wrongNotified = false;
            if (dockVisuals != null) dockVisuals.gameObject.SetActive(false);
            UpdateLens(screenPosition, eventCamera);
            _curOffset = _desiredOffset;
            _curHalfHeight = _desiredHalfHeight;
            SetLensVisible(true);
        }

        public void HandleSearchDrag(int pointerId, Vector2 screenPosition, Camera eventCamera)
        {
            if (pointerId != _ownerPointerId) return;
            UpdateLens(screenPosition, eventCamera);
        }

        public void HandleSearchPointerUp(int pointerId)
        {
            if (pointerId != _ownerPointerId) return;
            EndSearchVisuals();
        }

        public void CancelSearchInteraction()
        {
            EndSearchVisuals();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && _ownerPointerId != int.MinValue)
                CancelSearchInteraction();
        }

        private string _labelExtentText;
        private float _labelHalfW = 60f;
        private float _labelHalfH = 16f;
        private RectTransform _dockTray;
        private bool _dockPolished;

        private void EnsureDockPolish()
        {
            if (_dockPolished || !Application.isPlaying) return;
            _dockPolished = true;
            if (dockHandle == null || dockVisuals == null) return;

            // widen the actual handle rect so the hit area matches the polished layout
            dockHandle.sizeDelta = new Vector2(340f, 100f);

            // warm tray filling the widened handle, behind the magnifier visuals,
            // reusing the module's existing sliced card sprite
            Sprite traySprite = null;
            var labelImage = focusLabelRoot != null ? focusLabelRoot.GetComponent<Image>() : null;
            if (labelImage != null && labelImage.sprite != null) traySprite = labelImage.sprite;
            if (traySprite == null)
            {
                var hostImage = GetComponent<Image>();
                if (hostImage != null) traySprite = hostImage.sprite;
            }

            var trayGo = new GameObject("DockTray", typeof(RectTransform), typeof(Image));
            _dockTray = trayGo.GetComponent<RectTransform>();
            _dockTray.SetParent(dockHandle, false);
            _dockTray.SetSiblingIndex(0); // behind the magnifier visuals
            _dockTray.anchorMin = Vector2.zero;
            _dockTray.anchorMax = Vector2.one;
            _dockTray.offsetMin = Vector2.zero;
            _dockTray.offsetMax = Vector2.zero;
            var trayImage = trayGo.GetComponent<Image>();
            trayImage.sprite = traySprite;
            trayImage.type = Image.Type.Sliced;
            trayImage.color = new Color(1f, 0.965f, 0.9f, 0.96f);
            trayImage.raycastTarget = false;

            // docked magnifier rendered at a fixed size on the left side of the tray,
            // fully inside the widened handle hit rect
            dockVisuals.anchorMin = new Vector2(0.5f, 0.5f);
            dockVisuals.anchorMax = new Vector2(0.5f, 0.5f);
            dockVisuals.pivot = new Vector2(0.5f, 0.5f);
            dockVisuals.sizeDelta = new Vector2(88f, 88f);
            dockVisuals.anchoredPosition = new Vector2(-113f, 0f);

            // concise bilingual drag-to-search cue filling the remainder of the tray
            if (promptText != null)
            {
                var cueGo = new GameObject("DockCue", typeof(RectTransform), typeof(TextMeshProUGUI));
                var cueRt = cueGo.GetComponent<RectTransform>();
                cueRt.SetParent(_dockTray, false);
                cueRt.anchorMin = new Vector2(0f, 0f);
                cueRt.anchorMax = new Vector2(1f, 1f);
                cueRt.offsetMin = new Vector2(132f, 0f);
                cueRt.offsetMax = new Vector2(-14f, 0f);
                var cue = cueGo.GetComponent<TextMeshProUGUI>();
                cue.font = promptText.font;
                cue.fontSharedMaterial = promptText.fontSharedMaterial;
                cue.fontSize = 20f;
                cue.color = new Color(0.55f, 0.4f, 0.22f, 1f);
                cue.alignment = TextAlignmentOptions.MidlineLeft;
                cue.text = "\u62d6\u52a8\u653e\u5927\u955c\u627e\u4e00\u627e\n<size=70%>Drag to search</size>";
                cue.richText = true;
                cue.raycastTarget = false;
            }
        }

        private void EndSearchVisuals()
        {
            _ownerPointerId = int.MinValue;
            SetLensVisible(false);
            _focusedAnswer = L0SceneSearchAnswer.None;
            _stableAnswer = L0SceneSearchAnswer.None;
            _stableElapsed = 0f;
            _wrongNotified = false;
            if (dockVisuals != null) dockVisuals.gameObject.SetActive(true);
            // solved state intentionally survives release
        }

        private void SetLensVisible(bool visible)
        {
            if (lensRoot != null && lensRoot.gameObject.activeSelf != visible)
                lensRoot.gameObject.SetActive(visible);
            if (lensRing != null && lensRing.gameObject.activeSelf != visible)
                lensRing.gameObject.SetActive(visible);
            if (gripHandle != null && gripHandle.gameObject.activeSelf != visible)
                gripHandle.gameObject.SetActive(visible);
            if (gripConnector != null && gripConnector.gameObject.activeSelf != visible)
                gripConnector.gameObject.SetActive(visible);
            if (!visible && focusLabelRoot != null)
                focusLabelRoot.gameObject.SetActive(false);
        }

        public float gripHandleExtension = 26f;

        public Color ringNeutralColor = new Color(0.98f, 0.72f, 0.28f, 0.55f);
        public Color ringFocusedColor = new Color(0.98f, 0.72f, 0.28f, 1f);

        private void UpdateLens(Vector2 screenPosition, Camera eventCamera)
        {
            if (artworkFrame == null) return;
            Vector2 pointerLocal;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(artworkFrame, screenPosition, eventCamera, out pointerLocal))
                return;
            _lensCenterLocal = pointerLocal + lensPointerOffset;
            Rect rect = artworkFrame.rect;

            if (lensRoot != null)
            {
                lensRoot.anchoredPosition = _lensCenterLocal;
                lensRoot.sizeDelta = Vector2.one * (lensRadius * 2f);
            }
            if (lensRing != null)
            {
                lensRing.anchoredPosition = _lensCenterLocal;
                lensRing.sizeDelta = Vector2.one * (lensRadius * 2f);
            }
            // grip anchored exactly at the actual pointer, on the same down-right offset line toward the lens
            if (gripHandle != null)
                gripHandle.anchoredPosition = pointerLocal;
            if (gripConnector != null)
            {
                // magnifier handle: bridges from the lens rim attachment point along the fixed
                // diagonal and extends a little beyond the pointer
                Vector2 delta = _lensCenterLocal - pointerLocal;
                float dist = delta.magnitude;
                if (dist > 0.001f)
                {
                    Vector2 dir = delta / dist;
                    Vector2 start = _lensCenterLocal - dir * (lensRadius * 0.72f);
                    Vector2 end = pointerLocal - dir * gripHandleExtension;
                    Vector2 span = end - start;
                    gripConnector.anchoredPosition = (start + end) * 0.5f;
                    gripConnector.sizeDelta = new Vector2(span.magnitude, gripConnector.sizeDelta.y);
                    gripConnector.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(span.y, span.x) * Mathf.Rad2Deg);
                }
            }

            _focusedAnswer = FindClosest(
                config != null && config.scene != null ? config.scene.targets : null,
                _lensCenterLocal, rect, lensRadius);

            Vector2 zoomCenter = _lensCenterLocal;
            L0SceneSearchTarget focusedTarget = null;
            if (_focusedAnswer != L0SceneSearchAnswer.None)
            {
                focusedTarget = FindTarget(config.scene, _focusedAnswer);
                if (focusedTarget != null) zoomCenter = NormalizedToLocal(rect, focusedTarget.center);
            }

            var ringGfx = lensRing != null ? lensRing.GetComponent<L0WindowBorderGraphic>() : null;
            if (ringGfx != null)
                ringGfx.color = _focusedAnswer != L0SceneSearchAnswer.None ? ringFocusedColor : ringNeutralColor;

            // desired rendering params: focus offset is exactly the target center relative to the
            // physical lens center (zero when neutral); sampling outside the artwork fades out in the shader
            Vector2 desiredOffset = Vector2.zero;
            float desiredHalfHeight = lensRadius / (1f + L0SceneSearchLensOptics.RadialStrength);
            if (focusedTarget != null && focusedTarget.boundsSize.x > 0f && focusedTarget.boundsSize.y > 0f)
            {
                var sizeLocal = new Vector2(focusedTarget.boundsSize.x * rect.width, focusedTarget.boundsSize.y * rect.height);
                desiredHalfHeight = GetCachedHalfHeight(sizeLocal, lensRadius);
                desiredOffset = zoomCenter - _lensCenterLocal;
            }
            _desiredOffset = desiredOffset;
            _desiredHalfHeight = desiredHalfHeight;

            UpdateFocusLabel(focusedTarget, rect);
        }

        private void UpdateFocusLabel(L0SceneSearchTarget focusedTarget, Rect rect)
        {
            bool show = focusedTarget != null;
            if (focusLabel == null || focusLabelRoot == null) return;
            if (!show)
            {
                focusLabel.text = string.Empty;
                focusLabelRoot.gameObject.SetActive(false);
                return;
            }
            focusLabelRoot.gameObject.SetActive(true);
            string en = focusedTarget.label ?? string.Empty;
            string zh = focusedTarget.labelZh ?? string.Empty;
            focusLabel.text = zh.Length > 0 ? en + "\n" + zh : en;
            // readable lens edge, clamped inside the artwork frame bounds using the
            // label's real half extents so wide bilingual text cannot escape the frame.
            // extents are cached per text change — never re-measured per pointer move
            if (focusLabel.text != _labelExtentText)
            {
                _labelExtentText = focusLabel.text;
                focusLabel.ForceMeshUpdate();
                Vector2 pref = focusLabel.GetPreferredValues(focusLabel.text);
                float realW = focusLabelRoot != null ? focusLabelRoot.rect.width * 0.5f : 0f;
                float realH = focusLabelRoot != null ? focusLabelRoot.rect.height * 0.5f : 0f;
                _labelHalfW = Mathf.Max(40f, realW, pref.x * 0.5f + 14f);
                _labelHalfH = Mathf.Max(14f, realH, pref.y * 0.5f + 8f);
            }
            float halfW = _labelHalfW;
            float halfH = _labelHalfH;
            Vector2 pos = _lensCenterLocal + new Vector2(0f, -(lensRadius + 22f));
            // degenerate window (frame smaller than the label) falls back to rect center
            if (rect.xMin + halfW > rect.xMax - halfW) pos.x = rect.center.x;
            else pos.x = Mathf.Clamp(pos.x, rect.xMin + halfW, rect.xMax - halfW);
            if (rect.yMin + halfH > rect.yMax - halfH) pos.y = rect.center.y;
            else pos.y = Mathf.Clamp(pos.y, rect.yMin + halfH, rect.yMax - halfH);
            focusLabelRoot.anchoredPosition = pos;
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || _lensMat == null || artworkFrame == null) return;
            if (lensRoot == null || !lensRoot.gameObject.activeSelf) return;

            float dt = Time.unscaledDeltaTime;
            float k = 1f - Mathf.Exp(-dt / Mathf.Max(0.01f, renderDamping));
            _curOffset = Vector2.Lerp(_curOffset, _desiredOffset, k);
            _curHalfHeight = Mathf.Lerp(_curHalfHeight, _desiredHalfHeight, k);

            Rect rect = artworkFrame.rect;
            Vector2 focusLocal = _lensCenterLocal + _curOffset;
            // artwork-normalized focus position; the shader converts into texture uv space itself
            var focusUv = new Vector2(
                rect.width > 0.001f ? (focusLocal.x - rect.x) / rect.width : 0.5f,
                rect.height > 0.001f ? (focusLocal.y - rect.y) / rect.height : 0.5f);
            _lensMat.SetVector("_FocusUV", focusUv);
            _lensMat.SetFloat("_HalfHeight", _curHalfHeight);
            _lensMat.SetVector("_ArtworkSize", new Vector2(rect.width, rect.height));
            _lensMat.SetVector("_UVMin", _uvMin);
            _lensMat.SetVector("_UVMax", _uvMax);
            _lensMat.SetFloat("_RadialStrength", L0SceneSearchLensOptics.RadialStrength);

        }

        private void Update()
        {
            if (!Application.isPlaying) return;

            if (_glowElapsed >= 0f && _glowMat != null && glowImage != null)
            {
                _glowElapsed += Time.unscaledDeltaTime;
                float duration = Mathf.Max(0.1f, config != null ? config.openingGlowDuration : 1.15f);
                float phase = Mathf.Clamp01(_glowElapsed / duration);
                if (phase >= 1f)
                {
                    _glowElapsed = -1f;
                    glowImage.gameObject.SetActive(false);
                }
                else
                {
                    float pulse = Mathf.Sin(phase * Mathf.PI);
                    _glowMat.SetFloat("_Intensity", (config != null ? config.openingGlowIntensity : 0.3f) * pulse);
                }
            }

            if (_hintRemaining > 0f)
            {
                _hintRemaining -= Time.unscaledDeltaTime;
                if (_hintRemaining <= 0f && hintRing != null)
                    hintRing.gameObject.SetActive(false);
            }

            if (_passed) return;
            if (_ownerPointerId == int.MinValue) return;
            if (config == null || config.correctAnswer == L0SceneSearchAnswer.None) return;

            if (_focusedAnswer == _stableAnswer)
            {
                if (_focusedAnswer != L0SceneSearchAnswer.None)
                    _stableElapsed += Time.unscaledDeltaTime;
            }
            else
            {
                _stableAnswer = _focusedAnswer;
                _stableElapsed = 0f;
                _wrongNotified = false;
            }

            if (_stableElapsed < holdToPassSeconds) return;

            if (_stableAnswer == config.correctAnswer)
            {
                _passed = true;
                Host?.NotifyChoiceAnswered(true);
                NotifyPassStateChanged();
            }
            else if (_stableAnswer != L0SceneSearchAnswer.None && !_wrongNotified)
            {
                _wrongNotified = true;
                Host?.NotifyChoiceAnswered(false);
            }
        }

        private void RefreshPrompt()
        {
            if (promptText == null) return;
            string word = null;
            if (config != null && config.scene != null && config.correctAnswer != L0SceneSearchAnswer.None)
            {
                var t = FindTarget(config.scene, config.correctAnswer);
                if (t != null) word = string.IsNullOrEmpty(t.label) ? config.correctAnswer.ToString() : t.label;
            }
            if (string.IsNullOrEmpty(word))
            {
                promptText.text = string.Empty;
            }
            else
            {
                promptText.richText = true;
                // visually distinct eyebrow + target word: small warm caps cue, bold target
                promptText.text = "<size=58%><color=#BE8A44>FIND </color></size><b>" + word + "</b>";
            }
        }
    }
}
