using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace L0Demo
{
    public static class L0UI
    {
        public const float Scale = 2f;
        public const float RefW = 1024f;
        public const float RefH = 768f;
        private static readonly Dictionary<string, int> ChildOrdinals = new Dictionary<string, int>();
        private static bool _reuseExisting;

        public static void BeginBuild()
        {
            _reuseExisting = true;
            ChildOrdinals.Clear();
        }

        public static void EndBuild()
        {
            _reuseExisting = false;
            ChildOrdinals.Clear();
        }

        private static RectTransform GetChild(Transform parent, string name, out bool created)
        {
            if (_reuseExisting)
            {
                string key = parent.GetInstanceID() + ":" + name;
                ChildOrdinals.TryGetValue(key, out int ordinal);
                ChildOrdinals[key] = ordinal + 1;
                int found = 0;
                for (int i = 0; i < parent.childCount; i++)
                {
                    var child = parent.GetChild(i);
                    if (child.name != name) continue;
                    if (found++ == ordinal)
                    {
                        created = false;
                        child.gameObject.SetActive(true);
                        return child as RectTransform;
                    }
                }
            }

            created = true;
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        // ---- screen-space absolute (1024x768 top-left) -------------------
        public static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = GetChild(parent, name, out bool created);
            if (!created) return rt;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w * Scale, h * Scale);
            rt.anchoredPosition = new Vector2((x + w * 0.5f - RefW * 0.5f) * Scale,
                                             -(y + h * 0.5f - RefH * 0.5f) * Scale);
            return rt;
        }

        public static RectTransform Full(Transform parent, string name)
        {
            var rt = GetChild(parent, name, out bool created);
            if (!created) return rt;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        // ---- parent-local top-left (used inside widgets) ------------------
        public static RectTransform Local(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = GetChild(parent, name, out bool created);
            if (!created) return rt;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(w * Scale, h * Scale);
            rt.anchoredPosition = new Vector2(x * Scale, -y * Scale);
            return rt;
        }

        public static RectTransform LocalFull(Transform parent, string name)
        {
            var rt = GetChild(parent, name, out bool created);
            if (!created) return rt;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        // ---- component factories -----------------------------------------
        public static Image MakeImage(RectTransform rt, Color color, string spriteKey = null, bool sliced = false, bool preserve = false)
        {
            var img = rt.gameObject.GetOrAdd<Image>();
            img.color = color;
            img.raycastTarget = false;
            if (!string.IsNullOrEmpty(spriteKey))
            {
                var sprite = L0DemoContext.Current?.Sprite(spriteKey);
                if (sprite != null)
                {
                    img.sprite = sprite;
                    img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
                    img.preserveAspect = preserve;
                }
            }
            return img;
        }

        public static TextMeshProUGUI MakeText(RectTransform rt, string text, float size, Color color,
                                               TextAlignmentOptions align, bool bold = false, bool wrap = true)
        {
            var t = rt.gameObject.GetOrAdd<TextMeshProUGUI>();
            var ctx = L0DemoContext.Current;
            if (ctx != null)
            {
                var arcadeFont = rt.GetComponentInParent<L0ArcadeScreen>() != null ? ctx.Config?.arcadeBodyFont : null;
                if (arcadeFont != null) t.font = arcadeFont;
                else if (ctx.Font != null) t.font = ctx.Font;
            }
            t.text = text;
            t.fontSize = size * Scale;
            t.color = color;
            t.alignment = align;
            t.enableWordWrapping = wrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.extraPadding = true;
            return t;
        }

        public static Button MakeButton(RectTransform rt, Image graphic, Action onClick)
        {
            graphic.raycastTarget = true;
            var btn = rt.gameObject.GetOrAdd<Button>();
            btn.onClick.RemoveAllListeners();
            btn.targetGraphic = graphic;
            btn.transition = Selectable.Transition.None;
            graphic.canvasRenderer.SetColor(Color.white);
            if (onClick != null)
            {
                float lastClick = -1f;
                btn.onClick.AddListener(() =>
                {
                    if (Time.unscaledTime - lastClick < 0.18f)
                    {
                        Debug.LogWarning("[L0] duplicate button click ignored on " + rt.name);
                        return;
                    }
                    lastClick = Time.unscaledTime;
                    onClick();
                });
            }
            rt.gameObject.GetOrAdd<L0ButtonFeel>();
            return btn;
        }

        // ---- absolute wrappers -------------------------------------------
        public static Image Img(Transform parent, string name, float x, float y, float w, float h,
                                Color color, string spriteKey = null, bool sliced = false, bool preserve = false)
            => MakeImage(Node(parent, name, x, y, w, h), color, spriteKey, sliced, preserve);

        public static Image FullImg(Transform parent, string name, Color color, string spriteKey = null, bool preserve = false)
            => MakeImage(Full(parent, name), color, spriteKey, false, preserve);

        public static TextMeshProUGUI Txt(Transform parent, string name, string text, float x, float y, float w, float h,
                                          float size, Color color, TextAlignmentOptions align,
                                          bool bold = false, bool wrap = true)
            => MakeText(Node(parent, name, x, y, w, h), text, size, color, align, bold, wrap);

        public static TextMeshProUGUI FullTxt(Transform parent, string name, string text, float size, Color color,
                                              TextAlignmentOptions align, bool bold = false, bool wrap = true)
            => MakeText(Full(parent, name), text, size, color, align, bold, wrap);

        public static Button Btn(Transform parent, string name, float x, float y, float w, float h,
                                 Color color, float radius, string spriteKey, Action onClick)
        {
            var rt = Node(parent, name, x, y, w, h);
            var img = MakeImage(rt, color, spriteKey, true);
            return MakeButton(rt, img, onClick);
        }

        public static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w * Scale, h * Scale);
            rt.anchoredPosition = new Vector2((x + w * 0.5f - RefW * 0.5f) * Scale,
                                             -(y + h * 0.5f - RefH * 0.5f) * Scale);
        }

        public static void SyncUnitPager(Transform root, List<Button> buttons, List<Image> bars, int visibleCount, int activeIndex, Action<int> select)
        {
            for (int i = buttons.Count; i < visibleCount; i++)
            {
                int index = i;
                var button = Btn(root, "Pager" + i, 369f + i * 82f, 708.6f, 75f, 44f, new Color(1, 1, 1, 0.01f), 8, "ui.rounded.8", () => select(index));
                bars.Add(LImg(button.transform, "Bar", 0f, 19f, 75f, 5f, L0Colors.Hex("#627759"), "ui.rounded.8", true));
                buttons.Add(button);
            }

            const float gap = 8f;
            float slot = Mathf.Min(75f, (370f - gap * (visibleCount - 1)) / visibleCount);
            float total = visibleCount * slot + gap * (visibleCount - 1);
            bool classic = visibleCount == 3;
            bool relayout = !classic || buttons.Count > 3;
            float start = classic ? 369f : 240f + (370f - total) * 0.5f;
            float pitch = classic ? 82f : slot + gap;
            float width = classic ? 75f : slot;
            for (int i = 0; i < buttons.Count; i++)
            {
                bool on = i < visibleCount;
                buttons[i].gameObject.SetActive(on);
                if (!on) continue;
                if (relayout)
                {
                    Place((RectTransform)buttons[i].transform, start + i * pitch, 708.6f, width, 44f);
                    bars[i].rectTransform.sizeDelta = new Vector2(width * Scale, 5f * Scale);
                }
                bars[i].color = i == activeIndex ? L0Colors.Hex("#53694c") : new Color(0.384f, 0.467f, 0.349f, 0.16f);
            }
        }

        // ---- local wrappers ----------------------------------------------
        public static Image LImg(Transform parent, string name, float x, float y, float w, float h,
                                 Color color, string spriteKey = null, bool sliced = false, bool preserve = false)
            => MakeImage(Local(parent, name, x, y, w, h), color, spriteKey, sliced, preserve);

        public static Image LFullImg(Transform parent, string name, Color color, string spriteKey = null, bool preserve = false)
            => MakeImage(LocalFull(parent, name), color, spriteKey, false, preserve);

        public static TextMeshProUGUI LTxt(Transform parent, string name, string text, float x, float y, float w, float h,
                                           float size, Color color, TextAlignmentOptions align,
                                           bool bold = false, bool wrap = true)
            => MakeText(Local(parent, name, x, y, w, h), text, size, color, align, bold, wrap);

        public static TextMeshProUGUI LFullTxt(Transform parent, string name, string text, float size, Color color,
                                               TextAlignmentOptions align, bool bold = false, bool wrap = true)
            => MakeText(LocalFull(parent, name), text, size, color, align, bold, wrap);

        public static Button LBtn(Transform parent, string name, float x, float y, float w, float h,
                                  Color color, float radius, string spriteKey, Action onClick)
        {
            var rt = Local(parent, name, x, y, w, h);
            var img = MakeImage(rt, color, spriteKey, true);
            return MakeButton(rt, img, onClick);
        }

        public static SVGImage Svg(Transform parent, string name, float x, float y, float w, float h,
                                   Color color, string key, bool sliced = false, bool preserve = false)
        {
            var rt = Node(parent, name, x, y, w, h);
            var svg = rt.gameObject.GetOrAdd<SVGImage>();
            svg.sprite = L0DemoContext.Current?.Vector(key);
            svg.color = color;
            svg.raycastTarget = false;
            svg.preserveAspect = preserve;
            return svg;
        }

        public static SVGImage LSvg(Transform parent, string name, float x, float y, float w, float h,
                                    Color color, string key, bool sliced = false, bool preserve = false)
        {
            var rt = Local(parent, name, x, y, w, h);
            var svg = rt.gameObject.GetOrAdd<SVGImage>();
            svg.sprite = L0DemoContext.Current?.Vector(key);
            svg.color = color;
            svg.raycastTarget = false;
            svg.preserveAspect = preserve;
            return svg;
        }

        public static void SetIcon(Graphic graphic, string key, bool preserve = false)
        {
            if (graphic == null) return;
            var ctx = L0DemoContext.Current;
            if (graphic is Image img)
            {
                var s = ctx?.Sprite(key);
                if (s != null) { img.sprite = s; img.preserveAspect = preserve; }
            }
            else if (graphic is SVGImage svg)
            {
                var s = ctx?.Vector(key);
                if (s != null) { svg.sprite = s; svg.preserveAspect = preserve; }
            }
        }

        public static CanvasGroup Group(GameObject go)
        {
            var g = go.GetComponent<CanvasGroup>();
            return g != null ? g : go.AddComponent<CanvasGroup>();
        }

        // ---- vector (SVG) wrappers ---------------------------------------
        public static SVGImage MakeSvg(RectTransform rt, string key, Color? tint = null, bool preserve = true)
        {
            var img = rt.gameObject.GetOrAdd<SVGImage>();
            img.sprite = L0VectorArt.Resolve(key);
            img.color = tint ?? Color.white;
            img.preserveAspect = preserve;
            img.raycastTarget = false;
            var mat = L0DemoContext.Current != null && L0DemoContext.Current.Config != null
                ? L0DemoContext.Current.Config.vectorMaterial
                : null;
            if (mat != null) img.material = mat;
            return img;
        }

        public static SVGImage Svg(Transform parent, string name, float x, float y, float w, float h,
                                   string key, Color? tint = null, bool preserve = true)
            => MakeSvg(Node(parent, name, x, y, w, h), key, tint, preserve);

        public static SVGImage LocalSvg(Transform parent, string name, float x, float y, float w, float h,
                                        string key, Color? tint = null, bool preserve = true)
            => MakeSvg(Local(parent, name, x, y, w, h), key, tint, preserve);

        public static SVGImage FullSvg(Transform parent, string name, string key, Color? tint = null, bool preserve = true)
            => MakeSvg(Full(parent, name), key, tint, preserve);

        public static void SetSvg(SVGImage img, string key, Color? tint = null)
        {
            if (img == null) return;
            img.sprite = L0VectorArt.Resolve(key);
            img.color = tint ?? Color.white;
        }

        public static void SetSprite(Image img, string key, bool preserve = false)
        {
            if (img == null) return;
            var s = L0DemoContext.Current?.Sprite(key);
            if (s == null) return;
            img.sprite = s;
            img.preserveAspect = preserve;
        }

        public static Image LocalPng(Transform parent, string name, float x, float y, float w, float h, string key)
        {
            var image = LImg(parent, name, x, y, w, h, Color.white);
            SetPng(image, key);
            return image;
        }

        public static void SetPng(Image image, string key)
        {
            if (image == null) return;
            image.sprite = L0DemoContext.Current?.Sprite(key);
            image.preserveAspect = true;
            image.enabled = image.sprite != null;
            if (image.sprite == null) Debug.LogError("[L0] Missing HTML sprite: " + key);
        }

        public static void SetAlpha(CanvasGroup g, float a)
        {
            if (g == null) return;
            g.alpha = a;
            g.blocksRaycasts = a > 0.5f;
            g.interactable = a > 0.5f;
        }

        public static void SetFill(Image fill, float x, float y, float fullWidth, float height, float ratio)
        {
            if (fill == null) return;
            var rt = fill.rectTransform;
            rt.sizeDelta = new Vector2(fullWidth * Scale * Mathf.Clamp01(ratio), rt.sizeDelta.y);
        }

        public static string Stars(int n) => n.ToString();
    }

    public static class L0ComponentExtensions
    {
        public static T GetOrAdd<T>(this GameObject gameObject) where T : Component
        {
            var component = gameObject.GetComponent<T>();
            return component != null ? component : gameObject.AddComponent<T>();
        }
    }

}
