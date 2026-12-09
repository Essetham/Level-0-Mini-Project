Shader "L0Demo/SceneBook/Page"
{
    Properties
    {
        _MainTex ("Scene", 2D) = "white" {}
        _BackTex ("Back Art", 2D) = "white" {}
        _HasBackTex ("Has Back Art", Float) = 0
        _PaperColor ("Paper", Color) = (1, 0.97, 0.88, 1)
        _Turn ("Turn", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            ZTest Always
            ZWrite Off
            Blend Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BackTex); SAMPLER(sampler_BackTex);
            float4x4 _SceneBookMVP;
            float4x4 _SceneBookModel;
            CBUFFER_START(UnityPerMaterial)
                float4 _PaperColor;
                float _HasBackTex;
                float _Turn;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalDir : TEXCOORD1; };
            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = mul(_SceneBookMVP, float4(input.positionOS.xyz, 1.0));
                output.uv = input.uv;
                output.normalDir = mul((float3x3)_SceneBookModel, input.normalOS);
                return output;
            }
            half4 frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                bool front = IS_FRONT_VFACE(face, true, false);
                float2 uv = front ? input.uv : float2(1.0 - input.uv.x, input.uv.y);
                half3 art = front ? SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb : SAMPLE_TEXTURE2D(_BackTex, sampler_BackTex, uv).rgb;
                half artWeight = front ? 1.0 : _HasBackTex;
                half turnWeight = sin(3.14159265 * _Turn);
                half edge = lerp(1.0, 0.86 + 0.14 * smoothstep(0.0, 0.08, min(uv.x, 1.0 - uv.x)), turnWeight);
                half lighting = lerp(1.0, 1.0 - 0.08 * (1.0 - abs(input.normalDir.z)), turnWeight);
                return half4(lerp(_PaperColor.rgb, art, artWeight) * edge * lighting, 1.0);
            }
            ENDHLSL
        }
    }
}
