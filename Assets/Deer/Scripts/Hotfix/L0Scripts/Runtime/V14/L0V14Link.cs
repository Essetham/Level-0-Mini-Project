using System.Collections.Generic;
using UnityEngine;

namespace L0Demo.V14
{
    /// <summary>Writes v1.4 story / mini-world progress back into the shared L0 save.</summary>
    public static class L0V14Link
    {
        public static bool AddWord(L0DemoState state, string id)
        {
            if (state == null || string.IsNullOrEmpty(id)) return false;
            if (L0Data.Word(id) == null) return false;
            if (state.collectedWords == null) state.collectedWords = new List<string>();
            if (state.collectedWords.Contains(id)) return false;
            state.collectedWords.Add(id);
            L0SaveService.Save(state);
            return true;
        }

        public static void CompleteStory(L0DemoState state, L0V14Content content, string storyId)
        {
            if (state == null || content == null) return;
            int storyIndex = content.StoryIndex(storyId);
            if (storyIndex < 0) return;

            bool firstClear = !state.IsStoryDone(0, storyIndex);
            state.SetStoryDone(0, storyIndex, true);

            if (firstClear)
            {
                if (state.unitStars == null || state.unitStars.Length == 0)
                    state.unitStars = L0DemoState.DefaultUnitStars();
                state.unitStars[0] = Mathf.Min(10, state.unitStars[0] + 1);
                state.totalStars += 1;
            }

            if (state.collectedWords == null) state.collectedWords = new List<string>();
            var lines = L0V14StoryConfigs.LoadLines(storyId);
            if (lines != null && lines.lines != null)
                foreach (var line in lines.lines)
                    if (line != null)
                        foreach (var word in WordsIn((line.en ?? "") + " " + (line.zh ?? "")))
                            if (L0Data.Word(word) != null && !state.collectedWords.Contains(word))
                                state.collectedWords.Add(word);

            L0SaveService.Save(state);
        }

        public static List<string> WordsIn(string text)
        {
            var list = new List<string>();
            if (string.IsNullOrEmpty(text)) return list;
            string norm = text.ToLowerInvariant().Replace("-", " ").Replace("’", "'");
            foreach (var w in L0Data.Words)
            {
                string needle = w.id.ToLowerInvariant().Replace("-", " ");
                if (needle.Length < 2) continue;
                int at = norm.IndexOf(needle, System.StringComparison.Ordinal);
                if (at < 0) continue;
                bool leftOk = at == 0 || !char.IsLetter(norm[at - 1]);
                int end = at + needle.Length;
                bool rightOk = end >= norm.Length || !char.IsLetter(norm[end]);
                if (leftOk && rightOk && !list.Contains(w.id)) list.Add(w.id);
            }
            return list;
        }
    }
}
