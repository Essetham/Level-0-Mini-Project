// Full-scene fisheye magnifier lens for the L0 scene-search module.
// Single scene-texture sample with radial distortion in a circularly-clipped UI quad,
Shader "UI/L0SceneSearchFisheye"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _FocusUV ("Focus UV", Vector) = (0.5, 0.5, 0, 0)
        _HalfHeight ("Sampling Half Height (local units)", Float) = 60
        _ArtworkSize ("Artwork Size (local units)", Vector) = (560, 350, 0, 0)
        _UVMin ("Source UV Min", Vector) = (0, 0, 0, 0)
        _UVMax ("Source UV Max", Vector) = (1, 1, 0, 0)
        _RadialStrength ("Radial Distortion Strength", Float) = 0.35


        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15

        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            Name "Default"
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _ClipRect;
            float4 _MainTex_ST;
            float2 _FocusUV;
            float _HalfHeight;
            float2 _ArtworkSize;
            float2 _UVMin;
            float2 _UVMax;
            float _RadialStrength;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color * _Color;
                return OUT;
            }

            // warped artwork-normalized position for a circular lens coordinate q
            float2 WarpedArtNorm(float2 q, float2 invArtNorm)
            {
                float r2q = dot(q, q);
                return _FocusUV + q * (1.0 + _RadialStrength * r2q) * _HalfHeight * invArtNorm;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 p = IN.texcoord * 2.0 - 1.0;
                float r2 = dot(p, p);
                float r = sqrt(r2);

                // fixed 5-screen-px circular feather: radial derivative vector length
                // converts screen pixels into r units regardless of scale/rotation
                float dr = max(length(float2(ddx(r), ddy(r))), 1e-5);
                float aa = 5.0 * dr;
                half circleAlpha = 1.0 - smoothstep(1.0 - aa, 1.0, r);

                // warp in artwork-normalized space, convert to texture uv once
                float2 uvRange = max(_UVMax - _UVMin, float2(0.0001, 0.0001));
                float2 invArtNorm = float2(1.0 / max(_ArtworkSize.x, 0.001), 1.0 / max(_ArtworkSize.y, 0.001));
                float2 artNorm = WarpedArtNorm(p, invArtNorm);
                float2 sourceUV = _UVMin + artNorm * uvRange;

                // fade out rather than stretch when sampling would leave the source artwork
                float2 margin = 0.0015;
                half inside = step(_UVMin.x - margin.x, sourceUV.x) * step(sourceUV.x, _UVMax.x + margin.x)
                            * step(_UVMin.y - margin.y, sourceUV.y) * step(sourceUV.y, _UVMax.y + margin.y);
                sourceUV = clamp(sourceUV, _UVMin, _UVMax);

                half4 color = tex2D(_MainTex, sourceUV) * IN.color;


                color.a *= circleAlpha * inside;

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip (color.a - 0.001);
                #endif

                return color;
            }
            ENDCG
        }
    }
}
