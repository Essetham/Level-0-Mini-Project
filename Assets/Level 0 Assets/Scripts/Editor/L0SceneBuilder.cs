using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace L0Demo.Editor
{
    public static class L0SceneBuilder
    {
        [MenuItem("Tools/Level 0/2. Build Scene", false, 2)]
        public static void BuildScene()
        {
            var config = AssetDatabase.LoadAssetAtPath<L0DemoConfig>("Assets/Level 0 Assets/Data/L0DemoConfig.asset");
            if (config == null)
            {
                Debug.LogError("[L0] Run Tools/Level 0/1. Setup Assets first.");
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var go = new GameObject("L0Demo");
            var boot = go.AddComponent<L0DemoBootstrap>();
            boot.config = config;

            const string path = "Assets/Level 0 Assets/Scenes/L0Demo.unity";
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.Refresh();
            Debug.Log("[L0] Scene saved: " + path);
        }

        [MenuItem("Tools/Level 0/Open Scene", false, 3)]
        public static void OpenScene()
        {
            EditorSceneManager.OpenScene("Assets/Level 0 Assets/Scenes/L0Demo.unity");
        }

        [MenuItem("Tools/Level 0/3. Add Editable Screen Layouts", false, 4)]
        public static void AddEditableScreenLayouts()
        {
            const string scenePath = "Assets/Level 0 Assets/Scenes/L0Demo.unity";
            var scene = SceneManager.GetSceneByPath(scenePath);
            if (!scene.IsValid() || !scene.isLoaded)
                scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError("[L0] Could not load L0Demo.unity; no changes were made.");
                return;
            }
            if (scene.isDirty)
            {
                Debug.LogError("[L0] Save or discard existing scene edits before adding layouts; no changes were made.");
                return;
            }

            if (!AddEditableScreenLayoutsInternal(scene)) return;
            Debug.Log("[L0] Editable screen layouts added and saved. Layout edits are used at runtime.");
        }

        internal static bool AddEditableScreenLayoutsInternal(Scene scene)
        {
            const string rootName = "L0Demo";
            const string screensName = "Screens";
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError("[L0] Could not load L0Demo.unity; no changes were made.");
                return false;
            }

            GameObject demo = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == rootName) { demo = root; break; }
            if (demo == null || demo.GetComponent<L0DemoBootstrap>() == null)
            {
                Debug.LogError("[L0] L0DemoBootstrap was not found in L0Demo.unity.");
                return false;
            }

            var names = new[] { "Library", "Book", "StarLibrary", "Pouch", "Album", "Arcade" };
            var prefabs = new GameObject[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = $"Assets/Level 0 Assets/Prefabs/Screens/L0{(names[i] == "Album" ? "WordAlbum" : names[i])}Screen.prefab";
                prefabs[i] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefabs[i] == null)
                {
                    Debug.LogError("[L0] Screen layout prefab is missing: " + path);
                    return false;
                }
            }

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Add editable L0 screen layouts");
            var canvasTransform = demo.transform.Find("L0 Canvas");
            GameObject canvasObject;
            if (canvasTransform == null)
            {
                canvasObject = new GameObject("L0 Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                if (canvasObject.scene != scene) SceneManager.MoveGameObjectToScene(canvasObject, scene);
                Undo.RegisterCreatedObjectUndo(canvasObject, "Create L0 layout canvas");
                Undo.SetTransformParent(canvasObject.transform, demo.transform, "Parent L0 layout canvas");
                var canvas = canvasObject.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 100;
                var scaler = canvasObject.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(2048f, 1536f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                scaler.matchWidthOrHeight = 0.5f;
            }
            else canvasObject = canvasTransform.gameObject;

            var screens = canvasObject.transform.Find(screensName);
            GameObject screensObject;
            if (screens == null)
            {
                screensObject = new GameObject(screensName, typeof(RectTransform));
                if (screensObject.scene != scene) SceneManager.MoveGameObjectToScene(screensObject, scene);
                Undo.RegisterCreatedObjectUndo(screensObject, "Create L0 screen layout root");
                Undo.SetTransformParent(screensObject.transform, canvasObject.transform, "Parent L0 screen layout root");
                var rt = (RectTransform)screensObject.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            else screensObject = screens.gameObject;

            for (int i = 0; i < names.Length; i++)
            {
                var existing = screensObject.transform.Find(names[i]);
                if (existing != null)
                {
                    NormalizeEditableScreen(existing.gameObject);
                    continue;
                }
                var instance = PrefabUtility.InstantiatePrefab(prefabs[i], scene) as GameObject;
                if (instance == null) continue;
                Undo.RegisterCreatedObjectUndo(instance, "Add " + names[i] + " layout");
                instance.name = names[i];
                Undo.SetTransformParent(instance.transform, screensObject.transform, "Parent " + names[i] + " layout");
                var rt = instance.transform as RectTransform;
                if (rt != null)
                {
                    rt.anchorMin = Vector2.zero;
                    rt.anchorMax = Vector2.one;
                    rt.offsetMin = Vector2.zero;
                    rt.offsetMax = Vector2.zero;
                }
                NormalizeEditableScreen(instance);
                instance.SetActive(i == 0);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError("[L0] Editable layouts were created but the scene could not be saved.");
                return false;
            }
            return true;
        }

        [MenuItem("Tools/Level 0/Layout Preview/Library", false, 40)]
        public static void PreviewLibrary() => PreviewLayout("Library");
        [MenuItem("Tools/Level 0/Layout Preview/Book", false, 41)]
        public static void PreviewBook() => PreviewLayout("Book");
        [MenuItem("Tools/Level 0/Layout Preview/Star Library", false, 42)]
        public static void PreviewStarLibrary() => PreviewLayout("StarLibrary");
        [MenuItem("Tools/Level 0/Layout Preview/Pouch", false, 43)]
        public static void PreviewPouch() => PreviewLayout("Pouch");
        [MenuItem("Tools/Level 0/Layout Preview/My Cards", false, 44)]
        public static void PreviewAlbum() => PreviewLayout("Album");
        [MenuItem("Tools/Level 0/Layout Preview/Play Park", false, 45)]
        public static void PreviewArcade() => PreviewLayout("Arcade");
        [MenuItem("Tools/Level 0/Layout Preview/Language - 双语 (zh)", false, 50)]
        public static void PreviewLanguageZh() => PreviewLanguage(false);
        [MenuItem("Tools/Level 0/Layout Preview/Language - ABC (en)", false, 51)]
        public static void PreviewLanguageEn() => PreviewLanguage(true);

        private static void PreviewLayout(string name)
        {
            var screens = GameObject.Find("L0Demo")?.transform.Find("L0 Canvas/Screens");
            if (screens == null)
            {
                Debug.LogWarning("[L0] Add editable screen layouts first.");
                return;
            }
            foreach (Transform child in screens)
            {
                Undo.RecordObject(child.gameObject, "Preview L0 screen layout");
                child.gameObject.SetActive(child.name == name);
                NormalizeEditableScreen(child.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(screens.gameObject.scene);
        }

        private static void PreviewLanguage(bool en)
        {
            var screens = GameObject.Find("L0Demo")?.transform.Find("L0 Canvas/Screens");
            if (screens == null)
            {
                Debug.LogWarning("[L0] Add editable screen layouts first.");
                return;
            }

            SetText(screens, "Library/PreviewTag", en ? "Preview" : "预览");
            SetText(screens, "Library/Goal/Hint", en ? "Collect stars so the bear delivers your parcel." : "累计星星，小熊送来包裹。");
            SetText(screens, "Library/Goal/LockedLabel", en ? "Locked" : "尚未解锁");
            SetText(screens, "Library/Goal/Remaining", en ? "5 stars to go" : "还差 5");

            SetText(screens, "Book/Knowledge/Label", en ? "Unit Vocabulary" : "单元知识");
            var thumb = screens.Find("Book/Language/Thumb") as RectTransform;
            if (thumb != null)
            {
                Undo.RecordObject(thumb, "Preview L0 language");
                thumb.anchoredPosition = new Vector2((en ? 50f : 2f) * L0UI.Scale, -10f * L0UI.Scale);
            }
            SetColor(screens, "Book/Language/Zh/Label", en ? L0Colors.Hex("#54674f") : L0Colors.Hex("#2e5141"));
            SetColor(screens, "Book/Language/En/Label", en ? L0Colors.Hex("#2e5141") : L0Colors.Hex("#54674f"));
            SetText(screens, "Book/LanguageHint/Text", en ? "Switch to All-English mode" : "中文引导用户探索，英文承担教学主体");
            var panel = screens.Find("Book/GamePanel");
            if (panel != null)
                foreach (Transform tile in panel)
                    if (tile.name == "GameTile")
                        SetText(tile, "Record", RewriteRecord(GetText(tile, "Record"), en));

            var starLibrary = screens.Find("StarLibrary");
            if (starLibrary != null)
                foreach (var label in starLibrary.GetComponentsInChildren<TMP_Text>(true))
                    if (label.name == "Unlocked")
                    {
                        Undo.RecordObject(label, "Preview L0 language");
                        label.text = en ? "Unlocked" : "已解锁";
                    }
            SetText(screens, "StarLibrary/Detail/PreviewLabel", en ? "Preview" : "预览");

            SetText(screens, "Album/Focus/Flip/Label", en ? "Flip" : "翻面");
            SetText(screens, "Album/Focus/Place/Label", en ? "Place" : "归位");
            SetActive(screens, "Album/Focus/Card/Back/Zh", !en);

            EditorSceneManager.MarkSceneDirty(screens.gameObject.scene);
            Debug.Log("[L0] Edit Mode language preview set to: " + (en ? "ABC (en)" : "双语 (zh)"));
        }

        private static string RewriteRecord(string text, bool en)
        {
            string result = text
                .Replace("练习 ", en ? "Practice " : "练习 ")
                .Replace("Practice ", en ? "Practice " : "练习 ")
                .Replace("已完成", en ? "Complete" : "已完成")
                .Replace("Complete", en ? "Complete" : "已完成");
            if (result.EndsWith("次") || result.EndsWith("×"))
                result = result.Substring(0, result.Length - 1) + (en ? "×" : "次");
            return result;
        }

        private static string GetText(Transform root, string path)
        {
            var label = root.Find(path)?.GetComponent<TMP_Text>();
            return label != null ? label.text : string.Empty;
        }

        private static void SetText(Transform root, string path, string value)
        {
            var label = root.Find(path)?.GetComponent<TMP_Text>();
            if (label == null)
            {
                Debug.LogWarning("[L0] Language preview target is missing: " + path);
                return;
            }
            Undo.RecordObject(label, "Preview L0 language");
            label.text = value;
        }

        private static void SetColor(Transform root, string path, Color color)
        {
            var label = root.Find(path)?.GetComponent<TMP_Text>();
            if (label == null)
            {
                Debug.LogWarning("[L0] Language preview target is missing: " + path);
                return;
            }
            Undo.RecordObject(label, "Preview L0 language");
            label.color = color;
        }

        private static void SetActive(Transform root, string path, bool active)
        {
            var target = root.Find(path);
            if (target == null)
            {
                Debug.LogWarning("[L0] Language preview target is missing: " + path);
                return;
            }
            Undo.RecordObject(target.gameObject, "Preview L0 language");
            target.gameObject.SetActive(active);
        }

        private static void NormalizeEditableScreen(GameObject screen)
        {
            Undo.RecordObject(screen.transform, "Normalize L0 screen layout");
            screen.transform.localScale = Vector3.one;
            var group = screen.GetComponent<CanvasGroup>();
            if (group == null) return;
            Undo.RecordObject(group, "Normalize L0 screen layout");
            group.alpha = 1f;
        }
    }
}
