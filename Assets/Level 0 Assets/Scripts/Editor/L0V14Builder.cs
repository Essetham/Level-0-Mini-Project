using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace L0Demo.V14.EditorTools
{
    /// <summary>Builds the v1.4 asset libraries and the five standalone scenes.</summary>
    public static class L0V14Builder
    {
        private const string Root = "Assets/Level 0 Assets";
        private const string SceneDir = Root + "/Scenes/V14";
        private const string ResourceDir = Root + "/Resources/L0V14";
        private const string AudioDir = Root + "/Audio/FromV14";
        private const string ArtDir = Root + "/Art/FromV14";

        [MenuItem("Tools/Level 0/V14/1. Build Asset Libraries", false, 201)]
        public static void BuildLibraries()
        {
            Directory.CreateDirectory(ResourceDir);

            var audio = ScriptableObject.CreateInstance<L0V14AudioLibrary>();
            var clips = new List<L0V14ClipEntry>();
            var clipKeys = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { AudioDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) continue;
                AddClipEntry(clips, clipKeys, Path.GetFileName(path), clip);
                AddClipEntry(clips, clipKeys, Path.GetFileNameWithoutExtension(path), clip);
            }
            audio.entries = clips.ToArray();
            Save(audio, ResourceDir + "/L0V14Audio.asset");

            var art = ScriptableObject.CreateInstance<L0V14ArtLibrary>();
            var sprites = new List<L0V14SpriteEntry>();
            var spriteKeys = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtDir }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid).Replace('\\', '/');
                var ext = Path.GetExtension(path).ToLowerInvariant();
                if (ext != ".webp" && ext != ".png" && ext != ".jpg" && ext != ".jpeg") continue;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                var isStoryboard = path.IndexOf("/Storyboards/", System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (importer != null)
                {
                    var dirty = false;
                    if (importer.textureType != TextureImporterType.Sprite)
                    {
                        importer.textureType = TextureImporterType.Sprite;
                        importer.spriteImportMode = SpriteImportMode.Single;
                        importer.mipmapEnabled = false;
                        dirty = true;
                    }
                    if (isStoryboard)
                    {
                        if (importer.spriteImportMode != SpriteImportMode.Single)
                        {
                            importer.spriteImportMode = SpriteImportMode.Single;
                            dirty = true;
                        }
                        if (importer.maxTextureSize != 1024)
                        {
                            importer.maxTextureSize = 1024;
                            dirty = true;
                        }
                        if (importer.mipmapEnabled)
                        {
                            importer.mipmapEnabled = false;
                            dirty = true;
                        }
                    }
                    if (dirty) importer.SaveAndReimport();
                }
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) continue;
                AddSpriteEntry(sprites, spriteKeys, Path.GetFileName(path), sprite);
                AddSpriteEntry(sprites, spriteKeys, Path.GetFileNameWithoutExtension(path), sprite);
            }
            art.entries = sprites.ToArray();
            Save(art, ResourceDir + "/L0V14Art.asset");

            AssetDatabase.SaveAssets();
            Debug.Log($"[L0V14] audio entries={audio.entries.Length} art entries={art.entries.Length}");
        }

        [MenuItem("Tools/Level 0/V14/2. Build Scenes", false, 202)]
        public static void BuildScenes()
        {
            Directory.CreateDirectory(SceneDir);

            L0V14LessonSceneBuilder.BuildAll();
            L0V14MiniWorldPopupBuilder.BuildAll();
            L0V14MiniWorldSceneBuilder.Build();
            CreateTheaterScene();

            AssetDatabase.Refresh();
            AddScenesToBuildSettings();
            WireConfig();
            Debug.Log("[L0V14] scenes built");
        }

        [MenuItem("Tools/Level 0/V14/3. Build Everything", false, 200)]
        public static void BuildAll()
        {
            BuildLibraries();
            BuildScenes();
        }


        private static void AddClipEntry(List<L0V14ClipEntry> entries, HashSet<string> keys, string key, AudioClip clip)
        {
            if (string.IsNullOrEmpty(key) || clip == null || !keys.Add(key)) return;
            entries.Add(new L0V14ClipEntry { key = key, clip = clip });
        }

        private static void AddSpriteEntry(List<L0V14SpriteEntry> entries, HashSet<string> keys, string key, Sprite sprite)
        {
            if (string.IsNullOrEmpty(key) || sprite == null || !keys.Add(key)) return;
            entries.Add(new L0V14SpriteEntry { key = key, sprite = sprite });
        }

        private static void Save(Object asset, string path)
        {
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(asset, path);
        }

        private static void CreateStoryScene(string storyId, string sceneName, string title)
        {
            var scene = BeginScene();
            CreateCamera();
            var go = new GameObject("L0 V14 Story", typeof(L0V14StoryPlayer));
            go.GetComponent<L0V14StoryPlayer>().StoryId = storyId;
            EndScene(scene, SceneDir + "/" + sceneName + ".unity");
        }

        private static void CreateMiniWorldSceneLegacy()
        {
            var scene = BeginScene();
            CreateCamera();
            new GameObject("L0 V14 Mini World", typeof(L0V14MiniWorldPlayer));
            EndScene(scene, SceneDir + "/L0MiniWorld.unity");
        }

        private static void CreateTheaterScene()
        {
            var scene = BeginScene();
            CreateCamera();
            new GameObject("L0 V14 Theater", typeof(L0V14TheaterPlayer));
            EndScene(scene, SceneDir + "/L0SmallTheater.unity");
        }

        private static Scene BeginScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            return scene;
        }

        private static void EndScene(Scene scene, string path)
        {
            EditorSceneManager.SaveScene(scene, path);
            EditorSceneManager.CloseScene(scene, true);
        }

        private static void CreateCamera()
        {
            var camGo = new GameObject("L0 Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = L0Colors.Paper;
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.tag = "MainCamera";
        }

        private static void AddScenesToBuildSettings()
        {
            var wanted = new[]
            {
                SceneDir + "/L0Story1.unity",
                SceneDir + "/L0Story2.unity",
                SceneDir + "/L0Story3.unity",
                SceneDir + "/L0MiniWorld.unity",
                SceneDir + "/L0SmallTheater.unity"
            };
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var path in wanted)
            {
                if (!File.Exists(path)) continue;
                if (list.Exists(s => s.path == path)) continue;
                list.Add(new EditorBuildSettingsScene(path, true));
            }
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static void WireConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<L0DemoConfig>(Root + "/Data/L0DemoConfig.asset");
            if (config == null)
            {
                Debug.LogWarning("[L0V14] L0DemoConfig not found");
                return;
            }

            var units = config.StoryUnits;
            if (units == null || units.Length == 0) return;
            var unit = units[0];
            if (unit.lessons == null || unit.lessons.Length < 3) return;

            unit.lessons[0].sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneDir + "/L0Story1.unity");
            unit.lessons[1].sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneDir + "/L0Story2.unity");
            unit.lessons[2].sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(SceneDir + "/L0Story3.unity");
            foreach (var lesson in unit.lessons) lesson.unlocked = true;

            var so = new SerializedObject(config);
            var flag = so.FindProperty("showStoryReturnButton");
            if (flag != null) flag.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            Debug.Log("[L0V14] config wired");
        }
    }
}
