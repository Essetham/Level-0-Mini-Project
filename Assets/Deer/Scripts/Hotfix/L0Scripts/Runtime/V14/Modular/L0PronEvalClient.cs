using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace L0Demo.V14
{
    public static class L0PronEvalClient
    {
        [Serializable]
        public class L0PronEvalSlice
        {
            public string content;
            public float score;
            public int level;
        }

        [Serializable]
        public class L0PronEvalData
        {
            public int totalLevel;
            public float totalScore;
            public List<L0PronEvalSlice> slices;
        }

        [Serializable]
        public class L0PronEvalResponse
        {
            public int code;
            public string message;
            public L0PronEvalData data;
        }

        public static string ResolveAuthKey(string configuredKey)
        {
            string env = null;
            try { env = Environment.GetEnvironmentVariable("PRON_EVAL_AUTH_KEY"); }
            catch (Exception) { }
            return string.IsNullOrEmpty(env) ? configuredKey : env;
        }

        public static string BuildBearerToken(string authKey, long? unixTimestamp = null)
        {
            long ts = unixTimestamp ?? DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string timestamp = ts.ToString();
            string signature;
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(authKey ?? string.Empty)))
            {
                byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(timestamp));
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2"));
                signature = sb.ToString();
            }
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(timestamp + ":" + signature));
        }

        public static byte[] EncodeWav16BitMono(AudioClip clip, int recordedSamples)
        {
            if (clip == null) return null;
            int count = Mathf.Clamp(recordedSamples, 0, clip.samples);
            if (count <= 0) count = clip.samples;
            var samples = new float[count];
            clip.GetData(samples, 0);
            // downmix to mono if needed
            if (clip.channels > 1)
            {
                int frames = count / clip.channels;
                var mono = new float[frames];
                for (int i = 0; i < frames; i++)
                {
                    float sum = 0f;
                    for (int c = 0; c < clip.channels; c++) sum += samples[i * clip.channels + c];
                    mono[i] = sum / clip.channels;
                }
                samples = mono;
            }
            return EncodeWav16BitMono(samples, clip.frequency);
        }

        public static byte[] EncodeWav16BitMono(float[] samples, int sampleRate)
        {
            if (samples == null) samples = new float[0];
            int dataLength = samples.Length * 2;
            var bytes = new byte[44 + dataLength];
            int o = 0;
            WriteAscii(bytes, ref o, "RIFF");
            WriteInt(bytes, ref o, 36 + dataLength);
            WriteAscii(bytes, ref o, "WAVE");
            WriteAscii(bytes, ref o, "fmt ");
            WriteInt(bytes, ref o, 16);
            WriteShort(bytes, ref o, 1);
            WriteShort(bytes, ref o, 1);
            WriteInt(bytes, ref o, sampleRate);
            WriteInt(bytes, ref o, sampleRate * 2);
            WriteShort(bytes, ref o, 2);
            WriteShort(bytes, ref o, 16);
            WriteAscii(bytes, ref o, "data");
            WriteInt(bytes, ref o, dataLength);
            for (int i = 0; i < samples.Length; i++)
            {
                float v = Mathf.Clamp(samples[i], -1f, 1f);
                short s = (short)Mathf.RoundToInt(v * 32767f);
                bytes[o++] = (byte)(s & 0xff);
                bytes[o++] = (byte)((s >> 8) & 0xff);
            }
            return bytes;
        }

        private static void WriteAscii(byte[] buf, ref int o, string s)
        {
            for (int i = 0; i < s.Length; i++) buf[o++] = (byte)s[i];
        }

        private static void WriteInt(byte[] buf, ref int o, int v)
        {
            buf[o++] = (byte)(v & 0xff);
            buf[o++] = (byte)((v >> 8) & 0xff);
            buf[o++] = (byte)((v >> 16) & 0xff);
            buf[o++] = (byte)((v >> 24) & 0xff);
        }

        private static void WriteShort(byte[] buf, ref int o, int v)
        {
            buf[o++] = (byte)(v & 0xff);
            buf[o++] = (byte)((v >> 8) & 0xff);
        }

        public static IEnumerator Evaluate(string url, string authKey, byte[] wavBytes, string refText, float timeoutSeconds, Action<bool, L0PronEvalResponse, string> onDone)
        {
            if (string.IsNullOrEmpty(url))
            {
                onDone?.Invoke(false, null, "eval url is empty");
                yield break;
            }
            if (string.IsNullOrEmpty(authKey))
            {
                onDone?.Invoke(false, null, "auth key is empty (set PRON_EVAL_AUTH_KEY or config.authKey)");
                yield break;
            }
            if (wavBytes == null || wavBytes.Length <= 44)
            {
                onDone?.Invoke(false, null, "wav audio is empty");
                yield break;
            }

            var form = new List<IMultipartFormSection>
            {
                new MultipartFormFileSection("audioFile", wavBytes, "input.wav", "audio/wav"),
                new MultipartFormDataSection("refText", refText ?? string.Empty),
                new MultipartFormDataSection("audioExt", "wav"),
                new MultipartFormDataSection("type", "eval"),
            };

            using (var request = UnityWebRequest.Post(url, form))
            {
                request.SetRequestHeader("Authorization", "Bearer " + BuildBearerToken(authKey));
                request.timeout = Mathf.CeilToInt(Mathf.Max(3f, timeoutSeconds));
                yield return request.SendWebRequest();

                if (request.result != UnityWebRequest.Result.Success)
                {
                    onDone?.Invoke(false, null, request.error + " (HTTP " + request.responseCode + ")");
                    yield break;
                }

                string json = request.downloadHandler != null ? request.downloadHandler.text : null;
                L0PronEvalResponse resp = null;
                string parseError = null;
                if (!string.IsNullOrEmpty(json))
                {
                    try { resp = JsonUtility.FromJson<L0PronEvalResponse>(json); }
                    catch (Exception e) { parseError = e.Message; }
                }
                if (resp == null)
                {
                    onDone?.Invoke(false, null, "response parse failed: " + (parseError ?? "empty body"));
                    yield break;
                }
                onDone?.Invoke(true, resp, null);
            }
        }
    }
}
