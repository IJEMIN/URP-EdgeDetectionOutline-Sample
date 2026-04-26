using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class DepthEdgeRendererFeature : ScriptableRendererFeature
{
    [System.Serializable]
    public class Settings
    {
        public Material material;
        public RenderPassEvent passEvent = RenderPassEvent.BeforeRenderingPostProcessing;
        public float edgeThreshold = 0.02f;
        public Color edgeColor = Color.black;
    }

    public Settings settings = new Settings();
    DepthEdgeRenderPass m_Pass;

    public override void Create()
    {
        m_Pass = new DepthEdgeRenderPass(settings);
        // We want to sample scene depth in the shader.
        m_Pass.ConfigureInput(ScriptableRenderPassInput.Depth);
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        renderer.EnqueuePass(m_Pass);
    }
}