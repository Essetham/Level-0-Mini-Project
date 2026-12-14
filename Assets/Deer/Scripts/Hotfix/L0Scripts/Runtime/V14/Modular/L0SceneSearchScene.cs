using System;
using UnityEngine;

namespace L0Demo.V14
{
    public class L0SceneSearchScene : ScriptableObject
    {
        public Sprite artwork;
        [Tooltip("Mask atlas: white+alpha tiles 384x240, tile 0 = union silhouette, tiles 1..N = targets in JSON order. Normalized bottom-origin tile grid.")]
        public Texture2D maskAtlas;
        public L0SceneSearchTarget[] targets = Array.Empty<L0SceneSearchTarget>();
    }

    [Serializable]
    public class L0SceneSearchTarget
    {
        public L0SceneSearchAnswer answer;
        public string label;
        [Tooltip("Workbook Chinese translation of the label; empty until localized.")]
        public string labelZh;
        [Tooltip("Normalized displayed artwork coordinates, (0,0) = bottom-left, (1,1) = top-right.")]
        public Vector2 center;
        [Tooltip("Normalized source artwork width/height of the target bounds around center. Zero = legacy, neutral lens framing.")]
        public Vector2 boundsSize;
    }

    [Serializable]
    public class L0SceneSearchSettings : L0PopupModuleSettings
    {
        public L0SceneSearchScene scene;
        public L0SceneSearchAnswer correctAnswer;



        [Header("Opening glow")]
        public bool openingGlowEnabled = true;
        public Color openingGlowColor = new Color(1f, 0.96f, 0.82f, 1f);
        [Range(0f, 1f)] public float openingGlowIntensity = 0.30f;
        [Min(0.1f)] public float openingGlowDuration = 1.15f;

        public override L0PopupModuleSettings Clone() => (L0SceneSearchSettings)MemberwiseClone();
    }
}
