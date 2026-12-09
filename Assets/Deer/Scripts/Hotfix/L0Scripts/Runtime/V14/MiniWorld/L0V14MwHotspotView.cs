using System;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    /// <summary>Scene-authored room hotspot bound to one Mini World word.</summary>
    public class L0V14MwHotspotView : MonoBehaviour
    {
        public Button button;
        public Image background;
        public Image stateIcon;
        public Sprite idleSprite;
        public Sprite doneSprite;
        public string word;
        public string anchor;

        private Action<L0V14MwHotspotView> _clicked;
        private bool _done;
        private float _pulse;

        private void Awake()
        {
            if (button == null) button = GetComponent<Button>();
            if (button != null) button.onClick.AddListener(() => _clicked?.Invoke(this));
        }

        public void Bind(string wordId, string anchorId, Action<L0V14MwHotspotView> clicked)
        {
            word = wordId;
            anchor = anchorId;
            _clicked = clicked;
        }

        public void SetDone(bool done)
        {
            _done = done;
            if (background != null) background.sprite = done ? doneSprite : idleSprite;
        }

        public void SetHighlighted(bool highlighted)
        {
            transform.localScale = highlighted ? Vector3.one * 1.18f : Vector3.one;
        }

        private void Update()
        {
            if (_done || background == null) return;
            _pulse += Time.unscaledDeltaTime * 2.6f;
            float a = 0.78f + Mathf.Sin(_pulse) * 0.14f;
            var c = background.color;
            c.a = a;
            background.color = c;
        }
    }


}
