using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace L0Demo.Editor
{
    public static class L0AssetSetup
    {
        private const string Root = "Assets/Level 0 Assets";
        private const string Art = Root + "/Art/Generated";
        private const string Data = Root + "/Data";
        private const string Fonts = Root + "/Fonts";

        [MenuItem("Tools/Level 0/5. Refresh Art Map", false, 5)]
        public static void RefreshArtMap()
        {
            CreateArtMap();
            EnsureVectorMaterial();
            AssetDatabase.SaveAssets();
            Debug.Log("[L0] art map refreshed");
        }

        [MenuItem("Tools/Level 0/8. Sync Story Scene Slots", false, 8)]
        public static void SyncStorySceneSlots()
        {
            var config = AssetDatabase.LoadAssetAtPath<L0DemoConfig>("Assets/Level 0 Assets/Data/L0DemoConfig.asset");
            if (config == null)
            {
                Debug.LogError("[L0] Run Tools/Level 0/1. Setup Assets first.");
                return;
            }
            config.EnsureStoryUnits();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log("[L0] story scene slots synced: units=" + L0Data.UnitCount + " lessons=" + L0Data.UnitCount * L0Data.LessonsPerUnit);
        }

        [MenuItem("Tools/Level 0/7. Bind HTML Sprites", false, 7)]
        public static void BindHtmlSprites()
        {
            var map = AssetDatabase.LoadAssetAtPath<L0ArtMap>(Data + "/L0ArtMap.asset");
            if (map == null) { Debug.LogError("[L0] art map missing"); return; }
            AddHtmlSprites(map);
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssets();
        }

        [Serializable]
        private class OuterSpriteManifest
        {
            public OuterSpriteEntry[] entries;
        }

        [Serializable]
        private class OuterSpriteEntry
        {
            public string name;
            public string file;
            public int[] border;
        }

        [MenuItem("Tools/Level 0/7b. Import Outer UI Sprites", false, 7)]
        public static void ImportOuterSprites()
        {
            var dir = Root + "/Art/HtmlSprites/outer";
            if (!Directory.Exists(dir))
            {
                Debug.LogWarning("[L0] outer sprite directory missing: " + dir);
                return;
            }

            var borders = new Dictionary<string, Vector4>();
            var manifestPath = Path.Combine(dir, "manifest.json");
            if (File.Exists(manifestPath))
            {
                var manifest = JsonUtility.FromJson<OuterSpriteManifest>(File.ReadAllText(manifestPath));
                if (manifest != null && manifest.entries != null)
                {
                    foreach (var entry in manifest.entries)
                    {
                        if (entry != null && entry.border != null && entry.border.Length == 4)
                            borders[entry.file] = new Vector4(entry.border[0], entry.border[1], entry.border[2], entry.border[3]);
                    }
                }
            }

            int count = 0;
            foreach (var file in Directory.GetFiles(dir, "*.png", SearchOption.TopDirectoryOnly))
            {
                var path = file.Replace(Path.DirectorySeparatorChar, '/');
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                var serializedImporter = new SerializedObject(importer);
                var meshType = serializedImporter.FindProperty("m_SpriteMeshType");
                if (meshType != null)
                {
                    meshType.intValue = 1; // SpriteMeshType.FullRect
                    serializedImporter.ApplyModifiedPropertiesWithoutUndo();
                }
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.sRGBTexture = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 2048;
                var fileName = Path.GetFileName(path);
                importer.spriteBorder = borders.TryGetValue(fileName, out var border) ? border : Vector4.zero;
                importer.SaveAndReimport();
                count++;
            }
            AssetDatabase.Refresh();
            Debug.Log("[L0] outer UI sprites imported: " + count);
        }

        [MenuItem("Tools/Level 0/6. Refresh Vector Map", false, 6)]
        public static void RefreshVectorMap()
        {
            var path = Data + "/L0VectorMap.asset";
            var map = AssetDatabase.LoadAssetAtPath<L0VectorMap>(path);
            if (map == null)
            {
                map = ScriptableObject.CreateInstance<L0VectorMap>();
                AssetDatabase.CreateAsset(map, path);
            }
            map.entries.Clear();

            var iconDir = Root + "/Art/Vector/L0UI/Icons";
            if (Directory.Exists(iconDir))
            {
                foreach (var f in Directory.GetFiles(iconDir, "*.svg"))
                {
                    var n = Path.GetFileNameWithoutExtension(f).Replace("icon_", "");
                    var sp = LoadVectorSprite(f);
                    if (sp != null) map.Set("ui.icon." + n, sp);
                }
            }

            var uiDir = Root + "/Art/Vector/L0UI/UI";
            if (Directory.Exists(uiDir))
            {
                foreach (var f in Directory.GetFiles(uiDir, "*.svg"))
                {
                    var n = Path.GetFileNameWithoutExtension(f);
                    var sp = LoadVectorSprite(f);
                    if (sp == null) continue;
                    if (n == "circle") map.Set("ui.circle", sp);
                    else if (n == "pouch_ring") map.Set("ui.pouch.ring", sp);
                    else if (n.StartsWith("rounded_")) map.Set("ui.rounded." + n.Substring(8), sp);
                    else if (n.StartsWith("dashed_")) map.Set("ui.dashed." + n.Substring(7), sp);
                }
            }

            var config = AssetDatabase.LoadAssetAtPath<L0DemoConfig>(Data + "/L0DemoConfig.asset");
            if (config != null)
            {
                config.vectorMap = map;
                EditorUtility.SetDirty(config);
            }
            EditorUtility.SetDirty(map);
            AssetDatabase.SaveAssets();
            Debug.Log("[L0] vector map refreshed: " + map.entries.Count);
        }

        private static Sprite LoadVectorSprite(string file)
        {
                var path = file.Replace(Path.DirectorySeparatorChar, '/');
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite != null) return sprite;
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                if (obj is Sprite s) return s;
            return null;
        }

        [MenuItem("Tools/Level 0/4. Refresh Audio", false, 4)]
        public static void RefreshAudio()
        {
            var path = Data + "/L0DemoConfig.asset";
            var config = AssetDatabase.LoadAssetAtPath<L0DemoConfig>(path);
            if (config == null) { Debug.LogError("[L0] config missing"); return; }
            config.bgm = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/BGM/l0_bgm.mp3");
            config.narration = LoadClips(Root + "/Audio/Narration", "*.mp3");
            config.words = LoadClips(Root + "/Audio/Words", "*.mp3");
            config.sfx = LoadClips(Root + "/Audio/SFX", "*.wav");
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log($"[L0] audio refreshed: narration={config.narration.Length} words={config.words.Length} sfx={config.sfx.Length}");
        }

        private static AudioClip[] LoadClips(string dir, string pattern)
        {
            var list = new List<AudioClip>();
            foreach (var f in Directory.GetFiles(dir, pattern))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(f.Replace("\\", "/"));
                if (clip != null) list.Add(clip);
            }
            return list.ToArray();
        }

        [MenuItem("Tools/Level 0/1. Setup Assets", false, 1)]
        public static void Setup()
        {
            PrepareTextures();
            var artMap = CreateArtMap();
            var font = CreateFont();
            var config = CreateConfig(artMap, font);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[L0] Assets ready: " + config.name + ", art entries: " + artMap.entries.Count);
        }

        private static void PrepareTextures()
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { Art });
            foreach (var guid in guids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.sRGBTexture = true;
                importer.npotScale = TextureImporterNPOTScale.None;

                var name = Path.GetFileNameWithoutExtension(path);
                if (name.StartsWith("rounded_") || name.StartsWith("dashed_"))
                {
                    int radius = 18;
                    int.TryParse(name.Substring(name.IndexOf('_') + 1), out radius);
                    int border = Mathf.Min(120, radius * 2) + 2;
                    importer.spriteBorder = new Vector4(border, border, border, border);
                    importer.spritePixelsPerUnit = 100;
                }

                importer.SaveAndReimport();
            }
        }

        private static L0ArtMap CreateArtMap()
        {
            var path = Data + "/L0ArtMap.asset";
            var map = AssetDatabase.LoadAssetAtPath<L0ArtMap>(path);
            if (map == null)
            {
                map = ScriptableObject.CreateInstance<L0ArtMap>();
                AssetDatabase.CreateAsset(map, path);
            }
            map.entries.Clear();

            // Worlds + unit posters.
            for (int i = 1; i <= 20; i++)
                Add(map, $"world.{i:00}", $"{Art}/Posters/world_{i:00}.png");
            Add(map, "unit.luna.poster", $"{Art}/Posters/world_01.png");
            Add(map, "unit.nia.poster", $"{Art}/Posters/world_02.png");
            Add(map, "unit.milo.poster", $"{Art}/Posters/world_03.png");
            Add(map, "unit.luna.portrait", $"{Art}/Posters/luna_portrait.png");

            foreach (var unit in new[] { "luna", "nia", "milo" })
                for (int i = 1; i <= 3; i++)
                    Add(map, $"unit.{unit}.story.{i:00}", $"{Art}/Posters/story_{unit}_{i:00}.png");

            // Parcel / album art.
            Add(map, "ui.pouch.empty", $"{Art}/Parcel/pouch_empty.png");
            Add(map, "ui.pouch.stars", $"{Art}/Parcel/pouch_stars.png");
            Add(map, "ui.parcel.box", $"{Art}/Parcel/parcel_box.png");
            Add(map, "ui.card.stack", $"{Art}/Parcel/card_stack.png");
            Add(map, "ui.star", $"{Art}/Parcel/star.png");
            Add(map, "ui.card.pocket", $"{Art}/Parcel/card_pocket.png");
            Add(map, "ui.book.open", $"{Art}/Parcel/book_open.png");
            Add(map, "ui.paper", $"{Art}/Backgrounds/paper_light.png");
            Add(map, "ui.backdrop.star_library", $"{Art}/Backgrounds/blur_star_library.png");
            Add(map, "unit.luna.gift", $"{Art}/Parcel/gift_luna.png");
            Add(map, "unit.nia.gift", $"{Art}/Parcel/gift_nia.png");

            // Icons + covers.
            foreach (var file in Directory.GetFiles($"{Art}/Icons", "*.png"))
                Add(map, "ui.icon." + Path.GetFileNameWithoutExtension(file).Replace("icon_", ""), file.Replace("\\", "/"));
            foreach (var file in Directory.GetFiles($"{Art}/Illustrations", "*.png"))
                Add(map, "cover." + Path.GetFileNameWithoutExtension(file).Replace("cover_", ""), file.Replace("\\", "/"));

            // Word sheets.
            foreach (var w in L0Data.Words)
                Add(map, w.sheetKey, $"{Art}/Cards/word_{w.id}.png");

            // Vector (SVG) art used by the Play Park mini-games.
            var vector = Root + "/Art/Vector";
            if (Directory.Exists(vector))
            {
                foreach (var file in Directory.GetFiles(vector, "*.svg", SearchOption.AllDirectories))
                {
                    var normalized = file.Replace("\\", "/");
                    var rel = normalized.Substring(vector.Length + 1);
                    var folder = Path.GetDirectoryName(rel).Replace("\\", "/").ToLowerInvariant();
                    var name = Path.GetFileNameWithoutExtension(file).ToLowerInvariant();
                    Add(map, "vec." + rel.Substring(0, rel.Length - 4).Replace('/', '.').ToLowerInvariant(), normalized);
                    if (folder == "words" && name.StartsWith("word_")) Add(map, "vec.word." + name.Substring(5), normalized);
                    else if (folder == "toys" && name.StartsWith("toy_")) Add(map, "vec.toy." + name.Substring(4), normalized);
                    else if (folder == "covers" && name.StartsWith("cover_")) Add(map, "vec.cover." + name.Substring(6), normalized);
                    else if (folder == "room" && name.StartsWith("room_")) Add(map, "vec.room." + name.Substring(5), normalized);
                    else if (folder == "icons" && name.StartsWith("icon_")) Add(map, "vec.icon." + name.Substring(5), normalized);
                    else if (folder == "ui")
                    {
                        Add(map, "vec.ui." + name, normalized);
                        if (name.StartsWith("balloon_")) Add(map, "vec.ui.balloon." + name.Substring(8), normalized);
                    }
                    else if (folder == "stage") Add(map, "vec.stage." + name, normalized);
                }
            }

            AddHtmlSprites(map);

            // Rounded UI.
            foreach (var file in Directory.GetFiles($"{Art}/UI", "*.png"))
            {
                var n = Path.GetFileNameWithoutExtension(file);
                if (n.StartsWith("rounded_")) Add(map, "ui.rounded." + n.Substring(8), file.Replace("\\", "/"));
                else if (n.StartsWith("dashed_")) Add(map, "ui.dashed." + n.Substring(7), file.Replace("\\", "/"));
                else if (n == "pouch_ring") Add(map, "ui.pouch.ring", file.Replace("\\", "/"));
                else if (n == "circle") Add(map, "ui.circle", file.Replace("\\", "/"));
            }

            EditorUtility.SetDirty(map);
            return map;
        }

        private static void AddHtmlSprites(L0ArtMap map)
        {
            var dir = Root + "/Art/HtmlSprites";
            if (!Directory.Exists(dir)) return;
            foreach (var file in Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories).OrderBy(x => x, System.StringComparer.Ordinal))
            {
                var normalized = file.Replace("\\", "/");
                var rel = normalized.Substring(dir.Length + 1);
                Add(map, "png." + rel.Substring(0, rel.Length - 4).Replace('/', '.').ToLowerInvariant(), normalized);
            }
        }

        private static void Add(L0ArtMap map, string key, string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null)
            {
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    sprite = asset as Sprite;
                    if (sprite != null) break;
                }
            }
            if (sprite == null)
            {
                Debug.LogWarning("[L0] Missing sprite: " + path);
                return;
            }
            map.Set(key, sprite);
        }

        private static void EnsureVectorMaterial()
        {
            var path = Data + "/L0DemoConfig.asset";
            var config = AssetDatabase.LoadAssetAtPath<L0DemoConfig>(path);
            if (config == null) return;
            config.vectorMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.vectorgraphics/Runtime/Materials/Unlit_VectorGradientUI.mat");
            EditorUtility.SetDirty(config);
        }

        private static TMP_FontAsset CreateFont()
        {
            var path = Fonts + "/Fredoka-Medium SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null) return existing;

            var ttf = AssetDatabase.LoadAssetAtPath<Font>(Fonts + "/Fredoka-Medium.ttf");
            if (ttf == null)
            {
                Debug.LogError("[L0] Fredoka TTF not found");
                return null;
            }

            var fontAsset = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                                                          1024, 1024, AtlasPopulationMode.Dynamic, true);
            fontAsset.name = "Fredoka-Medium SDF";
            AssetDatabase.CreateAsset(fontAsset, path);

            if (fontAsset.atlasTextures != null && fontAsset.atlasTextures.Length > 0 && fontAsset.atlasTextures[0] != null)
            {
                fontAsset.atlasTextures[0].name = "Fredoka Atlas";
                AssetDatabase.AddObjectToAsset(fontAsset.atlasTextures[0], fontAsset);
            }
            if (fontAsset.material != null)
            {
                fontAsset.material.name = "Fredoka Material";
                AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            }

            var cjk = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Deer/AssetsHotfix/BaseAssets/Font/ChillRoundGothic_Medium SDF.asset");
            if (cjk != null)
            {
                fontAsset.fallbackFontAssetTable = new List<TMP_FontAsset> { cjk };
            }

            EditorUtility.SetDirty(fontAsset);
            return fontAsset;
        }

        private static L0DemoConfig CreateConfig(L0ArtMap map, TMP_FontAsset font)
        {
            var path = Data + "/L0DemoConfig.asset";
            var config = AssetDatabase.LoadAssetAtPath<L0DemoConfig>(path);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<L0DemoConfig>();
                AssetDatabase.CreateAsset(config, path);
            }
            config.artMap = map;
            config.latinFont = font;
            config.cjkFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Deer/AssetsHotfix/BaseAssets/Font/ChillRoundGothic_Medium SDF.asset");
            config.arcadeBodyFont = CreateArcadeBodyFont(config.cjkFont);
            AssignLicensedMagicFonts(config);
            config.bgm = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "/Audio/BGM/l0_bgm.mp3");
            config.vectorMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                "Packages/com.unity.vectorgraphics/Runtime/Materials/Unlit_VectorGradientUI.mat");

            var narration = new List<AudioClip>();
            foreach (var f in Directory.GetFiles(Root + "/Audio/Narration", "*.mp3")) narration.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(f.Replace("\\", "/")));
            config.narration = narration.Where(x => x != null).ToArray();

            var words = new List<AudioClip>();
            foreach (var f in Directory.GetFiles(Root + "/Audio/Words", "*.mp3")) words.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(f.Replace("\\", "/")));
            config.words = words.Where(x => x != null).ToArray();

            var sfx = new List<AudioClip>();
            foreach (var f in Directory.GetFiles(Root + "/Audio/SFX", "*.wav")) sfx.Add(AssetDatabase.LoadAssetAtPath<AudioClip>(f.Replace("\\", "/")));
            config.sfx = sfx.Where(x => x != null).ToArray();

            EditorUtility.SetDirty(config);
            return config;
        }

        [MenuItem("Tools/Level 0/8. Bind Arcade Font", false, 8)]
        public static void BindArcadeFont()
        {
            var config = AssetDatabase.LoadAssetAtPath<L0DemoConfig>(Data + "/L0DemoConfig.asset");
            if (config == null) { Debug.LogError("[L0] config missing"); return; }
            var font = CreateArcadeBodyFont(config.cjkFont);
            if (font == null) return;
            config.arcadeBodyFont = font;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssetIfDirty(font);
            AssetDatabase.SaveAssetIfDirty(config);
        }

        [MenuItem("Tools/Level 0/9. Bind Magic Native Assets", false, 9)]
        public static void BindMagicNativeAssets()
        {
            var map = AssetDatabase.LoadAssetAtPath<L0ArtMap>(Data + "/L0ArtMap.asset");
            var config = AssetDatabase.LoadAssetAtPath<L0DemoConfig>(Data + "/L0DemoConfig.asset");
            var geometry = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "/Art/NativeLayers/magic-layout.json");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Root + "/Shaders/L0ArcadeGaussian.shader");
            var dir = Root + "/Art/NativeLayers";
            if (map == null || config == null || geometry == null || shader == null || !Directory.Exists(dir))
            {
                Debug.LogError("[L0] Magic native map, config, geometry, shader, or layers missing.");
                return;
            }
            var bindings = new List<(string key, Sprite sprite)>();
            foreach (var file in Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories).OrderBy(x => x, System.StringComparer.Ordinal))
            {
                var path = file.Replace(Path.DirectorySeparatorChar, '/');
                var rel = path.Substring(dir.Length + 1);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null)
                {
                    Debug.LogError("[L0] Native sprite not imported: " + path);
                    return;
                }
                bindings.Add(("png.native." + rel.Substring(0, rel.Length - 4).Replace('/', '.').ToLowerInvariant(), sprite));
            }
            if (bindings.Count == 0) { Debug.LogError("[L0] No Magic native layers found."); return; }
            var materialPath = Data + "/L0ArcadeGaussian.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(shader) { name = "L0ArcadeGaussian" };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            else if (material.shader != shader)
            {
                Debug.LogError("[L0] Existing arcade blur material uses a different shader.");
                return;
            }
            foreach (var binding in bindings)
            {
                var existing = map.entries.Find(entry => entry.key == binding.key);
                map.Set(binding.key, binding.sprite, existing != null ? existing.project : null);
            }
            config.magicLayerGeometry = geometry;
            config.arcadeBlurMaterial = material;
            EditorUtility.SetDirty(map);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssetIfDirty(material);
            AssetDatabase.SaveAssetIfDirty(map);
            AssetDatabase.SaveAssetIfDirty(config);
            Debug.Log("[L0] Bound " + bindings.Count + " Magic native sprite layers.");
        }

        [MenuItem("Tools/Level 0/10. Bind Licensed Magic Fonts", false, 10)]
        public static void BindLicensedMagicFonts()
        {
            var config = AssetDatabase.LoadAssetAtPath<L0DemoConfig>(Data + "/L0DemoConfig.asset");
            if (config == null) { Debug.LogError("[L0] config missing"); return; }
            if (!AssignLicensedMagicFonts(config)) return;
            AssetDatabase.SaveAssetIfDirty(config.arcadeHeadingFont);
            AssetDatabase.SaveAssetIfDirty(config.magicCommandFont);
            AssetDatabase.SaveAssetIfDirty(config.magicDisplayFont);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssetIfDirty(config);
            Debug.Log("[L0] Bound licensed Magic fonts.");
        }

        private static bool AssignLicensedMagicFonts(L0DemoConfig config)
        {
            if (config.cjkFont == null) { Debug.LogError("[L0] CJK fallback missing"); return false; }
            var heading = CreateLicensedMagicFont("Roboto-Bold", config.cjkFont);
            var command = CreateLicensedMagicFont("RobotoCondensed-Bold", config.cjkFont);
            var display = CreateLicensedMagicFont("ArchivoBlack-Regular", config.cjkFont);
            if (heading == null || command == null || display == null) return false;
            config.arcadeHeadingFont = heading;
            config.magicCommandFont = command;
            config.magicDisplayFont = display;
            return true;
        }

        private static TMP_FontAsset CreateLicensedMagicFont(string name, TMP_FontAsset cjk)
        {
            string directory = Fonts + "/Arcade";
            string path = directory + "/" + name + " SDF.asset";
            var source = AssetDatabase.LoadAssetAtPath<Font>(directory + "/" + name + ".ttf");
            if (source == null) { Debug.LogError("[L0] Licensed font missing: " + name); return null; }
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null)
            {
                font = TMP_FontAsset.CreateFontAsset(source, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                                                    1024, 1024, AtlasPopulationMode.Dynamic, true);
                font.name = name + " SDF";
                AssetDatabase.CreateAsset(font, path);
                if (font.atlasTextures != null && font.atlasTextures.Length > 0 && font.atlasTextures[0] != null)
                {
                    font.atlasTextures[0].name = name + " Atlas";
                    AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
                }
                if (font.material != null)
                {
                    font.material.name = name + " Material";
                    AssetDatabase.AddObjectToAsset(font.material, font);
                }
            }
            if (font.sourceFontFile != source) { Debug.LogError("[L0] Unexpected source font: " + path); return null; }
            font.normalStyle = 0f;
            font.normalSpacingOffset = 0f;
            font.boldStyle = 0f;
            font.boldSpacing = 0f;
            if (font.fallbackFontAssetTable == null) font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            if (!font.fallbackFontAssetTable.Contains(cjk)) font.fallbackFontAssetTable.Add(cjk);
            EditorUtility.SetDirty(font);
            return font;
        }

        private static TMP_FontAsset CreateArcadeBodyFont(TMP_FontAsset cjk)
        {
            var path = Fonts + "/LiberationSans SDF.asset";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/Standard Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
                if (source == null) { Debug.LogError("[L0] LiberationSans TTF not found"); return null; }
                font = TMP_FontAsset.CreateFontAsset(source, 90, 9, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA,
                                                    1024, 1024, AtlasPopulationMode.Dynamic, true);
                font.name = "LiberationSans SDF";
                AssetDatabase.CreateAsset(font, path);
                if (font.atlasTextures != null && font.atlasTextures.Length > 0 && font.atlasTextures[0] != null)
                {
                    font.atlasTextures[0].name = "LiberationSans Atlas";
                    AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
                }
                if (font.material != null)
                {
                    font.material.name = "LiberationSans Material";
                    AssetDatabase.AddObjectToAsset(font.material, font);
                }
            }
            if (cjk != null)
            {
                if (font.fallbackFontAssetTable == null) font.fallbackFontAssetTable = new List<TMP_FontAsset>();
                if (!font.fallbackFontAssetTable.Contains(cjk)) font.fallbackFontAssetTable.Add(cjk);
            }
            EditorUtility.SetDirty(font);
            return font;
        }
    }
}
