using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace L0Demo.V14
{
    [ExecuteAlways]
    public class L0SpriteSequencePlayer : MonoBehaviour
    {
        public Image targetImage;
        public Sprite sourceSprite;
        public bool useSpriteSheetAnimation;
        public bool playOnAwake = true;
        [Min(1)] public int columns = 2;
        [Min(1)] public int rows = 2;
        [Min(0.5f)] public float fps = 4f;
        public Sprite[] customFrames = Array.Empty<Sprite>();
        public bool reverseFrames;

        private readonly List<Sprite> _ownedSprites = new List<Sprite>();
        private Sprite[] _runtimeFrames = Array.Empty<Sprite>();
        private Sprite _cachedSource;
        private int _cachedCols;
        private int _cachedRows;
        private int _frameIndex;
        private float _elapsed;
        private bool _isPlaying;
        private bool _playOnce;

        private void OnEnable()
        {
            _isPlaying = playOnAwake;
            RefreshVisual();
        }

        private void OnValidate()
        {
            columns = Mathf.Max(1, columns);
            rows = Mathf.Max(1, rows);
            fps = Mathf.Max(0.5f, fps);
            RefreshVisual();
        }

        private void OnDestroy()
        {
            ReleaseOwnedSprites();
        }

        private static void ApplyArtworkFeather(Image image)
        {
            if (image == null) return;
            if (image.material != null && image.material.name != "Sprites-Default" && image.material != Graphic.defaultGraphicMaterial) return;
            L0UIFeatherEffect.Apply(image);
        }

        public void ApplyConfig(Sprite sprite, bool useSequence, int cols, int rowCount, float frameRate, Sprite[] frames, bool autoPlay = true)
        {
            sourceSprite = sprite;
            useSpriteSheetAnimation = useSequence;
            columns = Mathf.Max(1, cols);
            rows = Mathf.Max(1, rowCount);
            fps = Mathf.Max(0.5f, frameRate);
            customFrames = frames ?? Array.Empty<Sprite>();
            playOnAwake = autoPlay;
            _isPlaying = autoPlay;
            _playOnce = false;
            RefreshVisual();
        }

        public void StartLoop()
        {
            if (!useSpriteSheetAnimation) return;
            if (targetImage == null) targetImage = GetComponent<Image>();
            if (targetImage == null) return;
            if (!HasValidCustomFrames() && (_runtimeFrames == null || _runtimeFrames.Length == 0)) RefreshVisual();
            _playOnce = false;
            _isPlaying = true;
        }

        public void PlayOnce()
        {
            if (!useSpriteSheetAnimation) return;
            if (targetImage == null) targetImage = GetComponent<Image>();
            if (targetImage == null) return;
            if (!HasValidCustomFrames()) EnsureSlicedFrames();
            int startCount = HasValidCustomFrames() ? customFrames.Length : _runtimeFrames.Length;
            _frameIndex = reverseFrames ? Mathf.Max(0, startCount - 1) : 0;
            _elapsed = 0f;
            _playOnce = true;
            _isPlaying = true;
        }

        public void StopAtFirstFrame()
        {
            _isPlaying = false;
            _playOnce = false;
            RefreshVisual();
        }

        public void RefreshVisual()
        {
            if (targetImage == null) targetImage = GetComponent<Image>();
            if (targetImage == null) return;

            targetImage.preserveAspect = true;
            _frameIndex = 0;
            _elapsed = 0f;

            if (!useSpriteSheetAnimation)
            {
                targetImage.sprite = sourceSprite;
                ApplyArtworkFeather(targetImage);
                targetImage.enabled = sourceSprite != null;
                return;
            }

            if (HasValidCustomFrames())
            {
                targetImage.sprite = reverseFrames ? LastValidCustomFrame() : FirstValidCustomFrame();
                ApplyArtworkFeather(targetImage);
                targetImage.enabled = targetImage.sprite != null;
                if (reverseFrames)
                {
                    for (int i = customFrames.Length - 1; i >= 0; i--)
                        if (customFrames[i] != null) { _frameIndex = i; break; }
                }
                return;
            }

            EnsureSlicedFrames();
            if (_runtimeFrames.Length > 0)
            {
                targetImage.sprite = reverseFrames ? _runtimeFrames[_runtimeFrames.Length - 1] : _runtimeFrames[0];
                ApplyArtworkFeather(targetImage);
                targetImage.enabled = true;
                if (reverseFrames) _frameIndex = _runtimeFrames.Length - 1;
            }
            else
            {
                targetImage.sprite = sourceSprite;
                ApplyArtworkFeather(targetImage);
                targetImage.enabled = sourceSprite != null;
            }
        }

        public void SetNormalizedProgress(float progress)
        {
            if (reverseFrames) progress = 1f - progress;
            _isPlaying = false;
            _playOnce = false;
            if (targetImage == null) targetImage = GetComponent<Image>();
            if (targetImage == null) return;

            Sprite next = null;
            if (HasValidCustomFrames())
            {
                next = FrameAtNormalizedIndex(customFrames, progress);
            }
            else if (useSpriteSheetAnimation)
            {
                EnsureSlicedFrames();
                next = FrameAtNormalizedIndex(_runtimeFrames, progress);
                if (next == null) next = sourceSprite;
            }
            else
            {
                next = sourceSprite;
            }

            targetImage.sprite = next;
            ApplyArtworkFeather(targetImage);
            targetImage.preserveAspect = true;
            targetImage.enabled = next != null;
        }

        public int GetFrameCount()
        {
            if (HasValidCustomFrames()) return customFrames.Length;
            if (useSpriteSheetAnimation && sourceSprite != null)
                return Mathf.Max(1, columns) * Mathf.Max(1, rows);
            return sourceSprite != null ? 1 : 0;
        }

        public void SetFrameIndex(int frameIndex)
        {
            _isPlaying = false;
            _playOnce = false;
            if (targetImage == null) targetImage = GetComponent<Image>();
            if (targetImage == null) return;

            int count = GetFrameCount();
            if (count <= 0)
            {
                targetImage.sprite = null;
                ApplyArtworkFeather(targetImage);
                targetImage.enabled = false;
                return;
            }

            frameIndex = Mathf.Clamp(frameIndex, 0, count - 1);
            if (reverseFrames) frameIndex = count - 1 - frameIndex;
            Sprite next = null;
            if (HasValidCustomFrames())
            {
                next = FrameAtIndex(customFrames, frameIndex);
            }
            else if (useSpriteSheetAnimation && sourceSprite != null)
            {
                EnsureSlicedFrames();
                next = FrameAtIndex(_runtimeFrames, frameIndex);
                if (next == null) next = sourceSprite;
            }
            else
            {
                next = sourceSprite;
            }

            targetImage.sprite = next;
            ApplyArtworkFeather(targetImage);
            targetImage.preserveAspect = true;
            targetImage.enabled = next != null;
        }

        public Vector2 GetReferenceFrameSize()
        {
            if (customFrames != null)
            {
                for (int i = 0; i < customFrames.Length; i++)
                    if (customFrames[i] != null) return customFrames[i].rect.size;
            }

            if (sourceSprite == null) return Vector2.zero;
            if (useSpriteSheetAnimation)
            {
                int safeColumns = Mathf.Max(1, columns);
                int safeRows = Mathf.Max(1, rows);
                return new Vector2(sourceSprite.rect.width / safeColumns, sourceSprite.rect.height / safeRows);
            }
            return sourceSprite.rect.size;
        }

        private static Sprite FrameAtIndex(Sprite[] frames, int index)
        {
            if (frames == null || frames.Length == 0) return null;
            index = Mathf.Clamp(index, 0, frames.Length - 1);
            if (frames[index] != null) return frames[index];
            for (int offset = 1; offset < frames.Length; offset++)
            {
                int forward = index + offset;
                if (forward < frames.Length && frames[forward] != null) return frames[forward];
                int backward = index - offset;
                if (backward >= 0 && frames[backward] != null) return frames[backward];
            }
            return null;
        }

        private static Sprite FrameAtNormalizedIndex(Sprite[] frames, float progress)
        {
            if (frames == null || frames.Length == 0) return null;
            float t = Mathf.Clamp01(progress);
            int index = Mathf.Clamp(Mathf.RoundToInt(t * (frames.Length - 1)), 0, frames.Length - 1);
            if (frames[index] != null) return frames[index];
            for (int offset = 1; offset < frames.Length; offset++)
            {
                int forward = index + offset;
                if (forward < frames.Length && frames[forward] != null) return frames[forward];
                int backward = index - offset;
                if (backward >= 0 && frames[backward] != null) return frames[backward];
            }
            return null;
        }

        private void Update()
        {
            if (!Application.isPlaying || !_isPlaying || !useSpriteSheetAnimation || targetImage == null) return;

            Sprite[] frames = HasValidCustomFrames() ? customFrames : _runtimeFrames;
            if (frames == null || frames.Length <= 1) return;

            _elapsed += Time.unscaledDeltaTime;
            float interval = 1f / Mathf.Max(0.5f, fps);
            if (_elapsed < interval) return;

            int steps = Mathf.FloorToInt(_elapsed / interval);
            _elapsed -= steps * interval;

            if (_playOnce)
            {
                int advanced = reverseFrames ? _frameIndex - steps : _frameIndex + steps;
                if (reverseFrames ? advanced < 0 : advanced >= frames.Length)
                {
                    _isPlaying = false;
                    _playOnce = false;
                    RefreshVisual();
                    return;
                }
                _frameIndex = advanced;
            }
            else
            {
                _frameIndex = reverseFrames
                    ? ((_frameIndex - steps) % frames.Length + frames.Length) % frames.Length
                    : (_frameIndex + steps) % frames.Length;
            }

            Sprite next = frames[_frameIndex];
            if (next != null)
            {
                targetImage.sprite = next;
                ApplyArtworkFeather(targetImage);
                targetImage.enabled = true;
            }
        }

        private bool HasValidCustomFrames()
        {
            if (customFrames == null || customFrames.Length == 0) return false;
            for (int i = 0; i < customFrames.Length; i++)
                if (customFrames[i] != null) return true;
            return false;
        }

        private Sprite FirstValidCustomFrame()
        {
            if (customFrames == null) return null;
            for (int i = 0; i < customFrames.Length; i++)
                if (customFrames[i] != null) return customFrames[i];
            return null;
        }

        private Sprite LastValidCustomFrame()
        {
            if (customFrames == null) return null;
            for (int i = customFrames.Length - 1; i >= 0; i--)
                if (customFrames[i] != null) return customFrames[i];
            return null;
        }

        private void EnsureSlicedFrames()
        {
            if (sourceSprite == null || sourceSprite.texture == null)
            {
                ReleaseOwnedSprites();
                _runtimeFrames = Array.Empty<Sprite>();
                _cachedSource = null;
                return;
            }

            if (_cachedSource == sourceSprite && _cachedCols == columns && _cachedRows == rows && _runtimeFrames.Length == columns * rows)
                return;

            ReleaseOwnedSprites();
            _cachedSource = sourceSprite;
            _cachedCols = columns;
            _cachedRows = rows;

            Texture2D tex = sourceSprite.texture;
            Rect srcRect = sourceSprite.rect;
            float cellW = srcRect.width / columns;
            float cellH = srcRect.height / rows;
            float ppu = sourceSprite.pixelsPerUnit > 0f ? sourceSprite.pixelsPerUnit : 100f;

            var list = new List<Sprite>(columns * rows);
            for (int r = 0; r < rows; r++)
            {
                float y = srcRect.y + (rows - 1 - r) * cellH;
                for (int c = 0; c < columns; c++)
                {
                    float x = srcRect.x + c * cellW;
                    var frame = Sprite.Create(tex, new Rect(x, y, cellW, cellH), new Vector2(0.5f, 0.5f), ppu);
                    frame.name = $"{sourceSprite.name}_f{r * columns + c}";
                    frame.hideFlags = HideFlags.DontSave;
                    _ownedSprites.Add(frame);
                    list.Add(frame);
                }
            }
            _runtimeFrames = list.ToArray();
        }

        private void ReleaseOwnedSprites()
        {
            for (int i = 0; i < _ownedSprites.Count; i++)
            {
                if (_ownedSprites[i] == null) continue;
                if (Application.isPlaying) Destroy(_ownedSprites[i]);
                else DestroyImmediate(_ownedSprites[i]);
            }
            _ownedSprites.Clear();
        }
    }
}
