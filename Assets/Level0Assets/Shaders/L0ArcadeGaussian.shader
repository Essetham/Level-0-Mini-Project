Shader "Hidden/L0/ArcadeGaussian"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _Direction ("Direction", Vector) = (1, 0, 0, 0)
        _SigmaPixels ("Sigma", Float) = 1
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Attributes
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Direction;
            float _SigmaPixels;

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float4 sum = 0;
                float total = 0;
                for (int i = -8; i <= 8; i++)
                {
                    float step = i * .5;
                    float weight = exp(-.5 * step * step);
                    float2 offset = _Direction.xy * _MainTex_TexelSize.xy * (_SigmaPixels * step);
                    sum += tex2D(_MainTex, input.uv + offset) * weight;
                    total += weight;
                }
                return sum / total;
            }
            ENDHLSL
        }
    }
}
