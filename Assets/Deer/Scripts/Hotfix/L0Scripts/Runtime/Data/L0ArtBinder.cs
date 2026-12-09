using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
[ExecuteAlways]
    [RequireComponent(typeof(Image))]
    public class L0ArtBinder : MonoBehaviour
    {
        public string key;
        public bool preserveAspect;

        private Image _image;

        private void OnEnable() => Apply();
        private void OnValidate() => Apply();

        public void Apply()
        {
            if (_image == null) _image = GetComponent<Image>();
            if (_image == null || string.IsNullOrEmpty(key)) return;
            var map = L0ArtMap.Active;
            if (map == null) return;
            var sprite = map.Resolve(key);
            if (sprite == null) return;
            _image.sprite = sprite;
            _image.preserveAspect = preserveAspect;
        }
    }
}
