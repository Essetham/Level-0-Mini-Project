using System.IO;
using Unity.VectorGraphics.Editor;
using UnityEditor;
using UnityEngine;

namespace L0Demo.Editor
{
    public static class L0VectorImport
    {
        private const string VectorRoot = "Assets/Level 0 Assets/Art/Vector";

        [MenuItem("Tools/Level 0/6. Configure Vector Import", false, 6)]
        public static void Configure()
        {
            if (!Directory.Exists(VectorRoot))
            {
                Debug.LogWarning("[L0] Vector folder missing: " + VectorRoot);
                return;
            }

            int count = 0;
            foreach (var file in Directory.GetFiles(VectorRoot, "*.svg", SearchOption.AllDirectories))
            {
                var path = file.Replace("\\", "/");
                var importer = AssetImporter.GetAtPath(path) as SVGImporter;
                if (importer == null)
                {
                    Debug.LogWarning("[L0] Not an SVG importer: " + path);
                    continue;
                }
                importer.SvgType = SVGType.VectorSprite;
                importer.SvgPixelsPerUnit = 100f;
                importer.Alignment = Unity.VectorGraphics.VectorUtils.Alignment.Center;
                bool room = path.Contains("/Room/");
                importer.TargetResolution = room ? 512 : 1024;
                importer.ResolutionMultiplier = room ? 0.6f : 1f;
                importer.AdvancedMode = false;
                importer.ViewportOptions = room
                    ? Unity.VectorGraphics.ViewportOptions.PreserveViewport
                    : Unity.VectorGraphics.ViewportOptions.DontPreserve;
                importer.GeneratePhysicsShape = false;
                importer.SaveAndReimport();
                count++;
            }

            AssetDatabase.Refresh();
            L0AssetSetup.RefreshArtMap();
            Debug.Log("[L0] vector import configured: " + count + " svg");
        }
    }
}
