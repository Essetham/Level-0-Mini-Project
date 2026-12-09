using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering.Universal;

namespace L0Demo.SceneBook
{
    public static class L0SceneBookRenderUtility
    {
        [Serializable]
        private sealed class RendererSelection
        {
            public int m_RendererIndex = -1;
        }

        public static RenderTextureDescriptor CreateDescriptor(RenderTexture template, int width, int height, ColorSpace colorSpace)
        {
            var descriptor = template.descriptor;
            int limit = SystemInfo.maxTextureSize;
            descriptor.width = Mathf.Clamp(width, 1, limit);
            descriptor.height = Mathf.Clamp(height, 1, limit);
            descriptor.graphicsFormat = colorSpace == ColorSpace.Linear
                ? GraphicsFormatUtility.GetSRGBFormat(descriptor.graphicsFormat)
                : GraphicsFormatUtility.GetLinearFormat(descriptor.graphicsFormat);
            descriptor.msaaSamples = 1;
            descriptor.useMipMap = false;
            descriptor.autoGenerateMips = false;
            return descriptor;
        }

        internal static RenderTexture CreateTexture(RenderTexture template, int width, int height, string name)
        {
            var texture = new RenderTexture(CreateDescriptor(template, width, height, QualitySettings.activeColorSpace))
            {
                name = name,
                hideFlags = HideFlags.DontSave,
                filterMode = template.filterMode,
                wrapMode = template.wrapMode
            };
            if (!texture.Create())
            {
                DestroyOwned(texture);
                throw new InvalidOperationException("Could not create the capture render texture.");
            }
            return texture;
        }

        internal static Camera CreateCamera(Transform parent, Camera source, string name)
        {
            var cameraObject = new GameObject(name) { hideFlags = HideFlags.DontSave };
            try
            {
                cameraObject.transform.SetParent(parent, false);
                var camera = cameraObject.AddComponent<Camera>();
                camera.CopyFrom(source);
                camera.enabled = false;
                var data = cameraObject.AddComponent<UniversalAdditionalCameraData>();
                var sourceData = source.GetComponent<UniversalAdditionalCameraData>();
                if (sourceData != null)
                {
                    var renderer = JsonUtility.FromJson<RendererSelection>(JsonUtility.ToJson(sourceData));
                    data.SetRenderer(renderer.m_RendererIndex);
                    data.renderShadows = sourceData.renderShadows;
                    data.requiresDepthOption = sourceData.requiresDepthOption;
                    data.requiresColorOption = sourceData.requiresColorOption;
                    data.volumeLayerMask = sourceData.volumeLayerMask;
                    data.volumeTrigger = sourceData.volumeTrigger;
                    data.renderPostProcessing = sourceData.renderPostProcessing;
                    data.antialiasing = sourceData.antialiasing;
                    data.antialiasingQuality = sourceData.antialiasingQuality;
                    data.stopNaN = sourceData.stopNaN;
                    data.dithering = sourceData.dithering;
                }
                data.renderType = CameraRenderType.Base;
                data.allowXRRendering = false;
                return camera;
            }
            catch
            {
                DestroyOwned(cameraObject);
                throw;
            }
        }

        internal static void SyncCamera(Camera camera, Camera source, RenderTexture texture)
        {
            camera.transform.SetPositionAndRotation(source.transform.position, source.transform.rotation);
            camera.orthographic = source.orthographic;
            camera.orthographicSize = source.orthographicSize;
            camera.nearClipPlane = source.nearClipPlane;
            camera.farClipPlane = source.farClipPlane;
            camera.usePhysicalProperties = source.usePhysicalProperties;
            camera.sensorSize = source.sensorSize;
            camera.lensShift = source.lensShift;
            camera.gateFit = source.gateFit;
            if (source.usePhysicalProperties) camera.focalLength = source.focalLength;
            else camera.fieldOfView = source.fieldOfView;
            camera.clearFlags = source.clearFlags == CameraClearFlags.Depth || source.clearFlags == CameraClearFlags.Nothing
                ? CameraClearFlags.SolidColor : source.clearFlags;
            camera.backgroundColor = source.backgroundColor;
            camera.allowHDR = source.allowHDR;
            camera.allowMSAA = source.allowMSAA;
            camera.targetTexture = texture;
            camera.rect = new Rect(0f, 0f, 1f, 1f);
            camera.aspect = (float)texture.width / texture.height;
            camera.ResetProjectionMatrix();
            camera.cullingMask = source.cullingMask;
        }

        internal static void DestroyOwned(UnityEngine.Object item)
        {
            if (item == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(item);
            else UnityEngine.Object.DestroyImmediate(item);
        }
    }
}
