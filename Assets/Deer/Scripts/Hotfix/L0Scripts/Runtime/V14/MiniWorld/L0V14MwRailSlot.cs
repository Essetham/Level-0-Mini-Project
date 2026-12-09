using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>Scene-authored bottom word-rail slot.</summary>
    public class L0V14MwRailSlot : MonoBehaviour
    {
        public Button button;
        public Image background;
        public Image art;
        public TMPro.TMP_Text label;
        public Image collectedMark;
        public string word;
        private int _index;
        private System.Action<int> _clicked;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(() => _clicked?.Invoke(_index));
        }

        public void Bind(int index, string wordId, System.Action<int> clicked)
        {
            _index = index; word = wordId; _clicked = clicked;
        }
    }

}
