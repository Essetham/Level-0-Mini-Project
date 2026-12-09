using System.IO;
using UnityEditor;
using UnityEngine;

namespace L0Demo.Editor
{
    public static class L0StorySliceAssetSetup
    {
        private const string AssetRoot = "Assets/Level 0 Assets/Art/StorySlice";

        [MenuItem("Tools/Level 0/Story Slice/0. Configure Story Slice Sprite Imports", false, 90)]
        public static void ConfigureStorySliceSprites()
        {
            string fullRoot = Path.Combine(Directory.GetCurrentDirectory(), AssetRoot);
            if (!Directory.Exists(fullRoot))
            {
                Debug.LogWarning("[L0StorySlice] Sprite export folder does not exist: " + AssetRoot);
                return;
            }

            int count = 0;
            foreach (string file in Directory.GetFiles(fullRoot, "*.png", SearchOption.AllDirectories))
            {
                string assetPath = file.Replace('\\', '/');
                int assetsIndex = assetPath.IndexOf("Assets/", System.StringComparison.Ordinal);
                if (assetsIndex >= 0) assetPath = assetPath.Substring(assetsIndex);
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                string name = Path.GetFileNameWithoutExtension(assetPath);
                if (assetPath.Contains("/Slices/"))
                    importer.spriteBorder = BorderFor(name);

                importer.SaveAndReimport();
                count++;
            }
            AssetDatabase.Refresh();
            Debug.Log($"[L0StorySlice] Configured {count} sprite imports under {AssetRoot}.");
        }

        private static Vector4 BorderFor(string name)
        {
            switch (name)
            {
                case "slice_panel_32": return new Vector4(36f, 36f, 36f, 36f);
                case "slice_card_24": return new Vector4(28f, 28f, 28f, 28f);
                case "slice_pill_48": return new Vector4(48f, 48f, 48f, 48f);
                case "slice_outline_24": return new Vector4(28f, 28f, 28f, 28f);
                case "slice_circle": return new Vector4(32f, 32f, 32f, 32f);
                default: return Vector4.zero;
            }
        }
    }
}
