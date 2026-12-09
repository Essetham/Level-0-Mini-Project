using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo
{
    public class L0PouchStarField : MonoBehaviour
    {
        private class Star
        {
            public RectTransform rt;
            public Vector2 pos;
            public Vector2 vel;
            public float angle;
            public float spin;
        }

        private readonly List<Star> _stars = new List<Star>();
        private float _w = 381.8f;
        private float _h = 293.3f;
        private float _size = 86f;

        public void Init(RectTransform area, int count)
        {
            _w = 381.8f;
            _h = 293.3f;
            for (int i = area.childCount - 1; i >= 0; i--) Destroy(area.GetChild(i).gameObject);
            _stars.Clear();
            int visualCount = VisualCount(count);
            int columns = Mathf.Min(visualCount, 4);
            for (int i = 0; i < visualCount; i++)
            {
                var img = L0UI.LImg(area, "Star" + i, 0f, 0f, _size, _size, Color.white, "ui.star", false, true);
                var star = new Star
                {
                    rt = img.rectTransform,
                    pos = new Vector2((_w - columns * _size) * 0.5f + (i % columns) * _size, _h - _size - (i / columns) * _size),
                    vel = Vector2.zero,
                    angle = Random.Range(-18f, 18f)
                };
                _stars.Add(star);
                Apply(star);
            }
        }

        public static int VisualCount(int totalStars) => Mathf.Clamp(totalStars, 0, 12);

        public static void AdvanceVertical(ref float position, ref float velocity, float dt, float height, float size)
        {
            velocity += 900f * dt;
            velocity *= 0.995f;
            position += velocity * dt;
            if (position > height - size)
            {
                position = height - size;
                if (velocity > 0f) velocity = -velocity * 0.35f;
            }
            if (position < 0f)
            {
                position = 0f;
                if (velocity < 0f) velocity = -velocity * 0.35f;
            }
        }

        public void Shake(float power)
        {
            foreach (var s in _stars)
            {
                s.vel += new Vector2(Random.Range(-260f, 260f), Random.Range(-360f, -160f)) * power;
                s.spin += Random.Range(-90f, 90f);
            }
            L0Fx.GoldBurst((RectTransform)transform, Vector2.zero, 6);
        }

        private void Update()
        {
            float dt = Mathf.Min(0.033f, Time.unscaledDeltaTime);
            foreach (var s in _stars)
            {
                AdvanceVertical(ref s.pos.y, ref s.vel.y, dt, _h, _size);
                s.vel.x *= 0.995f;
                s.pos.x += s.vel.x * dt;
                if (s.pos.y >= _h - _size) s.vel.x *= 0.7f;
                if (s.pos.x < 0f) { s.pos.x = 0f; s.vel.x = -s.vel.x * 0.5f; }
                if (s.pos.x > _w - _size) { s.pos.x = _w - _size; s.vel.x = -s.vel.x * 0.5f; }
                s.angle += s.spin * dt;
                s.spin *= 0.98f;
            }

            for (int i = 0; i < _stars.Count; i++)
            {
                for (int j = i + 1; j < _stars.Count; j++)
                {
                    var a = _stars[i];
                    var b = _stars[j];
                    var d = b.pos - a.pos;
                    float dist = d.magnitude;
                    float min = _size * 0.92f;
                    if (dist > 0.001f && dist < min)
                    {
                        var push = d.normalized * ((min - dist) * 0.5f);
                        a.pos -= push;
                        b.pos += push;
                        var va = a.vel;
                        a.vel = b.vel * 0.6f;
                        b.vel = va * 0.6f;
                    }
                }
            }
            foreach (var s in _stars)
            {
                s.pos.x = Mathf.Clamp(s.pos.x, 0f, _w - _size);
                s.pos.y = Mathf.Clamp(s.pos.y, 0f, _h - _size);
                Apply(s);
            }
        }

        private void Apply(Star s)
        {
            s.rt.anchoredPosition = new Vector2(s.pos.x * L0UI.Scale, -s.pos.y * L0UI.Scale);
            s.rt.localRotation = Quaternion.Euler(0f, 0f, s.angle);
        }
    }
}
