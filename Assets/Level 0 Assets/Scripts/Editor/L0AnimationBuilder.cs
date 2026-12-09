using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace L0Demo.Editor
{
    public static class L0AnimationBuilder
    {
        private const string Root = "Assets/Level 0 Assets";
        private const string Clips = Root + "/Animations/Clips";
        private const string Controllers = Root + "/Animations/Controllers";

        [MenuItem("Tools/Level 0/3. Build Animations", false, 3)]
        public static void Build()
        {
            System.IO.Directory.CreateDirectory(Clips);
            System.IO.Directory.CreateDirectory(Controllers);

            var poster = MakeLoop("L0_Poster_Drift", "m_LocalScale.x", "m_LocalScale.y", 1f, 1.02f, 12f);
            var go = MakeKeyed("L0_GO_Wiggle", 7.2f, new[]
            {
                (0f, 0f), (5.8f, 0f), (6.0f, -2f), (6.25f, 2f), (6.5f, -1.2f), (6.75f, 0.8f), (7.0f, 0f), (7.2f, 0f)
            });
            var tile = MakeLoop("L0_Tile_Current", "m_LocalScale.x", "m_LocalScale.y", 1f, 1.012f, 1.7f);
            var pouch = MakeKeyed("L0_Pouch_Breathe", 4f, new[] { (0f, -0.6f), (2f, 0.6f), (4f, -0.6f) });
            var badge = MakeLoop("L0_NewBadge_Pulse", "m_LocalScale.x", "m_LocalScale.y", 1f, 1.08f, 1.6f);
            var star = MakeLoop("L0_Star_Twinkle", "m_LocalScale.x", "m_LocalScale.y", 1f, 1.15f, 1.2f);

            var lib = AssetDatabase.LoadAssetAtPath<L0AnimatorLibrary>(Root + "/Data/L0AnimatorLibrary.asset");
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<L0AnimatorLibrary>();
                AssetDatabase.CreateAsset(lib, Root + "/Data/L0AnimatorLibrary.asset");
            }
            lib.posterDrift = MakeController("L0_Poster_Drift", poster);
            lib.goWiggle = MakeController("L0_GO_Wiggle", go);
            lib.tileCurrent = MakeController("L0_Tile_Current", tile);
            lib.pouchBreathe = MakeController("L0_Pouch_Breathe", pouch);
            lib.newBadgePulse = MakeController("L0_NewBadge_Pulse", badge);
            lib.starTwinkle = MakeController("L0_Star_Twinkle", star);
            EditorUtility.SetDirty(lib);

            var config = AssetDatabase.LoadAssetAtPath<L0DemoConfig>(Root + "/Data/L0DemoConfig.asset");
            if (config != null)
            {
                config.animators = lib;
                EditorUtility.SetDirty(config);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[L0] animations built");
        }

        private static AnimationClip MakeLoop(string name, string xProp, string yProp, float from, float to, float duration)
        {
            var clip = LoadOrCreate(name, true);
            var cx = new AnimationCurve(new Keyframe(0f, from), new Keyframe(duration * 0.5f, to), new Keyframe(duration, from));
            var cy = new AnimationCurve(new Keyframe(0f, from), new Keyframe(duration * 0.5f, to), new Keyframe(duration, from));
            AnimationUtility.SetEditorCurve(clip, Binding(xProp), cx);
            AnimationUtility.SetEditorCurve(clip, Binding(yProp), cy);
            Save(clip);
            return clip;
        }

        private static AnimationClip MakeKeyed(string name, float duration, (float t, float v)[] keys)
        {
            var clip = LoadOrCreate(name, true);
            var curve = new AnimationCurve();
            foreach (var k in keys) curve.AddKey(k.t, k.v);
            AnimationUtility.SetEditorCurve(clip, Binding("localEulerAnglesRaw.z"), curve);
            Save(clip);
            return clip;
        }

        private static EditorCurveBinding Binding(string property)
            => EditorCurveBinding.FloatCurve(string.Empty, typeof(RectTransform), property);

        private static AnimationClip LoadOrCreate(string name, bool loop)
        {
            var path = $"{Clips}/{name}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip { name = name };
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
            return clip;
        }

        private static void Save(AnimationClip clip) => EditorUtility.SetDirty(clip);

        private static RuntimeAnimatorController MakeController(string name, AnimationClip clip)
        {
            var path = $"{Controllers}/{name}.controller";
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddMotion(clip);
            var sm = controller.layers[0].stateMachine;
            if (sm.states.Length > 0) sm.defaultState = sm.states[0].state;
            EditorUtility.SetDirty(controller);
            return controller;
        }
    }
}
