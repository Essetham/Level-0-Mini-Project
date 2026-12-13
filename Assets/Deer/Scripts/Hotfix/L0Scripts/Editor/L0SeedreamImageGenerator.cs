using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace L0Demo.V14.EditorTools
{
    public struct L0ImageSlotSpec
    {
        public string slotId;
        public string displayLabel;
        public Sprite currentSprite;
        public RectTransform slotRect;
        public bool useSpriteSheet;
        public int columns;
        public int rows;
        public Vector2 fallbackSize;
        public Action<Sprite> applyResult;
    }

    public sealed class L0SeedreamGenerationRequest
    {
        public bool IsDone;
        public bool Success;
        public string Error;
        public string AssetPath;
        public Sprite GeneratedSprite;
        public event Action<L0SeedreamGenerationRequest> Completed;

        internal void NotifyCompleted()
        {
            Completed?.Invoke(this);
        }
    }

    public static class L0SeedreamImageGenerator
    {
        public static List<L0ImageSlotSpec> CollectImageSlots(L0PopupModuleBase mod)
        {
            var slots = new List<L0ImageSlotSpec>();
            if (mod == null) return slots;

            if (mod is L0PopupViewImageModule viewImage)
            {
                var cfg = viewImage.config;
                slots.Add(new L0ImageSlotSpec
                {
                    slotId = "main",
                    displayLabel = "主图",
                    currentSprite = cfg != null ? cfg.sprite : null,
                    slotRect = viewImage.sequenceViewRect != null ? viewImage.sequenceViewRect : viewImage.transform as RectTransform,
                    useSpriteSheet = cfg != null && cfg.useSpriteSheetAnimation,
                    columns = cfg != null ? cfg.columns : 1,
                    rows = cfg != null ? cfg.rows : 1,
                    fallbackSize = new Vector2(viewImage.PreferredWidth, viewImage.PreferredHeight),
                    applyResult = s => { if (viewImage.config != null) viewImage.config.sprite = s; },
                });
                return slots;
            }

            if (mod is L0PopupPickImageModule pickImage)
            {
                for (int i = 0; i < 2; i++)
                {
                    int idx = i;
                    var option = i == 0 ? pickImage.config?.leftOption : pickImage.config?.rightOption;
                    RectTransform rt = null;
                    if (pickImage.sequencePlayers != null && i < pickImage.sequencePlayers.Length && pickImage.sequencePlayers[i] != null && pickImage.sequencePlayers[i].targetImage != null)
                        rt = pickImage.sequencePlayers[i].targetImage.rectTransform;
                    if (rt == null && pickImage.optionButtons != null && i < pickImage.optionButtons.Length && pickImage.optionButtons[i] != null)
                        rt = pickImage.optionButtons[i].transform as RectTransform;
                    slots.Add(new L0ImageSlotSpec
                    {
                        slotId = i == 0 ? "left" : "right",
                        displayLabel = i == 0 ? "左选项" : "右选项",
                        currentSprite = option != null ? option.sprite : null,
                        slotRect = rt,
                        useSpriteSheet = option != null && option.useSpriteSheetAnimation,
                        columns = option != null ? option.columns : 1,
                        rows = option != null ? option.rows : 1,
                        fallbackSize = new Vector2(pickImage.PreferredWidth * 0.5f, pickImage.PreferredHeight),
                        applyResult = s => SetPickImageSprite(pickImage, idx, s),
                    });
                }
                return slots;
            }

            if (mod is L0PopupDragControllerModule dragController)
            {
                for (int i = 0; i < 2; i++)
                {
                    int idx = i;
                    var option = i == 0 ? dragController.config?.leftOption : dragController.config?.rightOption;
                    RectTransform rt = null;
                    if (dragController.sequencePlayers != null && i < dragController.sequencePlayers.Length && dragController.sequencePlayers[i] != null && dragController.sequencePlayers[i].targetImage != null)
                        rt = dragController.sequencePlayers[i].targetImage.rectTransform;
                    if (rt == null && dragController.optionCards != null && i < dragController.optionCards.Length)
                        rt = dragController.optionCards[i];
                    slots.Add(new L0ImageSlotSpec
                    {
                        slotId = i == 0 ? "left" : "right",
                        displayLabel = i == 0 ? "左选项" : "右选项",
                        currentSprite = option != null ? option.sprite : null,
                        slotRect = rt,
                        useSpriteSheet = option != null && option.useSpriteSheetAnimation,
                        columns = option != null ? option.columns : 1,
                        rows = option != null ? option.rows : 1,
                        fallbackSize = new Vector2(dragController.PreferredWidth * 0.5f, dragController.PreferredHeight),
                        applyResult = s => SetDragControllerSprite(dragController, idx, s),
                    });
                }
                return slots;
            }

            if (mod is L0PopupMultiDragControllerModule multiDrag)
            {
                int count = multiDrag.config != null && multiDrag.config.options != null ? multiDrag.config.options.Length : 0;
                for (int i = 0; i < count; i++)
                {
                    int idx = i;
                    var option = multiDrag.config.options[i];
                    RectTransform rt = null;
                    if (multiDrag.sequencePlayers != null && i < multiDrag.sequencePlayers.Length && multiDrag.sequencePlayers[i] != null && multiDrag.sequencePlayers[i].targetImage != null)
                        rt = multiDrag.sequencePlayers[i].targetImage.rectTransform;
                    if (rt == null && multiDrag.optionCards != null && i < multiDrag.optionCards.Length)
                        rt = multiDrag.optionCards[i];
                    slots.Add(new L0ImageSlotSpec
                    {
                        slotId = "opt_" + i,
                        displayLabel = $"拖拽项 {i}",
                        currentSprite = option != null ? option.sprite : null,
                        slotRect = rt,
                        useSpriteSheet = option != null && option.useSpriteSheetAnimation,
                        columns = option != null ? option.columns : 1,
                        rows = option != null ? option.rows : 1,
                        fallbackSize = new Vector2(multiDrag.PreferredWidth * 0.5f, multiDrag.PreferredHeight),
                        applyResult = s => SetMultiDragSprite(multiDrag, idx, s),
                    });
                }
                return slots;
            }

            if (mod is L0PopupPairingModule pairing)
            {
                var cfg = pairing.config;
                int count = cfg != null && cfg.sprites != null ? cfg.sprites.Length : 0;
                for (int i = 0; i < count; i++)
                {
                    int idx = i;
                    RectTransform rt = null;
                    if (pairing.leftImages != null && i < pairing.leftImages.Length && pairing.leftImages[i] != null)
                        rt = pairing.leftImages[i].rectTransform;
                    if (rt == null && pairing.leftButtons != null && i < pairing.leftButtons.Length && pairing.leftButtons[i] != null)
                        rt = pairing.leftButtons[i].transform as RectTransform;
                    string word = cfg != null && cfg.words != null && i < cfg.words.Length ? cfg.words[i] : null;
                    string label = string.IsNullOrEmpty(word) ? $"配对 {i}" : $"配对 {i} ({word})";
                    slots.Add(new L0ImageSlotSpec
                    {
                        slotId = "pair_" + i,
                        displayLabel = label,
                        currentSprite = cfg.sprites[i],
                        slotRect = rt,
                        useSpriteSheet = cfg.useSpriteSheetAnimation,
                        columns = cfg.columns,
                        rows = cfg.rows,
                        fallbackSize = new Vector2(96f, 96f),
                        applyResult = s => SetPairingSprite(pairing, idx, s),
                    });
                }
                return slots;
            }

            if (mod is L0PopupSliderAnimModule sliderAnim)
            {
                var cfg = sliderAnim.config;
                slots.Add(new L0ImageSlotSpec
                {
                    slotId = "main",
                    displayLabel = "主图",
                    currentSprite = cfg != null ? cfg.sprite : null,
                    slotRect = sliderAnim.sequenceViewRect != null ? sliderAnim.sequenceViewRect : sliderAnim.transform as RectTransform,
                    useSpriteSheet = cfg != null && cfg.useSpriteSheetAnimation,
                    columns = cfg != null ? cfg.columns : 1,
                    rows = cfg != null ? cfg.rows : 1,
                    fallbackSize = new Vector2(sliderAnim.PreferredWidth, sliderAnim.PreferredHeight),
                    applyResult = s => { if (sliderAnim.config != null) sliderAnim.config.sprite = s; },
                });
            }

            return slots;
        }

        private static void SetPickImageSprite(L0PopupPickImageModule mod, int idx, Sprite sprite)
        {
            if (mod == null || mod.config == null) return;
            if (idx == 0 && mod.config.leftOption != null) mod.config.leftOption.sprite = sprite;
            if (idx == 1 && mod.config.rightOption != null) mod.config.rightOption.sprite = sprite;
        }

        private static void SetDragControllerSprite(L0PopupDragControllerModule mod, int idx, Sprite sprite)
        {
            if (mod == null || mod.config == null) return;
            if (idx == 0 && mod.config.leftOption != null) mod.config.leftOption.sprite = sprite;
            if (idx == 1 && mod.config.rightOption != null) mod.config.rightOption.sprite = sprite;
        }

        private static void SetMultiDragSprite(L0PopupMultiDragControllerModule mod, int idx, Sprite sprite)
        {
            if (mod == null || mod.config == null || mod.config.options == null || idx < 0 || idx >= mod.config.options.Length) return;
            if (mod.config.options[idx] != null) mod.config.options[idx].sprite = sprite;
        }

        private static void SetPairingSprite(L0PopupPairingModule mod, int idx, Sprite sprite)
        {
            if (mod == null || mod.config == null || mod.config.sprites == null || idx >= mod.config.sprites.Length) return;
            mod.config.sprites[idx] = sprite;
        }

        public static string BuildPrompt(L0ImageGenConfig cfg, L0ImageSlotSpec slot, string userPrompt, bool hasReferenceImage)
        {
            var parts = new List<string>();
            if (cfg != null && !string.IsNullOrWhiteSpace(cfg.defaultPrompt)) parts.Add(cfg.defaultPrompt.Trim());
            if (!string.IsNullOrWhiteSpace(userPrompt)) parts.Add(userPrompt.Trim());

            Vector2 size = slot.slotRect != null ? slot.slotRect.rect.size : Vector2.zero;
            if (size.x <= 0.01f || size.y <= 0.01f) size = slot.fallbackSize;
            if (size.x <= 0.01f) size.x = 100f;
            if (size.y <= 0.01f) size.y = 100f;
            float ratio = size.x / Mathf.Max(1f, size.y);
            string shapeHint = ratio > 1.15f ? "横向长方形" : (ratio < 0.87f ? "竖向长方形" : "接近1:1方形");

            var spec = new StringBuilder();
            spec.Append("选项格尺寸：").Append(size.x.ToString("0")).Append('×').Append(size.y.ToString("0")).Append('\n');
            spec.Append("宽高比：约 ").Append(ratio.ToString("0.##")).Append(":1（").Append(shapeHint).Append("）\n");
            int columns = Mathf.Max(1, slot.columns);
            int rows = Mathf.Max(1, slot.rows);
            if (slot.useSpriteSheet && columns * rows > 1)
            {
                spec.Append("序列帧布局：").Append(columns).Append('列').Append('×').Append(rows).Append("行，共").Append(columns * rows)
                    .Append("帧动作序列图；每帧均等对齐网格、按从左到右从上到下顺序连贯变化，每帧主体完整居中不越界、无网格分割线");
            }
            else
            {
                spec.Append("单张静态图（1帧），主体完整居中、四周留有适度透明边距");
            }
            if (hasReferenceImage)
                spec.Append("\n以所附参考图为基础进行绘制，保持画风、主体比例与视觉一致性");
            parts.Add(spec.ToString());
            return string.Join("\n", parts);
        }

        public static bool TryEncodeSpriteToDataUri(Sprite sprite, out string dataUri)
        {
            dataUri = null;
            if (sprite == null || sprite.texture == null) return false;
            try
            {
                var texture = sprite.texture;
                Rect rect = sprite.textureRect;
                bool fullTexture = Mathf.Approximately(rect.x, 0f) && Mathf.Approximately(rect.y, 0f) &&
                    Mathf.Approximately(rect.width, texture.width) && Mathf.Approximately(rect.height, texture.height);
                string assetPath = AssetDatabase.GetAssetPath(texture);
                string ext = Path.GetExtension(assetPath)?.ToLowerInvariant();
                if (fullTexture && !string.IsNullOrEmpty(assetPath) && File.Exists(assetPath) &&
                    (ext == ".png" || ext == ".jpg" || ext == ".jpeg" || ext == ".webp"))
                {
                    string mime = ext == ".jpg" || ext == ".jpeg" ? "jpeg" : (ext == ".webp" ? "webp" : "png");
                    dataUri = "data:image/" + mime + ";base64," + Convert.ToBase64String(File.ReadAllBytes(assetPath));
                    return true;
                }

                int width = Mathf.Max(1, Mathf.RoundToInt(rect.width));
                int height = Mathf.Max(1, Mathf.RoundToInt(rect.height));
                var rt = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var previous = RenderTexture.active;
                Texture2D readable = null;
                try
                {
                    Graphics.Blit(texture, rt);
                    RenderTexture.active = rt;
                    readable = new Texture2D(width, height, TextureFormat.RGBA32, false);
                    readable.ReadPixels(new Rect(rect.x, rect.y, width, height), 0, 0, false);
                    readable.Apply(false, false);
                    dataUri = "data:image/png;base64," + Convert.ToBase64String(readable.EncodeToPNG());
                    return true;
                }
                finally
                {
                    RenderTexture.active = previous;
                    RenderTexture.ReleaseTemporary(rt);
                    if (readable != null) UnityEngine.Object.DestroyImmediate(readable);
                }
            }
            catch
            {
                dataUri = null;
                return false;
            }
        }

        public static L0SeedreamGenerationRequest GenerateAsync(L0ImageGenConfig cfg, string moduleName, L0ImageSlotSpec slot, string userPrompt, bool useReferenceImage, Action<L0SeedreamGenerationRequest> onCompleted = null)
        {
            var result = new L0SeedreamGenerationRequest();
            if (onCompleted != null) result.Completed += onCompleted;
            if (cfg == null)
            {
                FinishWithError(result, "Image generation config is missing.");
                return result;
            }
            string apiKey = cfg.ResolveApiKey();
            if (string.IsNullOrEmpty(apiKey))
            {
                FinishWithError(result, "Missing Volcengine Ark API key. Set it in L0ImageGenConfig or ARK_API_KEY.");
                return result;
            }

            string referenceDataUri = null;
            bool hasReferenceImage = useReferenceImage && slot.currentSprite != null;
            if (hasReferenceImage)
            {
                if (!TryEncodeSpriteToDataUri(slot.currentSprite, out referenceDataUri))
                {
                    FinishWithError(result, "Failed to encode the current sprite as a reference image.");
                    return result;
                }
            }

            string prompt = BuildPrompt(cfg, slot, userPrompt, hasReferenceImage);
            string payload = BuildPayload(cfg, prompt, referenceDataUri);
            byte[] body = Encoding.UTF8.GetBytes(payload);
            var request = new UnityWebRequest(cfg.apiUrl, UnityWebRequest.kHttpVerbPOST);
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("Authorization", "Bearer " + apiKey);

            UnityWebRequest activeRequest = request;
            UnityWebRequestAsyncOperation activeOperation = request.SendWebRequest();
            double startTime = EditorApplication.timeSinceStartup;
            bool downloadingUrl = false;

            void Tick()
            {
                if (!activeOperation.isDone)
                {
                    if (EditorApplication.timeSinceStartup - startTime > Mathf.Max(10, cfg.timeoutSeconds))
                    {
                        activeRequest.Abort();
                        EditorApplication.update -= Tick;
                        FinishWithError(result, "Image generation timed out.");
                        activeRequest.Dispose();
                    }
                    return;
                }

                string responseText = activeRequest.downloadHandler != null ? activeRequest.downloadHandler.text : string.Empty;
                if (activeRequest.result != UnityWebRequest.Result.Success)
                {
                    EditorApplication.update -= Tick;
                    string message = activeRequest.error + " " + responseText;
                    FinishWithError(result, SanitizeError(message, apiKey));
                    activeRequest.Dispose();
                    return;
                }

                if (!downloadingUrl)
                {
                    string b64 = ExtractJsonString(responseText, "b64_json");
                    if (!string.IsNullOrEmpty(b64))
                    {
                        EditorApplication.update -= Tick;
                        CompleteFromBase64(result, cfg, moduleName, slot.slotId, b64);
                        activeRequest.Dispose();
                        return;
                    }

                    string url = ExtractJsonString(responseText, "url");
                    if (!string.IsNullOrEmpty(url))
                    {
                        downloadingUrl = true;
                        activeRequest.Dispose();
                        activeRequest = UnityWebRequest.Get(url);
                        activeOperation = activeRequest.SendWebRequest();
                        startTime = EditorApplication.timeSinceStartup;
                        return;
                    }

                    EditorApplication.update -= Tick;
                    FinishWithError(result, "Seedream response did not contain b64_json or url.");
                    activeRequest.Dispose();
                    return;
                }

                EditorApplication.update -= Tick;
                CompleteFromBytes(result, cfg, moduleName, slot.slotId, activeRequest.downloadHandler != null ? activeRequest.downloadHandler.data : null);
                activeRequest.Dispose();
            }

            EditorApplication.update += Tick;
            return result;
        }

        private static string BuildPayload(L0ImageGenConfig cfg, string prompt, string referenceDataUri)
        {
            var sb = new StringBuilder();
            sb.Append('{');
            AppendJsonField(sb, "model", cfg.model, false);
            AppendJsonField(sb, "prompt", prompt, true);
            if (!string.IsNullOrEmpty(referenceDataUri)) AppendJsonField(sb, "image", referenceDataUri, true);
            AppendJsonField(sb, "size", string.IsNullOrWhiteSpace(cfg.size) ? "2K" : cfg.size, true);
            AppendJsonField(sb, "output_format", string.IsNullOrWhiteSpace(cfg.outputFormat) ? "png" : cfg.outputFormat, true);
            AppendJsonField(sb, "background", string.IsNullOrWhiteSpace(cfg.background) ? "transparent" : cfg.background, true);
            AppendJsonField(sb, "response_format", "b64_json", true);
            if (sb[sb.Length - 1] == ',') sb.Length--;
            sb.Append(",\"watermark\":").Append(cfg.watermark ? "true" : "false");
            sb.Append('}');
            return sb.ToString();
        }

        private static void AppendJsonField(StringBuilder sb, string key, string value, bool comma)
        {
            if (comma && sb.Length > 1 && sb[sb.Length - 1] != ',') sb.Append(',');
            sb.Append('\"').Append(key).Append("\":\"").Append(EscapeJson(value ?? string.Empty)).Append("\",");
        }

        private static string EscapeJson(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            var sb = new StringBuilder(value.Length + 16);
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }

        private static string ExtractJsonString(string json, string key)
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key)) return null;
            string needle = "\"" + key + "\"";
            int keyIndex = json.IndexOf(needle, StringComparison.Ordinal);
            if (keyIndex < 0) return null;
            int colon = json.IndexOf(':', keyIndex + needle.Length);
            if (colon < 0) return null;
            int start = json.IndexOf('"', colon + 1);
            if (start < 0) return null;
            var sb = new StringBuilder();
            bool escaped = false;
            for (int i = start + 1; i < json.Length; i++)
            {
                char c = json[i];
                if (!escaped)
                {
                    if (c == '\\') { escaped = true; continue; }
                    if (c == '"') return sb.ToString();
                    sb.Append(c);
                    continue;
                }

                escaped = false;
                switch (c)
                {
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u':
                        if (i + 4 < json.Length && int.TryParse(json.Substring(i + 1, 4), System.Globalization.NumberStyles.HexNumber, null, out int code))
                        {
                            sb.Append((char)code);
                            i += 4;
                        }
                        break;
                    default: sb.Append(c); break;
                }
            }
            return null;
        }

        private static void CompleteFromBase64(L0SeedreamGenerationRequest result, L0ImageGenConfig cfg, string moduleName, string slotId, string b64)
        {
            try
            {
                CompleteFromBytes(result, cfg, moduleName, slotId, Convert.FromBase64String(b64));
            }
            catch (Exception e)
            {
                FinishWithError(result, "Failed to decode generated image: " + e.Message);
            }
        }

        private static void CompleteFromBytes(L0SeedreamGenerationRequest result, L0ImageGenConfig cfg, string moduleName, string slotId, byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0)
            {
                FinishWithError(result, "Generated image response was empty.");
                return;
            }

            try
            {
                string outputDir = string.IsNullOrWhiteSpace(cfg.outputDirectory) ? L0ImageGenConfig.DefaultOutputDir : cfg.outputDirectory.Replace('\\', '/').TrimEnd('/');
                EnsureAssetFolder(outputDir);
                string fileName = $"l0_gen_{SanitizeFileName(moduleName)}_{SanitizeFileName(slotId)}_{DateTime.Now:yyyyMMdd_HHmmss}.png";
                string assetPath = outputDir + "/" + fileName;
                string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Directory.GetCurrentDirectory();
                string systemPath = Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
                File.WriteAllBytes(systemPath, bytes);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

                if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.SaveAndReimport();
                }

                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
                if (sprite == null)
                {
                    FinishWithError(result, "Generated image saved but Sprite import failed: " + assetPath);
                    return;
                }

                result.GeneratedSprite = sprite;
                result.AssetPath = assetPath;
                result.Success = true;
                result.IsDone = true;
                result.NotifyCompleted();
                EditorApplication.QueuePlayerLoopUpdate();
            }
            catch (Exception e)
            {
                FinishWithError(result, "Failed to save generated image: " + e.Message);
            }
        }

        private static void EnsureAssetFolder(string assetFolder)
        {
            if (string.IsNullOrEmpty(assetFolder) || AssetDatabase.IsValidFolder(assetFolder)) return;
            var parts = assetFolder.Split('/');
            if (parts.Length == 0 || parts[0] != "Assets") throw new InvalidOperationException("Output directory must be inside Assets: " + assetFolder);
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }

        private static string SanitizeFileName(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "module";
            foreach (char c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_');
            return value.Replace(' ', '_');
        }

        private static string SanitizeError(string message, string apiKey)
        {
            if (string.IsNullOrEmpty(message)) return "Unknown image generation error.";
            if (!string.IsNullOrEmpty(apiKey)) message = message.Replace(apiKey, "***");
            return message.Replace("Bearer " + apiKey, "Bearer ***");
        }

        private static void FinishWithError(L0SeedreamGenerationRequest result, string error)
        {
            result.Success = false;
            result.IsDone = true;
            result.Error = error;
            result.NotifyCompleted();
            EditorApplication.QueuePlayerLoopUpdate();
        }
    }
}
