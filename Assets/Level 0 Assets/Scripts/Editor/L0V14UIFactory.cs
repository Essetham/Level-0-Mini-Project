using System;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Unity.VectorGraphics;

namespace L0Demo.V14.EditorTools
{
    /// <summary>Editor-time UI factory for the 1.4 scene/prefab builders.</summary>
    public static class L0V14UIFactory
    {
        public const string ArtDir = "Assets/Level 0 Assets/Art/UI14";
        public const string FontPath = "Assets/Deer/AssetsHotfix/BaseAssets/Font/ChillRoundGothic_Medium SDF.asset";

        private static TMP_FontAsset _font;

        public static TMP_FontAsset Font
        {
            get
            {
                if (_font == null) _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
                return _font;
            }
        }

        private static L0VectorMap _vectorMap;
        private static System.Collections.Generic.Dictionary<string, float> _pads;

        public static void ResetPadCache()
        {
            _pads = null;
        }

        public static float Pad(string spriteKey)
        {
            if (_pads == null)
            {
                _pads = new System.Collections.Generic.Dictionary<string, float>();
                var manifest = AssetDatabase.LoadAssetAtPath<TextAsset>(ArtDir + "/manifest.json");
                if (manifest != null)
                {
                    var json = JsonUtility.FromJson<PadManifest>(manifest.text);
                    if (json != null && json.entries != null)
                        foreach (var e in json.entries)
                            if (!string.IsNullOrEmpty(e.name)) _pads[e.name] = e.pad / 2f;
                }
            }
            return _pads.TryGetValue(spriteKey, out var pad) ? pad : 0f;
        }

        [System.Serializable]
        private class PadEntry { public string name; public float pad; }
        [System.Serializable]
        private class PadManifest { public PadEntry[] entries; }

        public static Sprite Vector(string key)
        {
            if (_vectorMap == null)
                _vectorMap = AssetDatabase.LoadAssetAtPath<L0VectorMap>("Assets/Level 0 Assets/Data/L0VectorMap.asset");
            return _vectorMap != null ? _vectorMap.Resolve(key) : null;
        }

        public static SVGImage Icon(Transform parent, string name, float x, float y, float w, float h,
                                    Color color, string key)
        {
            var svg = L0UI.LSvg(parent, name, x, y, w, h, color, key, false, true);
            var sprite = Vector(key);
            if (sprite != null) svg.sprite = sprite;
            return svg;
        }

        public static Image Solid(Transform parent, string name, Color color, bool raycast = true)
        {
            var rt = L0UI.Full(parent, name);
            var img = rt.gameObject.GetOrAdd<Image>();
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static Sprite Sprite(string key)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/" + key + ".png");
        }

        public static RectTransform Root(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = L0UI.Node(parent, name, x, y, w, h);
            return rt;
        }

        public static Image Panel(Transform parent, string name, float x, float y, float w, float h,
                                  string spriteKey, bool sliced = true)
        {
            var rt = Node(parent, name, x, y, w, h);
            var img = rt.gameObject.GetOrAdd<Image>();
            img.sprite = Sprite(spriteKey);
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;
            img.raycastTarget = false;
            return img;
        }

        public static Image FullPanel(Transform parent, string name, string spriteKey, Color color)
        {
            var rt = L0UI.Full(parent, name);
            var img = rt.gameObject.GetOrAdd<Image>();
            img.sprite = Sprite(spriteKey);
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = true;
            return img;
        }

        public static Sprite SvgSprite(string name)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/icons/" + name + ".svg");
        }

        public static SVGImage FileIcon(Transform parent, string name, float x, float y, float w, float h,
                                        Color color, string iconFile)
        {
            var rt = L0UI.Node(parent, name, x, y, w, h);
            var svg = rt.gameObject.GetOrAdd<SVGImage>();
            svg.sprite = SvgSprite(iconFile);
            svg.color = color;
            svg.raycastTarget = false;
            svg.preserveAspect = true;
            return svg;
        }

        public static SVGImage LFileIcon(Transform parent, string name, float x, float y, float w, float h,
                                         Color color, string iconFile)
        {
            var rt = L0UI.Local(parent, name, x, y, w, h);
            var svg = rt.gameObject.GetOrAdd<SVGImage>();
            svg.sprite = SvgSprite(iconFile);
            svg.color = color;
            svg.raycastTarget = false;
            svg.preserveAspect = true;
            return svg;
        }

        public static Image LSolid(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var rt = L0UI.Local(parent, name, x, y, w, h);
            var img = rt.gameObject.GetOrAdd<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string text, float x, float y,
                                           float w, float h, float size, Color color,
                                           TextAlignmentOptions align, bool bold = false)
        {
            var t = L0UI.LTxt(parent, name, text, x, y, w, h, size, color, align, bold);
            if (Font != null) t.font = Font;
            t.raycastTarget = false;
            return t;
        }

        public static TextMeshProUGUI FullText(Transform parent, string name, string text, float size,
                                               Color color, TextAlignmentOptions align, bool bold = false)
        {
            var t = L0UI.LFullTxt(parent, name, text, size, color, align, bold);
            if (Font != null) t.font = Font;
            t.raycastTarget = false;
            return t;
        }

        public static Button Button(Transform parent, string name, float x, float y, float w, float h,
                                    string spriteKey, string label, float labelSize, Color labelColor,
                                    Action onClick, bool sliced = true)
        {
            var rt = Node(parent, name, x, y, w, h);
            var img = rt.gameObject.GetOrAdd<Image>();
            img.sprite = Sprite(spriteKey);
            img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.color = Color.white;

            var btn = L0UI.MakeButton(rt, img, onClick);
            if (!string.IsNullOrEmpty(label))
            {
                var t = Text(rt, "Label", label, 0f, 0f, w, h, labelSize, labelColor, TextAlignmentOptions.Center, true);
                t.rectTransform.anchorMin = Vector2.zero;
                t.rectTransform.anchorMax = Vector2.one;
                t.rectTransform.offsetMin = Vector2.zero;
                t.rectTransform.offsetMax = Vector2.zero;
            }
            return btn;
        }

