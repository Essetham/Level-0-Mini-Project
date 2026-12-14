using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    /// <summary>
    /// BaseMeshEffect that writes normalized artwork-local coordinates into UV1 of the
    /// generated uGUI mesh so the L0UIFeather shader can fade alpha over the outermost
    /// screen pixels of the quad edges without touching sprites, sizing or layout.
    /// Attach only to artwork graphics (never text/buttons/chrome). Runtime-only:
    /// never mutates materials or components in edit mode/prefab import.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    [ExecuteAlways]
    public class L0UIFeatherEffect : BaseMeshEffect
    {
        private static Material _sharedFeatherMat;

        private static Material SharedMaterial
        {
            get
            {
                if (_sharedFeatherMat == null)
                {
                    Shader shader = Resources.Load<Shader>("L0UI/L0UIFeather");
                    if (shader == null) return null;
                    _sharedFeatherMat = new Material(shader) { name = "L0UIFeather (shared)", hideFlags = HideFlags.HideAndDontSave };
                }
                return _sharedFeatherMat;
            }
        }

        /// <summary>Runtime-only: assign the shared feather material to an artwork graphic
        /// (preserving any custom non-default material) and add the UV1 writer.
        /// No-op outside Play Mode so editor import/OnValidate never serializes runtime state.</summary>
        public static void Apply(Graphic graphic)
        {
            if (graphic == null || !Application.isPlaying) return;
            if (HasCustomMaterial(graphic)) return;
            Material mat = SharedMaterial;
            if (mat == null) return;
            if (graphic.GetComponent<L0UIFeatherEffect>() == null)
                graphic.gameObject.AddComponent<L0UIFeatherEffect>();
            if (graphic.material != mat)
                graphic.material = mat;
        }

        private static bool HasCustomMaterial(Graphic graphic)
        {
            Material m = graphic.material;
            if (m == null) return false;
            if (m == Graphic.defaultGraphicMaterial) return false;
            return m.name != "Sprites-Default" && m.name != "UI/Default";
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            EnsureTexCoord1Channel();
        }

        protected override void OnCanvasHierarchyChanged()
        {
            base.OnCanvasHierarchyChanged();
            EnsureTexCoord1Channel();
        }

        private void EnsureTexCoord1Channel()
        {
            Graphic graphic = GetComponent<Graphic>();
            Canvas canvas = graphic != null ? graphic.canvas : null;
            if (canvas != null && (canvas.additionalShaderChannels & AdditionalCanvasShaderChannels.TexCoord1) == 0)
                canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;

            // normalized coords across the generated mesh bounds: the feather shader treats
            // 0..1 as artwork-local so the fade hugs the quad edges even for atlased frames
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            UIVertex v = UIVertex.simpleVert;
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                minX = Mathf.Min(minX, v.position.x); maxX = Mathf.Max(maxX, v.position.x);
                minY = Mathf.Min(minY, v.position.y); maxY = Mathf.Max(maxY, v.position.y);
            }
            float w = Mathf.Max(0.001f, maxX - minX);
            float h = Mathf.Max(0.001f, maxY - minY);
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                v.uv1 = new Vector2((v.position.x - minX) / w, (v.position.y - minY) / h);
                vh.SetUIVertex(v, i);
            }
        }
    }
}
