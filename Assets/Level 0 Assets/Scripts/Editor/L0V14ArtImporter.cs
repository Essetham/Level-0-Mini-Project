using System.IO;
using UnityEditor;
using UnityEngine;

namespace L0Demo.V14.EditorTools
{
    /// <summary>Applies sprite import settings + 9-slice borders to the baked UI14 sprites.</summary>
    public static class L0V14ArtImporter
    {
        private const string Dir = "Assets/Level 0 Assets/Art/UI14";

        [MenuItem("Tools/Level 0/V14/0. Import UI14 Sprites", false, 199)]
        public static void ImportAll()
        {
            var manifestPath = Path.Combine(Dir, "manifest.json");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning("[L0V14] manifest missing: " + manifestPath);
                return;
            }

            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(manifestPath));
            foreach (var e in manifest.entries)
            {
                var path = Dir + "/" + e.file;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                    importer = AssetImporter.GetAtPath(path) as TextureImporter;
                }
                if (importer == null) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 2048;
                importer.spritePixelsPerUnit = 100f;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteGenerateFallbackPhysicsShape = false;
                if (e.border != null && e.border.Length == 4)
                    settings.spriteBorder = new Vector4(e.border[0], e.border[1], e.border[2], e.border[3]);
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            AssetDatabase.Refresh();
            Debug.Log($"[L0V14] imported {manifest.entries.Length} UI14 sprites");
        }

        [System.Serializable]
        public class Entry
        {
            public string file;
            public int w;
            public int h;
            public int[] border;
        }

        [System.Serializable]
        public class Manifest
        {
            public Entry[] entries;
        }

        private static Manifest _cache;

        public static Manifest Load()
        {
            if (_cache != null) return _cache;
            var path = Path.Combine(Dir, "manifest.json");
            if (!File.Exists(path)) return _cache = new Manifest { entries = new Entry[0] };
            _cache = JsonUtility.FromJson<Manifest>(File.ReadAllText(path));
            if (_cache.entries == null) _cache.entries = new Entry[0];
            return _cache;
        }
    }
}
