Shader "Hidden/DepthEdgeDetect"
{
    Properties
    {
        _EdgeColor("Edge Color", Color) = (0,0,0,1)
        _EdgeThreshold("Edge Threshold", Float) = 0.02
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }

        Pass
        {
            Name "DepthEdge"
            ZWrite Off
            ZTest Always
            Cull Off
            Blend One Zero

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D_X(_BlitTexture);
            SAMPLER(sampler_BlitTexture);

            CBUFFER_START(UnityPerMaterial)
                half4 _EdgeColor;
                float _EdgeThreshold;
            CBUFFER_END

            struct Attributes
            {
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
                output.uv = GetFullScreenTriangleTexCoord(input.vertexID);

                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.uv;
                float2 texel = 1.0 / _ScreenParams.xy;

                float d0Raw = SampleSceneDepth(uv);
                float d1Raw = SampleSceneDepth(uv + float2(texel.x, 0.0));
                float d2Raw = SampleSceneDepth(uv + float2(0.0, texel.y));

                float d0 = LinearEyeDepth(d0Raw, _ZBufferParams);
                float d1 = LinearEyeDepth(d1Raw, _ZBufferParams);
                float d2 = LinearEyeDepth(d2Raw, _ZBufferParams);

                float edge = abs(d0 - d1) + abs(d0 - d2);
                edge = step(_EdgeThreshold, edge);

                half4 sceneColor = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_BlitTexture, uv);
                return lerp(sceneColor, _EdgeColor, edge);
            }

            ENDHLSL
        }
    }
}
