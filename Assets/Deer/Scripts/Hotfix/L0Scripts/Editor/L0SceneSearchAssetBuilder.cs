using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace L0Demo.V14.EditorTools
{
    [Serializable]
    public class L0SceneSearchHotspotFile
    {
        public L0SceneSearchHotspotScene[] scenes;
    }

    [Serializable]
    public class L0SceneSearchHotspotScene
    {
        public string id;
        public string title;
        public string defaultAnswer;
        public L0SceneSearchHotspotTarget[] targets;
    }

    [Serializable]
    public class L0SceneSearchHotspotTarget
    {
        public string answer;
        public string label;
        public string zh;
        public float x;
        public float y;
        public float width;
        public float height;
    }

    /// <summary>
    /// Builds SceneSearch scene data assets plus one interaction type per word target from the
    /// authoritative hotspot JSON. Never fabricates rows that are not in the JSON.
    /// Menu: Tools/Level 0/V14/12. Build Scene Search Interactions
    /// </summary>
    public static class L0SceneSearchAssetBuilder
    {
        public const string HotspotJsonPath = "Assets/Level0Assets/Data/SceneSearch/scene_search_hotspots.json";
        public const string SceneDataDir = "Assets/Level0Assets/Data/SceneSearch";
        public const string InteractionDir = "Assets/Level0Assets/Data/InteractionTypes/SceneSearch";
        public const string ArtDir = "Assets/Level0Assets/Art/Lesson/L0Texture/SceneSearch";
        public const string MaskDir = "Assets/Level0Assets/Art/Lesson/L0Texture/SceneSearch/Masks";
        public const string ModulePrefabPath = "Assets/Level0Assets/Prefabs/Story/Modular/L0ModSceneSearch.prefab";
        public const int MaskTileWidth = 384;
        public const int MaskTileHeight = 240;

        [MenuItem("Tools/Level 0/V14/12. Build Scene Search Interactions", false, 213)]
        public static void BuildSceneSearchInteractions()
        {
            if (!File.Exists(HotspotJsonPath))
            {
                Debug.LogError("[L0SceneSearch] missing authoritative JSON: " + HotspotJsonPath);
                return;
            }
            var file = JsonUtility.FromJson<L0SceneSearchHotspotFile>(File.ReadAllText(HotspotJsonPath));
            if (file == null || file.scenes == null || file.scenes.Length == 0)
            {
                Debug.LogError("[L0SceneSearch] JSON has no scenes");
                return;
            }

            var modulePrefabGo = AssetDatabase.LoadAssetAtPath<GameObject>(ModulePrefabPath);
            var modulePrefab = modulePrefabGo != null ? modulePrefabGo.GetComponent<L0PopupSceneSearchModule>() : null;
            if (modulePrefab == null)
            {
                Debug.LogError("[L0SceneSearch] missing module prefab: " + ModulePrefabPath);
                return;
            }

            var ids = new HashSet<string>();
            foreach (var scene in file.scenes)
            {
                string id = scene != null ? scene.id : null;
                if (string.IsNullOrEmpty(id) || !System.Text.RegularExpressions.Regex.IsMatch(id, "^[a-z][a-z0-9_]*$"))
                {
                    Debug.LogError("[L0SceneSearch] preflight: invalid id (must match [a-z][a-z0-9_]*): '" + id + "'");
                    return;
                }
                if (!ids.Add(id))
                {
                    Debug.LogError("[L0SceneSearch] preflight: duplicate scene id: " + id);
                    return;
                }
            }

            // word slug preflight: every target across all scenes must produce a unique safe slug
            var slugs = new HashSet<string>();
            int totalTargets = 0;
            foreach (var scene in file.scenes)
            {
                if (scene?.targets == null) continue;
                foreach (var t in scene.targets)
                {
                    if (t == null) continue;
                    totalTargets++;
                    string slug = Slugify(t.label);
                    if (string.IsNullOrEmpty(slug))
                    {
                        Debug.LogError("[L0SceneSearch] preflight: label produces empty slug in scene " + scene.id);
                        return;
                    }
                    if (!slugs.Add(slug))
                    {
                        Debug.LogError("[L0SceneSearch] preflight: duplicate word slug '" + slug + "' (scene " + scene.id + ", label '" + t.label + "')");
                        return;
                    }
                }
            }

            EnsureFolder(SceneDataDir);
            EnsureFolder(InteractionDir);
            int scenesBuilt = 0;
            int typesBuilt = 0;
            foreach (var scene in file.scenes)
            {
                if (!ValidateScene(scene, out string error))
                {
                    Debug.LogError("[L0SceneSearch] scene '" + (scene != null ? scene.id : "null") + "' validation failed: " + error + " — assets untouched");
                    continue;
                }
                if (BuildOne(scene, modulePrefab, ref typesBuilt)) scenesBuilt++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[L0SceneSearch] Build complete: {scenesBuilt}/{file.scenes.Length} scene(s), {typesBuilt}/{totalTargets} word type(s).");
        }

        public static string Slugify(string label)
        {
            if (string.IsNullOrEmpty(label)) return string.Empty;
            var sb = new System.Text.StringBuilder(label.Length);
            bool lastUnderscore = false;
            foreach (char c in label.Trim().ToLowerInvariant())
            {
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                {
                    sb.Append(c);
                    lastUnderscore = false;
                }
                else if (!lastUnderscore && sb.Length > 0)
                {
                    sb.Append('_');
                    lastUnderscore = true;
                }
            }
            return sb.ToString().TrimEnd('_');
        }

        public static int MaskColumns(int targetCount)
        {
            return Mathf.CeilToInt(Mathf.Sqrt(targetCount + 1));
        }

        public static int MaskRows(int targetCount)
        {
            int cols = MaskColumns(targetCount);
            return Mathf.CeilToInt((float)(targetCount + 1) / cols);
        }

        private static bool ValidateScene(L0SceneSearchHotspotScene scene, out string error)
        {
            error = null;
            if (scene == null || string.IsNullOrEmpty(scene.id)) { error = "empty id"; return false; }
            if (string.IsNullOrEmpty(scene.title)) { error = "empty title"; return false; }
            if (scene.targets == null || scene.targets.Length == 0) { error = "no targets"; return false; }
            string artPath = ArtDir + "/" + scene.id + ".png";
            if (!File.Exists(artPath)) { error = "artwork missing: " + artPath; return false; }

            var answers = new HashSet<L0SceneSearchAnswer>();
            var centers = new HashSet<Vector2>();
            foreach (var t in scene.targets)
            {
                if (t == null || string.IsNullOrEmpty(t.answer)) { error = "target with empty answer"; return false; }
                if (!Enum.TryParse(t.answer, false, out L0SceneSearchAnswer parsed) || !Enum.IsDefined(typeof(L0SceneSearchAnswer), parsed) || parsed == L0SceneSearchAnswer.None || parsed.ToString() != t.answer)
                { error = "answer not an exact defined enum name: " + t.answer; return false; }
                if (!answers.Add(parsed)) { error = "duplicate answer: " + t.answer; return false; }
                if (string.IsNullOrWhiteSpace(t.label)) { error = "blank label: " + t.answer; return false; }
                if (string.IsNullOrWhiteSpace(t.zh)) { error = "blank zh: " + t.answer; return false; }
                if (!float.IsFinite(t.x) || !float.IsFinite(t.y) || t.x < 0f || t.x >= 1f || t.y < 0f || t.y >= 1f) { error = "center non-finite or outside strict interior [0,1): " + t.answer; return false; }
                if (!centers.Add(new Vector2(t.x, t.y))) { error = "duplicate center: " + t.answer; return false; }
                if (!float.IsFinite(t.width) || !float.IsFinite(t.height) || t.width <= 0f || t.width > 1f || t.height <= 0f || t.height > 1f) { error = "bounds dims non-finite or outside (0,1]: " + t.answer; return false; }
            }
            return true;
        }

        private static bool BuildOne(L0SceneSearchHotspotScene scene, L0PopupSceneSearchModule modulePrefab, ref int typesBuilt)
        {
            string artPath = ArtDir + "/" + scene.id + ".png";

            string scenePathCheck = SceneDataDir + "/" + scene.id + ".asset";
            var existingScene = AssetDatabase.LoadMainAssetAtPath(scenePathCheck);
            if (existingScene != null && !(existingScene is L0SceneSearchScene)) { Debug.LogError("[L0SceneSearch] incompatible existing asset at " + scenePathCheck); return false; }

            var importer = AssetImporter.GetAtPath(artPath) as TextureImporter;
            if (importer == null) { Debug.LogError("[L0SceneSearch] no texture importer for " + artPath); return false; }
            int srcW, srcH;
            importer.GetSourceTextureWidthAndHeight(out srcW, out srcH);
            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            int maxDim = Mathf.Max(srcW, srcH);
            int pow2 = 256;
            while (pow2 < maxDim && pow2 < 8192) pow2 *= 2;
            if (importer.maxTextureSize < pow2) { importer.maxTextureSize = pow2; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
            if (importer.alphaIsTransparency) { importer.alphaIsTransparency = false; dirty = true; }
            if (dirty) importer.SaveAndReimport();

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(artPath);
            if (sprite == null) { Debug.LogError("[L0SceneSearch] artwork does not load as Sprite: " + artPath); return false; }

            // mask atlas: validate exact tile-grid dimensions and import uncompressed when present;
            // a missing/invalid atlas never blocks word type generation
            Texture2D maskTex = null;
            string maskPath = MaskDir + "/" + scene.id + ".png";
            if (File.Exists(maskPath))
            {
                int cols = MaskColumns(scene.targets.Length);
                int rows = MaskRows(scene.targets.Length);
                int expectW = cols * MaskTileWidth;
                int expectH = rows * MaskTileHeight;
                var maskImporter = AssetImporter.GetAtPath(maskPath) as TextureImporter;
                if (maskImporter == null)
                {
                    Debug.LogError("[L0SceneSearch] no texture importer for mask " + maskPath);
                }
                else
                {
                    int mw, mh;
                    maskImporter.GetSourceTextureWidthAndHeight(out mw, out mh);
                    if (mw != expectW || mh != expectH)
                    {
                        Debug.LogError($"[L0SceneSearch] mask atlas {scene.id} dimensions {mw}x{mh} != expected {expectW}x{expectH} (cols {cols} rows {rows}) — mask not wired");
                    }
                    else
                    {
                        bool mdirty = false;
                        if (maskImporter.textureType != TextureImporterType.Default) { maskImporter.textureType = TextureImporterType.Default; mdirty = true; }
                        if (maskImporter.mipmapEnabled) { maskImporter.mipmapEnabled = false; mdirty = true; }
                        if (maskImporter.wrapMode != TextureWrapMode.Clamp) { maskImporter.wrapMode = TextureWrapMode.Clamp; mdirty = true; }
                        if (maskImporter.filterMode != FilterMode.Bilinear) { maskImporter.filterMode = FilterMode.Bilinear; mdirty = true; }
                        if (maskImporter.textureCompression != TextureImporterCompression.Uncompressed) { maskImporter.textureCompression = TextureImporterCompression.Uncompressed; mdirty = true; }
                        if (maskImporter.npotScale != TextureImporterNPOTScale.None) { maskImporter.npotScale = TextureImporterNPOTScale.None; mdirty = true; }
                        if (maskImporter.maxTextureSize < 4096) { maskImporter.maxTextureSize = 4096; mdirty = true; }
                        if (!maskImporter.alphaIsTransparency) { maskImporter.alphaIsTransparency = true; mdirty = true; }
                        if (mdirty) maskImporter.SaveAndReimport();
                        maskTex = AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath);
                        if (maskTex == null) Debug.LogError("[L0SceneSearch] mask atlas does not load as Texture2D: " + maskPath);
                    }
                }
            }

            // upsert scene ScriptableObject (GUID preserved by existing .meta)
            string scenePath = SceneDataDir + "/" + scene.id + ".asset";
            var sceneAsset = AssetDatabase.LoadAssetAtPath<L0SceneSearchScene>(scenePath);
            if (sceneAsset == null)
            {
                sceneAsset = ScriptableObject.CreateInstance<L0SceneSearchScene>();
                AssetDatabase.CreateAsset(sceneAsset, scenePath);
            }
            sceneAsset.artwork = sprite;
            sceneAsset.maskAtlas = maskTex;
            var targets = new List<L0SceneSearchTarget>();
            foreach (var t in scene.targets)
            {
                targets.Add(new L0SceneSearchTarget
                {
                    answer = (L0SceneSearchAnswer)Enum.Parse(typeof(L0SceneSearchAnswer), t.answer),
                    label = t.label,
                    labelZh = t.zh ?? string.Empty,
                    center = new Vector2(t.x, t.y),
                    boundsSize = new Vector2(t.width, t.height),
                });
            }
            sceneAsset.targets = targets.ToArray();
            EditorUtility.SetDirty(sceneAsset);

            // one interaction type per word target; correctAnswer is definitional and always forced
            for (int i = 0; i < scene.targets.Length; i++)
            {
                var t = scene.targets[i];
                string typePath = InteractionDir + "/" + L0InteractionTypeExporter.WordCardFileName("放大镜找物", t.label) + ".asset";
                var existing = AssetDatabase.LoadMainAssetAtPath(typePath);
                if (existing != null && !(existing is L0InteractionType))
                {
                    Debug.LogError("[L0SceneSearch] incompatible existing asset at " + typePath + " — word skipped");
                    continue;
                }
                var type = existing as L0InteractionType;
                if (type == null)
                {
                    type = ScriptableObject.CreateInstance<L0InteractionType>();
                    if (type.templateConfig == null) type.templateConfig = new L0PopupTemplateSettings();
                    type.templateConfig.title = char.ToUpperInvariant(t.label[0]) + t.label.Substring(1);
                    type.templateConfig.enablePassCondition = true;
                    AssetDatabase.CreateAsset(type, typePath);
                }
                else if (type.templateConfig == null)
                {
                    type.templateConfig = new L0PopupTemplateSettings
                    {
                        title = char.ToUpperInvariant(t.label[0]) + t.label.Substring(1),
                        enablePassCondition = true,
                    };
                }

                var answer = (L0SceneSearchAnswer)Enum.Parse(typeof(L0SceneSearchAnswer), t.answer);
                var entries = type.modules != null ? new List<L0InteractionModuleEntry>(type.modules) : new List<L0InteractionModuleEntry>();
                int idx = entries.FindIndex(e => e != null && e.moduleConfig is L0SceneSearchSettings);
                if (idx >= 0)
                {
                    var e = entries[idx];
                    e.modulePrefab = modulePrefab;
                    var scs = (L0SceneSearchSettings)e.moduleConfig;
                    scs.scene = sceneAsset;
                    scs.correctAnswer = answer;
                    e.moduleConfig = scs;
                    if (e.moduleLayout == null) e.moduleLayout = new L0ModuleTransformLayout();
                }
                else
                {
                    entries.Add(new L0InteractionModuleEntry
                    {
                        modulePrefab = modulePrefab,
                        moduleConfig = new L0SceneSearchSettings
                        {
                            scene = sceneAsset,
                            correctAnswer = answer,
                        },
                        moduleLayout = new L0ModuleTransformLayout(),
                    });
                }
                type.modules = entries.ToArray();
                EditorUtility.SetDirty(type);
                typesBuilt++;
            }
            return true;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string leaf = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
