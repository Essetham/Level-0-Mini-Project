using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace L0Demo.V14.EditorTools
{
    public static class L0InteractionTypeExporter
    {
        public const string DefaultDir = "Assets/Level0Assets/Data/InteractionTypes";
        private const string TestScenePath = "Assets/Level0Assets/Scenes/L0InteractionTest.unity";

        public static bool ApplyToControllerInEditor(L0PopupTemplateController ctrl, L0InteractionType asset)
        {
            if (ctrl == null || asset == null || ctrl.contentRoot == null) return false;
            if (PrefabUtility.IsPartOfPrefabAsset(ctrl.gameObject) && PrefabStageUtility.GetPrefabStage(ctrl.gameObject) == null)
                return false;

            Undo.RegisterFullObjectHierarchyUndo(ctrl.gameObject, "Load L0InteractionType");
            ctrl.interactionType = asset;
            ctrl.config = asset.templateConfig != null ? asset.templateConfig.Clone() : new L0PopupTemplateSettings();
            if (ctrl.titleText != null)
                ctrl.titleText.text = ctrl.config.title ?? string.Empty;

            for (int i = ctrl.contentRoot.childCount - 1; i >= 0; i--)
            {
                var childGo = ctrl.contentRoot.GetChild(i).gameObject;
                Undo.DestroyObjectImmediate(childGo);
            }

            var spawned = new List<L0PopupModuleBase>();
            if (asset.modules != null)
            {
                for (int i = 0; i < asset.modules.Length; i++)
                {
                    var entry = asset.modules[i];
                    if (entry == null || entry.modulePrefab == null) continue;
                    var instGo = PrefabUtility.InstantiatePrefab(entry.modulePrefab.gameObject, ctrl.contentRoot) as GameObject;
                    if (instGo == null)
                    {
                        instGo = UnityEngine.Object.Instantiate(entry.modulePrefab.gameObject, ctrl.contentRoot);
                        instGo.name = entry.modulePrefab.gameObject.name;
                    }
                    Undo.RegisterCreatedObjectUndo(instGo, "Load L0InteractionType Module");
                    var mod = instGo.GetComponent<L0PopupModuleBase>();
                    if (mod != null)
                    {
                        mod.BindHost(ctrl);
                        if (entry.moduleConfig != null) mod.ApplySettings(entry.moduleConfig);
                        mod.ApplyInspectorToView();
                        if ((ctrl.config != null && ctrl.config.useCustomLayout) || (entry.moduleLayout != null && entry.moduleLayout.useCustomLayout))
                        {
                            if (ctrl.contentLayout != null) ctrl.contentLayout.enabled = false;
                            entry.moduleLayout?.ApplyTo(mod.transform as RectTransform);
                        }
                        spawned.Add(mod);
                    }
                }
            }

            if (ctrl.config != null && ctrl.config.useCustomLayout)
                ctrl.ApplyCustomTemplateLayout();
            else
                ctrl.RebuildAdaptiveLayout();

            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] is L0PopupAudioControllerModule audioCtrl)
                    audioCtrl.AlignToAboveViewImage();
            }

            bool isPrefabInst = PrefabUtility.IsPartOfPrefabInstance(ctrl.gameObject);
            foreach (var comp in ctrl.GetComponentsInChildren<Component>(true))
            {
                if (comp == null) continue;
                EditorUtility.SetDirty(comp);
                if (isPrefabInst && PrefabUtility.IsPartOfPrefabInstance(comp))
                    PrefabUtility.RecordPrefabInstancePropertyModifications(comp);
            }
            EditorUtility.SetDirty(ctrl.gameObject);
            if (PrefabStageUtility.GetPrefabStage(ctrl.gameObject) == null)
            {
                var scene = ctrl.gameObject.scene;
                if (scene.IsValid() && scene.isLoaded)
                    EditorSceneManager.MarkSceneDirty(scene);
            }
            SceneView.RepaintAll();
            return true;
        }

        public static L0InteractionType ExportFromController(L0PopupTemplateController ctrl, string assetPath)
        {
            if (ctrl == null || string.IsNullOrEmpty(assetPath)) return null;
            string dir = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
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

            var asset = AssetDatabase.LoadAssetAtPath<L0InteractionType>(assetPath);
            bool isNew = asset == null;
            if (isNew) asset = ScriptableObject.CreateInstance<L0InteractionType>();

            asset.templateConfig = ctrl.config != null ? ctrl.config.Clone() : new L0PopupTemplateSettings();
            if (ctrl.panelRoot != null)
                asset.templateConfig.customPanelSize = ctrl.panelRoot.sizeDelta;
            if (ctrl.contentRoot != null)
            {
                asset.templateConfig.customContentSize = ctrl.contentRoot.sizeDelta;
                asset.templateConfig.customContentAnchoredPosition = ctrl.contentRoot.anchoredPosition;
            }

            var entries = new List<L0InteractionModuleEntry>();
            if (ctrl.contentRoot != null)
            {
                for (int i = 0; i < ctrl.contentRoot.childCount; i++)
                {
                    var inst = ctrl.contentRoot.GetChild(i).GetComponent<L0PopupModuleBase>();
                    if (inst == null) continue;

                    var source = PrefabUtility.GetCorrespondingObjectFromOriginalSource(inst);
                    var modulePrefab = source != null ? source : inst;
                    var modLayout = new L0ModuleTransformLayout();
                    modLayout.CaptureFrom(inst.transform as RectTransform, ctrl.config != null && ctrl.config.useCustomLayout);
                    entries.Add(new L0InteractionModuleEntry
                    {
                        modulePrefab = modulePrefab,
                        moduleConfig = inst.Settings?.Clone(),
                        moduleLayout = modLayout,
                    });
                }
            }
            asset.modules = entries.ToArray();

            if (isNew) AssetDatabase.CreateAsset(asset, assetPath);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        [MenuItem("Tools/Level 0/V14/8. Export InteractionTypes from L0InteractionTest", false, 208)]
        public static void ExportAllFromTestScene()
        {
            var activeScene = SceneManager.GetActiveScene();
            string restorePath = activeScene.path;
            if (activeScene.isDirty)
            {
                EditorSceneManager.SaveOpenScenes();
            }

            try
            {
                EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
                var controllers = FindAllControllersInActiveScene();
                Directory.CreateDirectory(DefaultDir);
                var names = new List<string>();
                var usedNames = new HashSet<string>();
                foreach (var ctrl in controllers)
                {
                    string baseName = ComponentFileName(ctrl.gameObject.name);
                    string name = baseName;
                    int suffix = 2;
                    while (!usedNames.Add(name)) name = baseName + "_" + suffix++;
                    string path = DefaultDir + "/" + name + ".asset";
                    var asset = ExportFromController(ctrl, path);
                    if (asset != null) names.Add(name + ".asset");
                }
                Debug.Log("[L0V14] exported " + names.Count + " L0InteractionType assets: " + string.Join(", ", names));
            }
            catch (Exception e)
            {
                Debug.LogError("[L0V14] export interaction types failed: " + e);
            }
            finally
            {
                if (!string.IsNullOrEmpty(restorePath) && restorePath != TestScenePath && File.Exists(restorePath))
                    EditorSceneManager.OpenScene(restorePath, OpenSceneMode.Single);
            }
        }

        private static List<L0PopupTemplateController> FindAllControllersInActiveScene()
        {
            var result = new List<L0PopupTemplateController>();
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
                result.AddRange(root.GetComponentsInChildren<L0PopupTemplateController>(true));
            return result;
        }

        // shared interaction-type asset naming: 词卡_{cardType}_{word} for word cards,
        // 组件_-prefixed for direct component types; both preserve original case/space/hyphen
        public static string WordCardFileName(string cardType, string word)
        {
            return SanitizeFileName("词卡_" + (cardType ?? string.Empty) + "_" + (word ?? string.Empty));
        }

        public static string ComponentFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) name = "L0InteractionType";
            if (!name.StartsWith("组件_")) name = "组件_" + name;
            return SanitizeFileName(name);
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "L0InteractionType";
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name;
        }
    }
}
