using System;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    [Serializable]
    public class L0V14MwOption
    {
        public string word;
        public string labelEn;
        public string labelZh;
        public string artKey;
    }

    [Serializable]
    public class L0V14MwWordItem
    {
        public string word;
        public string anchor;
        public string titleEn;
        public string titleZh;
        public string ipa;
        public string hintEn;
        public string hintZh;
        public string promptEn;
        public string promptZh;
        public string challengeKind;
        public L0V14MwOption[] options;
        public int correctIndex;
        public float roomX;
        public float roomY;
        public string audioEn;
        public string artKey;
    }

    [Serializable]
    public class L0V14MwConfig
    {
        public string version;
        public int total;
        public int milestoneFirst;
        public int milestoneFinal;
        public L0V14MwWordItem[] words;

        public static L0V14MwConfig Load()
        {
            var asset = Resources.Load<TextAsset>("L0V14/miniworld_config");
            if (asset == null) return null;
            return JsonUtility.FromJson<L0V14MwConfig>(asset.text);
        }
    }


}
