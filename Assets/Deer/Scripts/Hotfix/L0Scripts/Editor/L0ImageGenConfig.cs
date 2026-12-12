using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace L0Demo.V14.EditorTools
{
    [CreateAssetMenu(fileName = "L0ImageGenConfig", menuName = "Level 0/Image Gen Config (Seedream 5.5)")]
    public class L0ImageGenConfig : ScriptableObject
    {
        public const string DefaultAssetPath = "Assets/Level0Assets/Data/L0ImageGenConfig.asset";
        public const string DefaultOutputDir = "Assets/Level0Assets/Art/Lesson/L0Texture";

        [Header("Volcengine Ark (Doubao-Seedream-5.5)")]
        public string apiUrl = "https://ark.cn-beijing.volces.com/api/v3/images/generations";
        public string model = "doubao-seedream-5-5-261028";
        public string apiKey = "";

        [Header("Default Generation Settings")]
        [TextArea(3, 6)] public string defaultPrompt = "卡通风格，透明背景，儿童英语绘本2D扁平可爱插画，线条清晰，色彩明快，无文字，无水印";
        public string size = "2K";
        public string outputFormat = "png";
        public string background = "transparent";
        public bool watermark = false;
        [Min(10)] public int timeoutSeconds = 120;

        [Header("Output Path")]
        public string outputDirectory = DefaultOutputDir;

        public string ResolveApiKey()
        {
            return !string.IsNullOrWhiteSpace(apiKey) ? apiKey.Trim() : Environment.GetEnvironmentVariable("ARK_API_KEY")?.Trim();
        }

        public static L0ImageGenConfig LoadOrCreate()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<L0ImageGenConfig>(DefaultAssetPath);
            if (cfg != null) return cfg;

            string dir = Path.GetDirectoryName(DefaultAssetPath)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(dir) && !AssetDatabase.IsValidFolder(dir))
            {
                var parts = dir.Split('/');
                string current = parts[0];
                for (int i = 1; i < parts.Length; i++)
                {
                    string next = current + "/" + parts[i];
                    if (!AssetDatabase.IsValidFolder(next))
                        AssetDatabase.CreateFolder(current, parts[i]);
                    current = next;
                }
            }

            cfg = CreateInstance<L0ImageGenConfig>();
            AssetDatabase.CreateAsset(cfg, DefaultAssetPath);
            AssetDatabase.SaveAssets();
            return cfg;
        }

        [MenuItem("Tools/Level 0/V14/Open Image Gen Config", false, 209)]
        private static void OpenImageGenConfig()
        {
            var cfg = LoadOrCreate();
            Selection.activeObject = cfg;
            EditorGUIUtility.PingObject(cfg);
        }
    }
}
