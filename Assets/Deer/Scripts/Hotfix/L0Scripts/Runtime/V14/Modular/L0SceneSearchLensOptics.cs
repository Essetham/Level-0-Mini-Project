using UnityEngine;

namespace L0Demo.V14
{
    public static class L0SceneSearchLensOptics
    {
        public const float RadialStrength = 0.35f;
        public const float MinimumCoverage = 0.8f;
        public const float MinimumLensFill = 0.5f;

        public static float GetSamplingHalfHeight(Vector2 targetSize, float lensRadius)
        {
            float neutral = Mathf.Max(0.01f, lensRadius) / (1f + RadialStrength);
            if (!ValidTargetSize(targetSize)) return neutral;

            float diagonal = targetSize.magnitude * 0.5f;
            float maxHalfHeight = diagonal / (1f + RadialStrength);
            if (GetCoverage(targetSize, neutral) < MinimumCoverage)
            {
                float lo = neutral;
                float hi = maxHalfHeight;
                for (int i = 0; i < 18; i++)
                {
                    float mid = (lo + hi) * 0.5f;
                    if (GetCoverage(targetSize, mid) < MinimumCoverage) lo = mid;
                    else hi = mid;
                }
                return hi;
            }

            if (GetLensFill(targetSize, neutral) >= MinimumLensFill) return neutral;

            // Tighten the view until the warped subject fills half the lens, unless
            // tightening any further would crop more than 20% of the subject.
            float lower = 0f;
            float upper = neutral;
            for (int i = 0; i < 18; i++)
            {
                float mid = (lower + upper) * 0.5f;
                if (GetCoverage(targetSize, mid) < MinimumCoverage) lower = mid;
                else upper = mid;
            }
            if (GetLensFill(targetSize, upper) < MinimumLensFill) return upper;

            lower = upper;
            upper = neutral;
            for (int i = 0; i < 16; i++)
            {
                float mid = (lower + upper) * 0.5f;
                if (GetLensFill(targetSize, mid) >= MinimumLensFill) lower = mid;
                else upper = mid;
            }
            return lower;
        }

        public static float GetCoverage(Vector2 targetSize, float samplingHalfHeight)
        {
            if (!ValidTargetSize(targetSize) || samplingHalfHeight <= 0f) return 0f;
            float a = targetSize.x * 0.5f;
            float b = targetSize.y * 0.5f;
            float r = samplingHalfHeight * (1f + RadialStrength);
            float xEnd = Mathf.Min(a, r);
            float xFull = Mathf.Min(xEnd, Mathf.Sqrt(Mathf.Max(0f, r * r - b * b)));
            float visibleQuadrant = b * xFull + CircleIntegral(r, xEnd) - CircleIntegral(r, xFull);
            return Mathf.Clamp01(visibleQuadrant / (a * b));
        }

        public static float GetLensFill(Vector2 targetSize, float samplingHalfHeight)
        {
            if (!ValidTargetSize(targetSize) || samplingHalfHeight <= 0f) return 0f;
            const int steps = 48;
            float sum = 0f;
            for (int i = 0; i < steps; i++)
            {
                float angle = (i + 0.5f) * (Mathf.PI * 0.5f / steps);
                float radius = Mathf.Min(targetSize.x * 0.5f / Mathf.Cos(angle), targetSize.y * 0.5f / Mathf.Sin(angle));
                float source = radius / samplingHalfHeight;
                float projected = 1f;
                if (source < 1f + RadialStrength)
                {
                    // Invert the shader's monotonic radial map along this ray.
                    projected = Mathf.Min(source, 1f);
                    for (int j = 0; j < 4; j++)
                    {
                        float r2 = projected * projected;
                        projected -= (projected * (1f + RadialStrength * r2) - source) / (1f + 3f * RadialStrength * r2);
                    }
                }
                sum += projected * projected;
            }
            return Mathf.Clamp01(sum / steps);
        }

        private static bool ValidTargetSize(Vector2 targetSize)
        {
            return float.IsFinite(targetSize.x) && float.IsFinite(targetSize.y) && targetSize.x > 0f && targetSize.y > 0f;
        }

        private static float CircleIntegral(float r, float x)
        {
            return 0.5f * (x * Mathf.Sqrt(Mathf.Max(0f, r * r - x * x)) + r * r * Mathf.Asin(Mathf.Clamp01(x / r)));
        }
    }
}
