using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L0Demo.V14
{
    public class L0ScratchSurface : MonoBehaviour, IInitializePotentialDragHandler, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public L0PopupScratchControllerModule module;

        private const int NoActivePointer = -9999;
        private int _activePointerId = NoActivePointer;

        public void CancelActivePointer()
        {
            _activePointerId = NoActivePointer;
        }

        private void OnDisable()
        {
            _activePointerId = NoActivePointer;
        }

        public void OnInitializePotentialDrag(PointerEventData eventData)
        {
            if (eventData != null) eventData.useDragThreshold = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (module == null || !module.isActiveAndEnabled || eventData == null || eventData.button != PointerEventData.InputButton.Left)
                return;
            if (_activePointerId != NoActivePointer) return;
            _activePointerId = eventData.pointerId;
            module.HandleScratchPointerDown(eventData.position, eventData.pressEventCamera);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (module == null || eventData == null || eventData.pointerId != _activePointerId) return;
            module.HandleScratchDrag(eventData.position, eventData.pressEventCamera);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData == null || eventData.pointerId != _activePointerId) return;
            _activePointerId = NoActivePointer;
            if (module != null) module.HandleScratchPointerUp();
        }
    }

    public class L0PopupScratchControllerModule : L0PopupControllerModuleBase
    {
        [Header("Config")]
        public L0ScratchControllerSettings config = new L0ScratchControllerSettings();

        public override L0PopupModuleSettings Settings => config;
        protected override L0PopupControllerSettingsBase ControllerSettings => config;

        [Header("Layout")]
        public L0PopupModuleLayout layout = new L0PopupModuleLayout();

        public override L0PopupModuleLayout Layout => layout;
        public override float PreferredWidth => Mathf.Max(120f, layout.preferredWidth);
        public override float PreferredHeight => Mathf.Max(40f, layout.preferredHeight);

        [Header("Bindings")]
        public TMP_Text promptText;
        public RectTransform swatchRow;
        public Button[] swatchButtons = new Button[3];
        public Image[] swatchFills = new Image[3];
        public RectTransform[] swatchSelectRings = new RectTransform[3];
        public RectTransform progressTrack;
        public RectTransform progressFill;
        public Image progressFillImage;

        private const int CoverResolution = 160;
        private static readonly Color32 PaperCream = new Color32(250, 244, 228, 255);

        private bool _passed;
        private bool _swatchSelected;
        private int _selectedSwatchIndex = -1;
        private float _clearedRatio;
        private Vector2? _lastScratchUv;

        private L0PopupViewImageModule _boundTarget;
        private RectTransform _overlayRt;
        private Image _overlayImage;
        private L0ScratchSurface _scratchSurface;
        private Texture2D _coverTexture;
        private Sprite _coverSprite;
        private Color32[] _coverPixels;
        private bool[] _erasableMask;
        private int _erasableTotal;
        private int _erasedCount;
        private Coroutine _shakeRoutine;

        public override bool IsPassed => _passed;
        public float ClearedRatio => _clearedRatio;
        public bool IsBrushUnlocked => config.mode == L0ScratchMode.WipeStateChange || _swatchSelected;

        private void Reset()
        {
            layout.preferredWidth = 360f;
            layout.preferredHeight = 64f;
        }

        private void Awake()
        {
            BindSwatchButtons();
            if (Application.isPlaying)
            {
                ApplyInspectorToView();
                SetupRuntimeOverlay();
            }
        }

        private void OnEnable()
        {
            BindSwatchButtons();
            if (Application.isPlaying)
            {
                ApplyInspectorToView();
                SetupRuntimeOverlay();
            }
        }

        private void OnDisable()
        {
            CleanupRuntimeOverlay();
        }

        private void OnDestroy()
        {
            CleanupRuntimeOverlay();
        }

        protected override void OnValidate()
        {
            if (config != null)
            {
                config.clearThreshold = Mathf.Clamp(config.clearThreshold, 0.2f, 0.95f);
                config.brushRadius = Mathf.Clamp(config.brushRadius, 8f, 64f);
                int maxIdx = config.swatchColors != null && config.swatchColors.Length > 0 ? config.swatchColors.Length - 1 : 0;
                config.correctSwatchIndex = Mathf.Clamp(config.correctSwatchIndex, 0, maxIdx);
            }
            ClampSettings();
        }

        public override void ApplySettings(L0PopupModuleSettings settings)
        {
            if (settings is L0ScratchControllerSettings s)
            {
                config = (L0ScratchControllerSettings)s.Clone();
                ApplyInspectorToView();
                if (Application.isPlaying) ResetModule();
            }
        }

        public override void ApplyInspectorToView()
        {
            BindSwatchButtons();
            bool useSwatches = config != null && config.mode == L0ScratchMode.ColorWithSwatch;
            if (promptText != null)
                promptText.text = config != null ? (config.promptLabel ?? string.Empty) : string.Empty;

            if (swatchRow != null)
                swatchRow.gameObject.SetActive(useSwatches);

            if (useSwatches && swatchButtons != null)
            {
                int colorCount = config.swatchColors != null ? config.swatchColors.Length : 0;
                for (int i = 0; i < swatchButtons.Length; i++)
                {
                    bool active = i < colorCount;
                    if (swatchButtons[i] != null) swatchButtons[i].gameObject.SetActive(active);
                    if (active && swatchFills != null && i < swatchFills.Length && swatchFills[i] != null)
                        swatchFills[i].color = config.swatchColors[i];
                    if (swatchSelectRings != null && i < swatchSelectRings.Length && swatchSelectRings[i] != null)
                        swatchSelectRings[i].gameObject.SetActive(active && i == _selectedSwatchIndex);
                }
            }

            UpdateProgressVisual();
        }

        public override void ResetModule()
        {
            ClearClickCooldowns();
            if (_shakeRoutine != null)
            {
                StopCoroutine(_shakeRoutine);
                _shakeRoutine = null;
            }
            _passed = false;
            _swatchSelected = config != null && config.mode == L0ScratchMode.WipeStateChange;
            _selectedSwatchIndex = -1;
            _clearedRatio = 0f;
            _lastScratchUv = null;
            StopTargetsAudio();
            ApplyInspectorToView();
            if (Application.isPlaying)
                SetupRuntimeOverlay();
        }

        public override void OnHelpRequested(int helpLevel)
        {
            if (_passed || config == null || config.mode != L0ScratchMode.ColorWithSwatch) return;
            int idx = Mathf.Clamp(config.correctSwatchIndex, 0, (swatchSelectRings?.Length ?? 1) - 1);
            if (swatchSelectRings != null && idx >= 0 && idx < swatchSelectRings.Length && swatchSelectRings[idx] != null)
                swatchSelectRings[idx].gameObject.SetActive(true);
        }

        public void SelectSwatch(int index)
        {
            if (!Application.isPlaying || _passed || config == null || config.mode != L0ScratchMode.ColorWithSwatch)
                return;
            int count = config.swatchColors != null ? config.swatchColors.Length : 0;
            if (index < 0 || index >= count) return;

            int correct = Mathf.Clamp(config.correctSwatchIndex, 0, Mathf.Max(0, count - 1));
            bool isCorrect = index == correct;
            Host?.NotifyChoiceAnswered(isCorrect);
            if (!isCorrect)
            {
                if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
                if (swatchButtons != null && index < swatchButtons.Length && swatchButtons[index] != null)
                    _shakeRoutine = StartCoroutine(ShakeTransformRoutine(swatchButtons[index].transform as RectTransform));
                return;
            }

            _selectedSwatchIndex = index;
            _swatchSelected = true;
            if (progressFillImage != null)
            {
                Color c = config.swatchColors[index];
                c.a = 1f;
                progressFillImage.color = c;
            }
            ApplyInspectorToView();
        }

        public void HandleScratchPointerDown(Vector2 screenPosition, Camera eventCamera)
        {
            if (!Application.isPlaying || _passed) return;
            if (!IsBrushUnlocked)
            {
                if (swatchRow != null)
                {
                    if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
                    _shakeRoutine = StartCoroutine(ShakeTransformRoutine(swatchRow));
                }
                return;
            }

            if (TryScreenToCoverUv(screenPosition, eventCamera, out Vector2 uv))
            {
                _lastScratchUv = uv;
                PaintScratchSegment(uv, uv);
            }
        }

        public void HandleScratchDrag(Vector2 screenPosition, Camera eventCamera)
        {
            if (!Application.isPlaying || _passed || !IsBrushUnlocked) return;
            if (TryScreenToCoverUv(screenPosition, eventCamera, out Vector2 uv))
            {
                Vector2 from = _lastScratchUv ?? uv;
                _lastScratchUv = uv;
                PaintScratchSegment(from, uv);
            }
        }

        public void HandleScratchPointerUp()
        {
            _lastScratchUv = null;
        }

        public void SimulateScratchStroke(Vector2 uvStart, Vector2 uvEnd, int steps = 12)
        {
            if (!Application.isPlaying) return;
            if (_coverPixels == null) SetupRuntimeOverlay();
            if (!IsBrushUnlocked && config != null && config.mode == L0ScratchMode.ColorWithSwatch)
                SelectSwatch(config.correctSwatchIndex);
            steps = Mathf.Max(2, steps);
            Vector2 prev = uvStart;
            for (int i = 1; i <= steps; i++)
            {
                Vector2 cur = Vector2.Lerp(uvStart, uvEnd, (float)i / steps);
                PaintScratchSegment(prev, cur);
                prev = cur;
                if (_passed) break;
            }
            _lastScratchUv = null;
        }

        private void SetupRuntimeOverlay()
        {
            CleanupRuntimeOverlay();
            if (!Application.isPlaying || !isActiveAndEnabled) return;

            var targetView = FindAboveViewImage();
            if (targetView == null)
            {
                var views = new System.Collections.Generic.List<L0PopupViewImageModule>();
                CollectTargetViewImages(views);
                if (views.Count > 0) targetView = views[0];
            }
            if (targetView == null) return;

            _boundTarget = targetView;
            targetView.ApplyInspectorToView();
            RectTransform stageRt = targetView.sequenceViewRect != null
                ? targetView.sequenceViewRect
                : targetView.transform as RectTransform;
            if (stageRt == null) return;

            BuildCoverTextureFromTarget(targetView);

            int lastFrame = targetView.sequencePlayer != null ? Mathf.Max(0, targetView.sequencePlayer.GetFrameCount() - 1) : 3;
            targetView.SetAnimationFrame(lastFrame, this);

            var go = new GameObject("L0ScratchOverlay", typeof(RectTransform), typeof(Image), typeof(L0ScratchSurface));
            _overlayRt = go.GetComponent<RectTransform>();
            _overlayRt.SetParent(stageRt, false);
            _overlayRt.anchorMin = Vector2.zero;
            _overlayRt.anchorMax = Vector2.one;
            _overlayRt.offsetMin = Vector2.zero;
            _overlayRt.offsetMax = Vector2.zero;
            _overlayRt.localScale = Vector3.one;
            _overlayRt.SetAsLastSibling();

            _overlayImage = go.GetComponent<Image>();
            _overlayImage.sprite = _coverSprite;
            _overlayImage.preserveAspect = true;
            _overlayImage.raycastTarget = true;

            _scratchSurface = go.GetComponent<L0ScratchSurface>();
            _scratchSurface.module = this;
        }

        private void CleanupRuntimeOverlay()
        {
            if (_scratchSurface != null) _scratchSurface.CancelActivePointer();
            if (_overlayRt != null)
            {
                if (Application.isPlaying) Destroy(_overlayRt.gameObject);
                else DestroyImmediate(_overlayRt.gameObject);
            }
            if (_coverSprite != null)
            {
                if (Application.isPlaying) Destroy(_coverSprite);
                else DestroyImmediate(_coverSprite);
            }
            if (_coverTexture != null)
            {
                if (Application.isPlaying) Destroy(_coverTexture);
                else DestroyImmediate(_coverTexture);
            }

            _overlayRt = null;
            _overlayImage = null;
            _scratchSurface = null;
            _coverSprite = null;
            _coverTexture = null;
            _coverPixels = null;
            _erasableMask = null;
            _boundTarget = null;
        }

        private void BuildCoverTextureFromTarget(L0PopupViewImageModule targetView)
        {
            int w = CoverResolution;
            int h = CoverResolution;
            Sprite srcSprite = targetView.config != null ? targetView.config.sprite : null;
            int cols = targetView.config != null && targetView.config.useSpriteSheetAnimation ? Mathf.Max(1, targetView.config.columns) : 1;
            int rows = targetView.config != null && targetView.config.useSpriteSheetAnimation ? Mathf.Max(1, targetView.config.rows) : 1;

            Color32[] frame0 = null;
            Color32[] frameLast = null;
            if (srcSprite != null && srcSprite.texture != null)
            {
                Rect srcRect = srcSprite.textureRect;
                float cellW = Mathf.Max(1f, srcRect.width / cols);
                float cellH = Mathf.Max(1f, srcRect.height / rows);
                float aspect = cellW / cellH;
                if (aspect >= 1f)
                {
                    w = CoverResolution;
                    h = Mathf.Max(48, Mathf.RoundToInt(CoverResolution / aspect));
                }
                else
                {
                    h = CoverResolution;
                    w = Mathf.Max(48, Mathf.RoundToInt(CoverResolution * aspect));
                }

                Rect f0Rect = new Rect(srcRect.x, srcRect.y + (rows - 1) * cellH, cellW, cellH);
                Rect fLastRect = new Rect(srcRect.x + (cols - 1) * cellW, srcRect.y, cellW, cellH);
                frame0 = SampleTextureRegion(srcSprite.texture, f0Rect, w, h);
                frameLast = SampleTextureRegion(srcSprite.texture, fLastRect, w, h);
            }

            int total = w * h;
            _coverPixels = new Color32[total];
            _erasableMask = new bool[total];
            _erasableTotal = 0;
            _erasedCount = 0;

            bool sketchMode = config != null && config.mode == L0ScratchMode.ColorWithSwatch;
            for (int i = 0; i < total; i++)
            {
                Color32 c0 = frame0 != null ? frame0[i] : new Color32(235, 230, 218, 255);
                Color32 c3 = frameLast != null ? frameLast[i] : c0;
                byte maxA = c0.a > c3.a ? c0.a : c3.a;

                if (maxA > 20)
                {
                    _erasableMask[i] = true;
                    _erasableTotal++;
                    if (sketchMode)
                    {
                        if (c0.a > 24)
                        {
                            float lum = (0.299f * c0.r + 0.587f * c0.g + 0.114f * c0.b) / 255f;
                            byte gray = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(95f, 246f, lum)), 70, 250);
                            _coverPixels[i] = new Color32(gray, (byte)Mathf.Min(252, gray + 2), (byte)Mathf.Max(65, gray - 4), maxA);
                        }
                        else
                        {
                            _coverPixels[i] = new Color32(PaperCream.r, PaperCream.g, PaperCream.b, maxA);
                        }
                    }
                    else
                    {
                        _coverPixels[i] = c0.a > 20 ? c0 : new Color32(PaperCream.r, PaperCream.g, PaperCream.b, maxA);
                    }
                }
                else
                {
                    _coverPixels[i] = new Color32(0, 0, 0, 0);
                }
            }

            if (_erasableTotal < 64)
            {
                _erasableTotal = 0;
                for (int i = 0; i < total; i++)
                {
                    _erasableMask[i] = true;
                    _erasableTotal++;
                    _coverPixels[i] = new Color32(232, 226, 210, 245);
                }
            }

            _coverTexture = new Texture2D(w, h, TextureFormat.RGBA32, false);
            _coverTexture.wrapMode = TextureWrapMode.Clamp;
            _coverTexture.filterMode = FilterMode.Bilinear;
            _coverTexture.SetPixels32(_coverPixels);
            _coverTexture.Apply(false);
            _coverSprite = Sprite.Create(_coverTexture, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Color32[] SampleTextureRegion(Texture2D source, Rect pixelRect, int outW, int outH)
        {
            var fullRt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            Texture2D cropped = null;
            RenderTexture scaledRt = null;
            Texture2D scaledTex = null;
            try
            {
                Graphics.Blit(source, fullRt);
                RenderTexture.active = fullRt;
                int rx = Mathf.Clamp(Mathf.RoundToInt(pixelRect.x), 0, Mathf.Max(0, source.width - 1));
                int ry = Mathf.Clamp(Mathf.RoundToInt(pixelRect.y), 0, Mathf.Max(0, source.height - 1));
                int rw = Mathf.Clamp(Mathf.RoundToInt(pixelRect.width), 1, source.width - rx);
                int rh = Mathf.Clamp(Mathf.RoundToInt(pixelRect.height), 1, source.height - ry);

                Vector2 scale = new Vector2((float)rw / source.width, (float)rh / source.height);
                Vector2 offset = new Vector2((float)rx / source.width, (float)ry / source.height);
                scaledRt = RenderTexture.GetTemporary(outW, outH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(fullRt, scaledRt, scale, offset);

                RenderTexture.active = scaledRt;
                scaledTex = new Texture2D(outW, outH, TextureFormat.RGBA32, false);
                scaledTex.ReadPixels(new Rect(0, 0, outW, outH), 0, 0, false);
                scaledTex.Apply(false);
                return scaledTex.GetPixels32();
            }
            catch
            {
                return null;
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(fullRt);
                if (scaledRt != null) RenderTexture.ReleaseTemporary(scaledRt);
                if (cropped != null) DestroyImmediate(cropped);
                if (scaledTex != null) DestroyImmediate(scaledTex);
            }
        }

        private bool TryScreenToCoverUv(Vector2 screenPosition, Camera eventCamera, out Vector2 uv)
        {
            uv = Vector2.zero;
            if (_overlayRt == null || _coverTexture == null) return false;
            Camera cam = eventCamera;
            var canvas = GetComponentInParent<Canvas>();
            if (cam == null && canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                cam = canvas.worldCamera;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_overlayRt, screenPosition, cam, out Vector2 local))
                return false;

            Rect rect = _overlayRt.rect;
            if (rect.width <= 1f || rect.height <= 1f) return false;

            float texAspect = (float)_coverTexture.width / Mathf.Max(1, _coverTexture.height);
            float rectAspect = rect.width / rect.height;
            float fitW = rect.width;
            float fitH = rect.height;
            if (rectAspect > texAspect)
                fitW = fitH * texAspect;
            else
                fitH = fitW / texAspect;

            float minX = rect.center.x - fitW * 0.5f;
            float minY = rect.center.y - fitH * 0.5f;
            float u = (local.x - minX) / Mathf.Max(1f, fitW);
            float v = (local.y - minY) / Mathf.Max(1f, fitH);
            if (u < -0.08f || u > 1.08f || v < -0.08f || v > 1.08f) return false;
            uv = new Vector2(Mathf.Clamp01(u), Mathf.Clamp01(v));
            return true;
        }

        private void PaintScratchSegment(Vector2 uvFrom, Vector2 uvTo)
        {
            if (_coverTexture == null || _coverPixels == null || _erasableMask == null || _passed) return;
            int w = _coverTexture.width;
            int h = _coverTexture.height;
            float uiWidth = _overlayRt != null && _overlayRt.rect.width > 1f ? _overlayRt.rect.width : 280f;
            float radiusPx = Mathf.Max(5f, (config != null ? config.brushRadius : 22f) * (w / Mathf.Max(80f, uiWidth)));
            float rSq = radiusPx * radiusPx;

            Vector2 p0 = new Vector2(uvFrom.x * (w - 1), uvFrom.y * (h - 1));
            Vector2 p1 = new Vector2(uvTo.x * (w - 1), uvTo.y * (h - 1));
            float dist = Vector2.Distance(p0, p1);
            int samples = Mathf.Max(1, Mathf.CeilToInt(dist / Mathf.Max(1.5f, radiusPx * 0.35f)));
            bool dirty = false;

            for (int s = 0; s <= samples; s++)
            {
                Vector2 center = Vector2.Lerp(p0, p1, samples == 0 ? 1f : (float)s / samples);
                int minX = Mathf.Max(0, Mathf.FloorToInt(center.x - radiusPx));
                int maxX = Mathf.Min(w - 1, Mathf.CeilToInt(center.x + radiusPx));
                int minY = Mathf.Max(0, Mathf.FloorToInt(center.y - radiusPx));
                int maxY = Mathf.Min(h - 1, Mathf.CeilToInt(center.y + radiusPx));

                for (int y = minY; y <= maxY; y++)
                {
                    float dy = y - center.y;
                    int rowOffset = y * w;
                    for (int x = minX; x <= maxX; x++)
                    {
                        float dx = x - center.x;
                        float dSq = dx * dx + dy * dy;
                        if (dSq > rSq) continue;

                        int idx = rowOffset + x;
                        byte curA = _coverPixels[idx].a;
                        if (curA == 0) continue;

                        float normD = Mathf.Sqrt(dSq) / radiusPx;
                        byte maxAllowedA = normD < 0.72f ? (byte)0 : (byte)Mathf.RoundToInt(Mathf.InverseLerp(0.72f, 1f, normD) * curA);
                        if (maxAllowedA < curA)
                        {
                            bool wasCounted = _erasableMask[idx] && curA >= 40;
                            _coverPixels[idx].a = maxAllowedA;
                            if (wasCounted && maxAllowedA < 40) _erasedCount++;
                            dirty = true;
                        }
                    }
                }
            }

            if (!dirty) return;
            _coverTexture.SetPixels32(_coverPixels);
            _coverTexture.Apply(false);

            _clearedRatio = _erasableTotal > 0 ? Mathf.Clamp01((float)_erasedCount / _erasableTotal) : 1f;
            UpdateProgressVisual();
            SetTargetsTriggered(true);

            float threshold = config != null ? config.clearThreshold : 0.5f;
            if (_clearedRatio >= threshold)
                CompleteScratch();
        }

        private void CompleteScratch()
        {
            if (_passed) return;
            _passed = true;
            _clearedRatio = 1f;
            UpdateProgressVisual();
            if (_overlayImage != null) _overlayImage.enabled = false;
            SetTargetsTriggered(true);
            if (config != null && config.mode == L0ScratchMode.ColorWithSwatch)
                DriveTargetsFrameRange(1, 3, 0.5f);
            else
                DriveTargetsFullAnimationOnce();
            TriggerTargetsAudio();
            NotifyPassStateChanged();
        }

        private void UpdateProgressVisual()
        {
            if (progressFill == null || progressTrack == null) return;
            float ratio = _passed ? 1f : Mathf.Clamp01(_clearedRatio / Mathf.Max(0.2f, config != null ? config.clearThreshold : 0.5f));
            progressFill.anchorMin = new Vector2(0f, 0f);
            progressFill.anchorMax = new Vector2(Mathf.Clamp01(ratio), 1f);
            progressFill.offsetMin = Vector2.zero;
            progressFill.offsetMax = Vector2.zero;
        }

        private void BindSwatchButtons()
        {
            if (swatchButtons == null) return;
            for (int i = 0; i < swatchButtons.Length; i++)
            {
                int idx = i;
                if (swatchButtons[i] == null) continue;
                swatchButtons[i].onClick.RemoveAllListeners();
                swatchButtons[i].onClick.AddListener(() => SelectSwatch(idx));
            }
        }

        private IEnumerator ShakeTransformRoutine(RectTransform rt)
        {
            if (rt == null) yield break;
            Vector2 origin = rt.anchoredPosition;
            float elapsed = 0f;
            const float duration = 0.45f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float x = Mathf.Sin(t * Mathf.PI * 6f) * (1f - t) * 10f;
                rt.anchoredPosition = origin + new Vector2(x, 0f);
                yield return null;
            }
            rt.anchoredPosition = origin;
            _shakeRoutine = null;
        }
    }
}
