using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class L0MagicLightGraphic : MaskableGraphic
    {
        public enum Kind { FocusShade, FocusBeam, DemoBeam }
        private Kind _kind;
        private float _x = 520f;

        public void Set(Kind kind, float x)
        {
            if (_kind == kind && Mathf.Abs(_x - x) < .01f) return;
            _kind = kind;
            _x = x;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_kind == Kind.FocusShade)
            {
                var dark0 = L0Colors.Hex("#271439");
                var dark1 = L0Colors.Hex("#251438");
                var dark2 = L0Colors.Hex("#211331");
                dark0.a = 0f;
                dark1.a = .4f;
                dark2.a = .88f;
                Radial(mesh, _x, 259f, 505f, 505f,
                    new[] { 0f, .27f, .59f, 1f, 3f },
                    new[] { dark0, dark0, dark1, dark2, dark2 });
                return;
            }

            bool demo = _kind == Kind.DemoBeam;
            float top = demo ? 13f : 16f;
            float center = demo ? _x + (550f - _x) * .17f : 550f;
            float topWidth = demo ? 27f : 19f;
            float bottomWidth = demo ? 139f : 120f;
            float bottom = demo ? 381f : 376f;
            float curve = demo ? 78f : 76f;
            const int columns = 32;
            const int rows = 12;
            var first = L0Colors.Hex(demo ? "#fff2ca" : "#fff1ca");
            var middle = L0Colors.Hex("#ffdfae");
            var last = L0Colors.Hex(demo ? "#ffe1a3" : "#fff8dc");
            first.a = demo ? .62f : .38f;
            middle.a = .37f;
            last.a = demo ? .22f : .1f;
            int start = mesh.currentVertCount;
            for (int row = 0; row <= rows; row++)
            {
                float v = row / (float)rows;
                for (int column = 0; column <= columns; column++)
                {
                    float u = column / (float)columns;
                    float topX = Mathf.Lerp(center - topWidth, center + topWidth, u);
                    float bottomX = Mathf.Lerp(_x - bottomWidth, _x + bottomWidth, u);
                    float bottomY = bottom + curve * u * (1f - u);
                    float x = Mathf.Lerp(topX, bottomX, v);
                    float y = Mathf.Lerp(top, bottomY, v);
                    float fraction = Mathf.Clamp01((y - top) / (bottom + curve * .25f - top));
                    Color tint = demo && fraction <= .58f
                        ? Color.Lerp(first, middle, fraction / .58f)
                        : Color.Lerp(demo ? middle : first, last, demo ? (fraction - .58f) / .42f : fraction);
                    AddVertex(mesh, x, y, tint);
                }
            }
            for (int row = 0; row < rows; row++)
                for (int column = 0; column < columns; column++)
                {
                    int a = start + row * (columns + 1) + column;
                    int b = a + columns + 1;
                    mesh.AddTriangle(a, b, a + 1);
                    mesh.AddTriangle(a + 1, b, b + 1);
                }
            if (demo)
            {
                var c0 = L0Colors.Hex("#fff2bd"); c0.a = .56f;
                var c1 = L0Colors.Hex("#ffdc99"); c1.a = .23f;
                var c2 = c1; c2.a = 0f;
                Radial(mesh, _x, 385f, 143f, 40f, new[] { 0f, .72f, 1f }, new[] { c0, c1, c2 });
            }
            else
            {
                var c = L0Colors.Hex("#fff0c9"); c.a = .23f;
                Radial(mesh, _x, 381f, 111f, 30f, new[] { 0f, 1f }, new[] { c, c });
            }
        }

        private void Radial(VertexHelper mesh, float x, float y, float rx, float ry, float[] offsets, Color[] colors)
        {
            const int segments = 96;
            int start = mesh.currentVertCount;
            for (int ring = 0; ring < offsets.Length; ring++)
                for (int i = 0; i <= segments; i++)
                {
                    float angle = i * Mathf.PI * 2f / segments;
                    AddVertex(mesh, x + Mathf.Cos(angle) * rx * offsets[ring],
                        y + Mathf.Sin(angle) * ry * offsets[ring], colors[ring]);
                }
            for (int ring = 0; ring < offsets.Length - 1; ring++)
                for (int i = 0; i < segments; i++)
                {
                    int a = start + ring * (segments + 1) + i;
                    int b = a + segments + 1;
                    mesh.AddTriangle(a, b, a + 1);
                    mesh.AddTriangle(a + 1, b, b + 1);
                }
        }

        private void AddVertex(VertexHelper mesh, float x, float y, Color tint)
        {
            tint *= color;
            mesh.AddVert(new Vector3(x * L0UI.Scale, -y * L0UI.Scale, 0f), tint, Vector2.zero);
        }
    }
}
