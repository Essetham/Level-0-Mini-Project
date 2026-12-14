using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14.EditorTools
{
    /// <summary>
    /// Builds the reusable L0ModSceneSearch prefab (universal scene-search magnifying glass).
    /// Narrow, single-purpose builder — does not touch any other prefab.
    /// </summary>
    public static class L0SceneSearchModulePrefabBuilder
    {
        public const string PrefabPath = "Assets/Level0Assets/Prefabs/Story/Modular/L0ModSceneSearch.prefab";
        private const string ModularPrefabDir = "Assets/Level0Assets/Prefabs/Story/Modular";
        private const string FontAssetPath = "Assets/Deer/AssetsHotfix/BaseAssets/Font/ChillRoundGothic_Medium SDF.asset";
        private const string CircleWhiteSpritePath = "Assets/Level0Assets/Art/UI14/ui_circle_white.png";
        private const string CardInnerSpritePath = "Assets/Level0Assets/Art/UI14/card_speech_inner.png";
        private const string BtnPrimarySpritePath = "Assets/Level0Assets/Art/UI14/btn_primary.png";
        private const string MagnifierRimSpritePath = "Assets/Level0Assets/Art/UI14/ui_magnifier_rim.png";
        private const string MagnifierHandleSpritePath = "Assets/Level0Assets/Art/UI14/ui_magnifier_handle.png";
        private const string FisheyeShaderPath = "Assets/Level0Assets/Shaders/L0SceneSearchFisheye.shader";
        private const string FisheyeMaterialPath = "Assets/Level0Assets/Shaders/L0SceneSearchFisheye.mat";
        private const string GlowShaderPath = "Assets/Level0Assets/Shaders/L0SceneSearchGlow.shader";
        private const string GlowMaterialPath = "Assets/Level0Assets/Shaders/L0SceneSearchGlow.mat";
        private const string MagnifierSpritePath = "Assets/Level0Assets/Art/UI14/ui_magnifier.png";

        [MenuItem("Tools/Level 0/V14/11. Build Scene Search Module Prefab", false, 212)]
        public static void BuildSceneSearchModulePrefab()
        {
            EnsureFolder(ModularPrefabDir);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontAssetPath);
            var circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleWhiteSpritePath);
            var innerSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CardInnerSpritePath);
            var btnSprite = AssetDatabase.LoadAssetAtPath<Sprite>(BtnPrimarySpritePath);
            var rimSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MagnifierRimSpritePath);
            var handleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MagnifierHandleSpritePath);
            EnsureSpriteImport(MagnifierSpritePath);
            var magnifierSprite = AssetDatabase.LoadAssetAtPath<Sprite>(MagnifierSpritePath);

            var root = new GameObject("L0ModSceneSearch", typeof(RectTransform), typeof(LayoutElement), typeof(Image), typeof(L0PopupSceneSearchModule));
            try
            {
                var rootRt = root.GetComponent<RectTransform>();
                rootRt.sizeDelta = new Vector2(600f, 420f);

                var le = root.GetComponent<LayoutElement>();
                le.minWidth = 600f;
                le.minHeight = 420f;
                le.preferredWidth = 600f;
                le.preferredHeight = 420f;

                var bg = root.GetComponent<Image>();
                bg.sprite = innerSprite;
                bg.type = innerSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                bg.color = new Color(0.99f, 0.97f, 0.92f, 1f);
                bg.raycastTarget = false;

                var mod = root.GetComponent<L0PopupSceneSearchModule>();
                mod.layout.preferredWidth = 600f;
                mod.layout.preferredHeight = 420f;
                var fisheyeMat = EnsureMaterial(FisheyeShaderPath, FisheyeMaterialPath, "L0SceneSearchFisheye");
                var glowMat = EnsureMaterial(GlowShaderPath, GlowMaterialPath, "L0SceneSearchGlow");

                var promptGo = new GameObject("PromptText", typeof(RectTransform), typeof(TextMeshProUGUI));
                var promptRt = promptGo.GetComponent<RectTransform>();
                promptRt.SetParent(rootRt, false);
                promptRt.anchorMin = new Vector2(0f, 1f);
                promptRt.anchorMax = new Vector2(1f, 1f);
                promptRt.pivot = new Vector2(0.5f, 1f);
                promptRt.offsetMin = new Vector2(18f, -44f);
                promptRt.offsetMax = new Vector2(-18f, -8f);
                var promptTmp = promptGo.GetComponent<TextMeshProUGUI>();
                promptTmp.font = font;
                promptTmp.fontSize = 26f;
                promptTmp.color = new Color(0.35f, 0.25f, 0.18f, 1f);
                promptTmp.alignment = TextAlignmentOptions.Center;
                promptTmp.raycastTarget = false;
                promptTmp.text = string.Empty;
                mod.promptText = promptTmp;

                // ArtworkSlot reserves top prompt / bottom dock margins; frame aspect-fits inside it
                var slotGo = new GameObject("ArtworkSlot", typeof(RectTransform));
                var slotRt = slotGo.GetComponent<RectTransform>();
                slotRt.SetParent(rootRt, false);
                slotRt.anchorMin = new Vector2(0f, 0f);
                slotRt.anchorMax = new Vector2(1f, 1f);
                slotRt.offsetMin = new Vector2(14f, 123f);
                slotRt.offsetMax = new Vector2(-14f, -63f);

                var frameGo = new GameObject("ArtworkFrame", typeof(RectTransform), typeof(AspectRatioFitter));
                var frameRt = frameGo.GetComponent<RectTransform>();
                frameRt.SetParent(slotRt, false);
                frameRt.anchorMin = Vector2.zero;
                frameRt.anchorMax = Vector2.one;
                frameRt.offsetMin = Vector2.zero;
                frameRt.offsetMax = Vector2.zero;
                var fitter = frameGo.GetComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
                fitter.aspectRatio = 4f / 3f;
                mod.artworkFrame = frameRt;

                var artGo = new GameObject("Artwork", typeof(RectTransform), typeof(Image));
                var artRt = artGo.GetComponent<RectTransform>();
                artRt.SetParent(frameRt, false);
                artRt.anchorMin = Vector2.zero;
                artRt.anchorMax = Vector2.one;
                artRt.offsetMin = Vector2.zero;
                artRt.offsetMax = Vector2.zero;
                var artImg = artGo.GetComponent<Image>();
                artImg.preserveAspect = true;
                artImg.raycastTarget = false;
                artImg.enabled = false;
                mod.artworkImage = artImg;

                var hintGo = new GameObject("HintRing", typeof(RectTransform), typeof(Image));
                var hintRt = hintGo.GetComponent<RectTransform>();
                hintRt.SetParent(frameRt, false);
                hintRt.sizeDelta = new Vector2(90f, 90f);
                var hintImg = hintGo.GetComponent<Image>();
                hintImg.sprite = circleSprite;
                hintImg.color = new Color(1f, 0.85f, 0.25f, 0.45f);
                hintImg.raycastTarget = false;
                hintGo.SetActive(false);
                mod.hintRing = hintRt;

                // opening surface glow overlay: image-aligned union silhouette shine, no raycast
                var glowGo = new GameObject("OpeningGlow", typeof(RectTransform), typeof(RawImage));
                var glowRt = glowGo.GetComponent<RectTransform>();
                glowRt.SetParent(frameRt, false);
                glowRt.anchorMin = Vector2.zero;
                glowRt.anchorMax = Vector2.one;
                glowRt.offsetMin = Vector2.zero;
                glowRt.offsetMax = Vector2.zero;
                var glowRaw = glowGo.GetComponent<RawImage>();
                glowRaw.material = glowMat;
                glowRaw.raycastTarget = false;
                glowGo.SetActive(false);
                mod.glowImage = glowRaw;

                // fisheye lens: circular clipping happens inside the shader, no stencil mask needed
                var lensGo = new GameObject("LensRoot", typeof(RectTransform));
                var lensRt = lensGo.GetComponent<RectTransform>();
                lensRt.SetParent(frameRt, false);
                lensRt.sizeDelta = new Vector2(180f, 180f);
                lensGo.SetActive(false);
                mod.lensRoot = lensRt;

                var quadGo = new GameObject("LensQuad", typeof(RectTransform), typeof(RawImage));
                var quadRt = quadGo.GetComponent<RectTransform>();
                quadRt.SetParent(lensRt, false);
                quadRt.anchorMin = Vector2.zero;
                quadRt.anchorMax = Vector2.one;
                quadRt.offsetMin = Vector2.zero;
                quadRt.offsetMax = Vector2.zero;
                var lensRaw = quadGo.GetComponent<RawImage>();
                lensRaw.material = fisheyeMat;
                lensRaw.raycastTarget = false;
                mod.lensRawImage = lensRaw;

                // magnifier rim overlay: transparent center shows the fisheye through it,
                // full-stretch inside the lens root so it follows lens sizing/hiding for free
                var rimGo = new GameObject("LensRimOverlay", typeof(RectTransform), typeof(Image));
                var rimRt = rimGo.GetComponent<RectTransform>();
                rimRt.SetParent(lensRt, false);
                rimRt.anchorMin = Vector2.zero;
                rimRt.anchorMax = Vector2.one;
                rimRt.offsetMin = Vector2.zero;
                rimRt.offsetMax = Vector2.zero;
                var rimImg = rimGo.GetComponent<Image>();
                rimImg.sprite = rimSprite;
                rimImg.type = Image.Type.Simple;
                rimImg.color = Color.white;
                rimImg.raycastTarget = false;

                // real outline ring above the stencil: border graphic, circle approximation, warm stroke
                var ringGo = new GameObject("LensRing", typeof(RectTransform), typeof(L0WindowBorderGraphic));
                var ringRt = ringGo.GetComponent<RectTransform>();
                ringRt.SetParent(frameRt, false);
                ringRt.sizeDelta = new Vector2(180f, 180f);
                var ringGfx = ringGo.GetComponent<L0WindowBorderGraphic>();
                ringGfx.cornerRadius = 95f;
                ringGfx.borderThickness = 5f;
                ringGfx.cornerSegments = 24;
                ringGfx.color = new Color(0.98f, 0.72f, 0.28f, 1f);
                ringGfx.raycastTarget = false;
                ringGo.SetActive(false);
                mod.lensRing = ringRt;

                // focus label: candidate word at readable lens edge, non-raycast
                var labelGo = new GameObject("FocusLabel", typeof(RectTransform), typeof(Image));
                var labelRt = labelGo.GetComponent<RectTransform>();
                labelRt.SetParent(frameRt, false);
                labelRt.sizeDelta = new Vector2(170f, 58f);
                var labelBg = labelGo.GetComponent<Image>();
                labelBg.sprite = innerSprite;
                labelBg.type = innerSprite != null ? Image.Type.Sliced : Image.Type.Simple;
                labelBg.color = new Color(1f, 0.93f, 0.55f, 0.95f);
                labelBg.raycastTarget = false;
                labelGo.SetActive(false);
                mod.focusLabelRoot = labelRt;
                var labelTextGo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
                var labelTextRt = labelTextGo.GetComponent<RectTransform>();
                labelTextRt.SetParent(labelRt, false);
                labelTextRt.anchorMin = Vector2.zero;
                labelTextRt.anchorMax = Vector2.one;
                labelTextRt.offsetMin = Vector2.zero;
                labelTextRt.offsetMax = Vector2.zero;
                var labelTmp = labelTextGo.GetComponent<TextMeshProUGUI>();
                labelTmp.font = font;
                labelTmp.fontSize = 20f;
                labelTmp.color = new Color(0.3f, 0.2f, 0.1f, 1f);
                labelTmp.alignment = TextAlignmentOptions.Center;
                labelTmp.raycastTarget = false;
                mod.focusLabel = labelTmp;

                // stationary dock handle: card-style pill, the only raycast target
                var dockGo = new GameObject("DockHandle", typeof(RectTransform), typeof(Image), typeof(L0SceneSearchDragSurface));
                var dockRt = dockGo.GetComponent<RectTransform>();
                dockRt.SetParent(rootRt, false);
                dockRt.anchorMin = new Vector2(0.5f, 0f);
                dockRt.anchorMax = new Vector2(0.5f, 0f);
                dockRt.pivot = new Vector2(0.5f, 0f);
                dockRt.anchoredPosition = new Vector2(0f, 4f);
                dockRt.sizeDelta = new Vector2(120f, 96f);
                var dockImg = dockGo.GetComponent<Image>();
                dockImg.color = new Color(1f, 1f, 1f, 0f);
                dockImg.raycastTarget = true;
                mod.dockHandle = dockRt;

                // visible pill + label live on a child so hiding them never disables drag capture
                var dockVisGo = new GameObject("DockVisuals", typeof(RectTransform), typeof(Image));
                var dockVisRt = dockVisGo.GetComponent<RectTransform>();
                dockVisRt.SetParent(dockRt, false);
                dockVisRt.anchorMin = Vector2.zero;
                dockVisRt.anchorMax = Vector2.one;
                dockVisRt.offsetMin = Vector2.zero;
                dockVisRt.offsetMax = Vector2.zero;
                var dockVisImg = dockVisGo.GetComponent<Image>();
                dockVisImg.sprite = magnifierSprite;
                dockVisImg.type = Image.Type.Simple;
                dockVisImg.preserveAspect = true;
                dockVisImg.color = Color.white;
                dockVisImg.raycastTarget = false;
                mod.dockVisuals = dockVisRt;

                var surface = dockGo.GetComponent<L0SceneSearchDragSurface>();
                surface.module = mod;
                mod.dragSurface = surface;

                // thin connector along the fixed diagonal from grip to lens, behind the lens mask
                var connGo = new GameObject("GripConnector", typeof(RectTransform), typeof(Image));
                var connRt = connGo.GetComponent<RectTransform>();
                connRt.SetParent(frameRt, false);
                connRt.sizeDelta = new Vector2(99f, 20f);
                connRt.pivot = new Vector2(0.5f, 0.5f);
                var connImg = connGo.GetComponent<Image>();
                connImg.sprite = handleSprite;
                connImg.type = Image.Type.Simple;
                connImg.color = Color.white;
                connImg.raycastTarget = false;
                connGo.SetActive(false);
                mod.gripConnector = connRt;
                connRt.SetSiblingIndex(lensRt.GetSiblingIndex());


                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[L0SceneSearch] Built L0ModSceneSearch.prefab at " + PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Material EnsureMaterial(string shaderPath, string matPath, string matName)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(shaderPath);
            if (shader == null)
            {
                Debug.LogError("[L0SceneSearch] shader missing: " + shaderPath);
                return null;
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = matName };
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }
            return mat;
        }

        private static void EnsureSpriteImport(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;
            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
            if (dirty) importer.SaveAndReimport();
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = System.IO.Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
