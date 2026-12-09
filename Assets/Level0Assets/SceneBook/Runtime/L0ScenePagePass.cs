using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace L0Demo.SceneBook
{
    internal sealed class L0ScenePagePass : ScriptableRenderPass
    {
        private static readonly int MvpId = Shader.PropertyToID("_SceneBookMVP");
        private static readonly int ModelId = Shader.PropertyToID("_SceneBookModel");
        private Mesh mesh;
        private Material material;
        private Matrix4x4 model;
        private Matrix4x4 projection;
        private CommandBuffer commands;

        public L0ScenePagePass()
        {
            renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
        }

        public void Setup(Mesh pageMesh, Material pageMaterial, float pageWidth, float progress)
        {
            mesh = pageMesh;
            material = pageMaterial;
            model = Matrix4x4.Rotate(Quaternion.Euler(0f, 180f * progress, 0f));
            projection = Matrix4x4.zero;
            projection[0, 0] = 2f / pageWidth;
            projection[0, 3] = -1f;
            projection[1, 1] = 2f;
            projection[3, 3] = 1f;
        }

        public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
        {
            bool flipped = renderingData.cameraData.IsCameraProjectionMatrixFlipped();
            commands ??= new CommandBuffer { name = "Scene Book Page" };
            commands.Clear();
            commands.SetGlobalMatrix(MvpId, GL.GetGPUProjectionMatrix(projection, flipped) * model);
            commands.SetGlobalMatrix(ModelId, model);
            commands.DrawMesh(mesh, Matrix4x4.identity, material, 0, 0);
            context.ExecuteCommandBuffer(commands);
        }

        public void Dispose()
        {
            commands?.Release();
            commands = null;
        }
    }
}
