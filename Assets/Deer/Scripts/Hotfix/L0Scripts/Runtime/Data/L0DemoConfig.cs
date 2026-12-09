using TMPro;
using UnityEngine;

namespace L0Demo
{
    [CreateAssetMenu(fileName = "L0DemoConfig", menuName = "Level 0/Demo Config")]
    public class L0DemoConfig : ScriptableObject
    {
        public L0ArtMap artMap;
        public L0VectorMap vectorMap;
        public TMP_FontAsset latinFont;
        public TMP_FontAsset cjkFont;
        public TMP_FontAsset arcadeBodyFont;
        public TMP_FontAsset arcadeHeadingFont;
        public TMP_FontAsset magicCommandFont;
        public TMP_FontAsset magicDisplayFont;
        public TextAsset magicLayerGeometry;
        public Material arcadeBlurMaterial;
        public L0AnimatorLibrary animators;
        public AudioClip bgm;
        public AudioClip[] narration;
        public AudioClip[] words;
        public AudioClip[] sfx;
        public Material vectorMaterial;

        [Header("Unified Audio")]
        [Range(0f, 1f)] public float musicVolume = .35f;
        [Range(0f, 1f)] public float voiceVolume = 1f;
        [Range(0f, 1f)] public float effectsVolume = .72f;
        public UnityEngine.Audio.AudioMixerGroup musicGroup;
        public UnityEngine.Audio.AudioMixerGroup voiceGroup;
        public UnityEngine.Audio.AudioMixerGroup effectsGroup;
        public L0AudioCue[] musicCues = new L0AudioCue[0];
        public L0AudioCue[] voiceCues = new L0AudioCue[0];
        public L0AudioCue[] effectCues = new L0AudioCue[0];

        [Header("Story Scenes (20 Units x 3 Lessons)")]
        [SerializeField] private bool showStoryReturnButton = true;
        [SerializeField] private L0StoryUnitConfig[] storyUnits = new L0StoryUnitConfig[0];

        public bool ShowStoryReturnButton => showStoryReturnButton;
        public L0StoryUnitConfig[] StoryUnits => storyUnits;

        private void OnValidate() => EnsureStoryUnits();

        public void EnsureStoryUnits()
        {
            var old = storyUnits ?? new L0StoryUnitConfig[0];
            var next = new L0StoryUnitConfig[L0Data.UnitCount];
            for (int u = 0; u < next.Length; u++)
            {
                var def = L0Data.Units[u];
                var unit = FindUnit(old, def.id, u) ?? new L0StoryUnitConfig();
                unit.unitId = def.id;
                unit.label = $"Unit {u + 1:00} · {def.title}";
                var oldLessons = unit.lessons ?? new L0StoryLessonConfig[0];
                var lessons = new L0StoryLessonConfig[L0Data.LessonsPerUnit];
                for (int l = 0; l < lessons.Length; l++)
                {
                    var lesson = l < oldLessons.Length && oldLessons[l] != null ? oldLessons[l] : new L0StoryLessonConfig();
                    var sDef = def.stories[l];
                    lesson.storyId = sDef.id;
                    lesson.label = $"Lesson {l + 1} · {sDef.title}";
#if UNITY_EDITOR
                    if (lesson.sceneAsset != null)
                    {
                        lesson.scenePath = UnityEditor.AssetDatabase.GetAssetPath(lesson.sceneAsset);
                        lesson.sceneName = lesson.sceneAsset.name;
                    }
                    else
                    {
                        lesson.scenePath = string.Empty;
                        lesson.sceneName = string.Empty;
                    }
#endif
                    lessons[l] = lesson;
                }
                unit.lessons = lessons;
                next[u] = unit;
            }
            storyUnits = next;
        }

        private static L0StoryUnitConfig FindUnit(L0StoryUnitConfig[] units, string unitId, int index)
        {
            foreach (var unit in units)
                if (unit != null && unit.unitId == unitId) return unit;
            return index < units.Length && units[index] != null && string.IsNullOrEmpty(units[index].unitId) ? units[index] : null;
        }

        public L0StoryLessonConfig GetStoryLesson(int unitIndex, int lessonIndex)
        {
            if (storyUnits == null || unitIndex < 0 || unitIndex >= storyUnits.Length) return null;
            var unit = storyUnits[unitIndex];
            if (unit?.lessons == null || lessonIndex < 0 || lessonIndex >= unit.lessons.Length) return null;
            return unit.lessons[lessonIndex];
        }

        public bool IsStoryUnlocked(int unitIndex, int lessonIndex) => GetStoryLesson(unitIndex, lessonIndex)?.unlocked == true;

        public bool IsUnitForceUnlocked(int unitIndex)
        {
            for (int l = 0; l < L0Data.LessonsPerUnit; l++)
                if (IsStoryUnlocked(unitIndex, l)) return true;
            return false;
        }
    }

    [System.Serializable]
    public sealed class L0StoryLessonConfig
    {
        public string label;
        public string storyId;
        public bool unlocked;
#if UNITY_EDITOR
        public UnityEditor.SceneAsset sceneAsset;
#endif
        [HideInInspector] public string scenePath;
        [HideInInspector] public string sceneName;

        public bool HasScene => !string.IsNullOrEmpty(scenePath) || !string.IsNullOrEmpty(sceneName);
    }

    [System.Serializable]
    public sealed class L0StoryUnitConfig
    {
        public string label;
        public string unitId;
        public L0StoryLessonConfig[] lessons = new L0StoryLessonConfig[L0Data.LessonsPerUnit];
    }

    [System.Serializable]
    public sealed class L0AudioCue
    {
        public string id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }
}
