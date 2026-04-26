using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

public class DepthEdgeRenderPass : ScriptableRenderPass
{
    readonly DepthEdgeRendererFeature.Settings settings;

    static readonly int BlitTextureId = Shader.PropertyToID("_BlitTexture");
    static readonly int EdgeThresholdId = Shader.PropertyToID("_EdgeThreshold");
    static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");

    class PassData
    {
        public TextureHandle srcColor;
        public TextureHandle srcDepth;
        public TextureHandle dstColor;

        public Material material;
        public float edgeThreshold;
        public Color edgeColor;
    }

    public DepthEdgeRenderPass(DepthEdgeRendererFeature.Settings settings)
    {
        this.settings = settings;
        renderPassEvent = settings.passEvent;

        // We sample the current camera color, so we should not assume direct backbuffer reads.
        requiresIntermediateTexture = true;
    }

    public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
    {
        if (settings.material == null)
            return;

        var resourceData = frameData.Get<UniversalResourceData>();

        var srcColor = resourceData.activeColorTexture;
        var srcDepth = resourceData.activeDepthTexture;

        if (!srcColor.IsValid() || !srcDepth.IsValid())
            return;

        var dstDesc = renderGraph.GetTextureDesc(srcColor);
        dstDesc.name = "_DepthEdgeColor";
        dstDesc.clearBuffer = false;

        var dstColor = renderGraph.CreateTexture(dstDesc);

        using var builder =
            renderGraph.AddRasterRenderPass<PassData>("Depth Edge Pass", out var passData);

        passData.srcColor = srcColor;
        passData.srcDepth = srcDepth;
        passData.dstColor = dstColor;
        passData.material = settings.material;
        passData.edgeThreshold = settings.edgeThreshold;
        passData.edgeColor = settings.edgeColor;

        // Explicit read dependencies
        builder.UseTexture(passData.srcColor, AccessFlags.Read);
        builder.UseTexture(passData.srcDepth, AccessFlags.Read);

        // Explicit output attachment
        builder.SetRenderAttachment(passData.dstColor, 0, AccessFlags.Write);

        builder.SetRenderFunc((PassData data, RasterGraphContext context) =>
        {
            data.material.SetTexture(BlitTextureId, data.srcColor);
            data.material.SetFloat(EdgeThresholdId, data.edgeThreshold);
            data.material.SetColor(EdgeColorId, data.edgeColor);

            context.cmd.DrawProcedural(
                Matrix4x4.identity, data.material,
                shaderPass:0, MeshTopology.Triangles,
                vertexCount:3, instanceCount:1);
        });

        // Publish the new color target so later stages use this result.
        resourceData.cameraColor = dstColor;
    }
}