        public static Button IconButton(Transform parent, string name, float x, float y, float w, float h,
                                        string spriteKey, string iconKey, Color iconColor, Action onClick)
        {
            var btn = Button(parent, name, x, y, w, h, spriteKey, null, 0f, Color.white, onClick);
            var svg = L0UI.LSvg(btn.transform, "Icon", w * 0.22f, h * 0.22f, w * 0.56f, h * 0.56f,
                                iconColor, iconKey, false, true);
            return btn;
        }

        public static Button TextButton(Transform parent, string name, float x, float y, float w, float h,
                                        string label, float size, Color color, Action onClick,
                                        TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = Node(parent, name, x, y, w, h);
            var img = rt.gameObject.GetOrAdd<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = true;
            var btn = L0UI.MakeButton(rt, img, onClick);
            var t = Text(rt, "Label", label, 0f, 0f, w, h, size, color, align, true);
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = Vector2.zero;
            t.rectTransform.offsetMax = Vector2.zero;
            return btn;
        }

        // ---- absolute (1024x768 top-left) variants -----------------------
        public static Image AImage(Transform parent, string name, float x, float y, float w, float h,
                                   string spriteKey, bool sliced = true)
        {
            float p = Pad(spriteKey);
            var rt = L0UI.Node(parent, name, x - p, y - p, w + p * 2f, h + p * 2f);
            var img = rt.gameObject.GetOrAdd<Image>();
            img.sprite = Sprite(spriteKey);
            img.type = Image.Type.Simple;
            img.color = Color.white;
            img.raycastTarget = false;
            return img;
        }

        public static Image ASolid(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var rt = L0UI.Node(parent, name, x, y, w, h);
            var img = rt.gameObject.GetOrAdd<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static TextMeshProUGUI AText(Transform parent, string name, string text, float x, float y,
                                            float w, float h, float size, Color color,
                                            TextAlignmentOptions align, bool bold = false, bool wrap = true)
        {
            var t = L0UI.Txt(parent, name, text, x, y, w, h, size, color, align, bold, wrap);
            if (Font != null) t.font = Font;
            t.raycastTarget = false;
            return t;
        }

        public static Button AButton(Transform parent, string name, float x, float y, float w, float h,
                                     string spriteKey, string label, float labelSize, Color labelColor,
                                     Action onClick, bool sliced = true)
        {
            float p = Pad(spriteKey);
            var rt = L0UI.Node(parent, name, x - p, y - p, w + p * 2f, h + p * 2f);
            var img = rt.gameObject.GetOrAdd<Image>();
            img.sprite = Sprite(spriteKey);
            img.type = Image.Type.Simple;
            img.color = Color.white;
            var btn = L0UI.MakeButton(rt, img, onClick);
            if (!string.IsNullOrEmpty(label))
            {
                var t = AText(rt, "Label", label, p, p, w, h, labelSize, labelColor, TextAlignmentOptions.Center, true);
                t.rectTransform.anchorMin = Vector2.zero;
                t.rectTransform.anchorMax = Vector2.one;
                t.rectTransform.offsetMin = new Vector2(p * 2f, p * 2f);
                t.rectTransform.offsetMax = new Vector2(-p * 2f, -p * 2f);
            }
            return btn;
        }

        public static Button ATextButton(Transform parent, string name, float x, float y, float w, float h,
                                         string label, float size, Color color, Action onClick,
                                         TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var rt = L0UI.Node(parent, name, x, y, w, h);
            var img = rt.gameObject.GetOrAdd<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = true;
            var btn = L0UI.MakeButton(rt, img, onClick);
            var t = AText(rt, "Label", label, 0f, 0f, w, h, size, color, align, true);
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = Vector2.zero;
            t.rectTransform.offsetMax = Vector2.zero;
            return btn;
        }

        public static SVGImage CenteredFileIcon(Transform parent, string name, float w, float h, Color color,
                                                string iconFile, float offsetX = 0f, float offsetY = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w * 2f, h * 2f);
            rt.anchoredPosition = new Vector2(offsetX * 2f, offsetY * 2f);
            var svg = go.AddComponent<SVGImage>();
            svg.sprite = SvgSprite(iconFile);
            svg.color = color;
            svg.preserveAspect = true;
            svg.raycastTarget = false;
            return svg;
        }

        public static TextMeshProUGUI CenteredText(Transform parent, string name, string text, float w, float h,
                                                   float size, Color color, TextAlignmentOptions align,
                                                   bool bold = false, float offsetX = 0f, float offsetY = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w * 2f, h * 2f);
            rt.anchoredPosition = new Vector2(offsetX * 2f, offsetY * 2f);
            var t = go.AddComponent<TextMeshProUGUI>();
            t.text = text;
            if (Font != null) t.font = Font;
            t.fontSize = size * 2f;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            t.raycastTarget = false;
            return t;
        }

        public static Image CenteredImage(Transform parent, string name, float w, float h, Color color,
                                          float offsetX = 0f, float offsetY = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w * 2f, h * 2f);
            rt.anchoredPosition = new Vector2(offsetX * 2f, offsetY * 2f);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        public static SVGImage AIcon(Transform parent, string name, float x, float y, float w, float h,
                                     Color color, string key)
        {
            var svg = L0UI.Svg(parent, name, x, y, w, h, color, key, false, true);
            var sprite = Vector(key);
            if (sprite != null) svg.sprite = sprite;
            return svg;
        }
    }
}
