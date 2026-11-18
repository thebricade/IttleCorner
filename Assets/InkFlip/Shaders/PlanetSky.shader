// Draws a painted planet from the inside, as the sky of its world. It reads the same ink layer (UV2) the planet
// itself shows, so the sky is exactly the planet the player coloured. Unpainted areas get a soft fill colour.
Shader "InkFlip/PlanetSky"
{
    Properties
    {
        [NoScaleOffset] _PaintTex ("Paint (assigned at runtime)", 2D) = "black" {}
        _FillColor ("Unpainted Colour", Color) = (0.7, 0.8, 1, 1)
        _PaintAmount ("Paint Amount", Float) = 1
        _PaintOpaqueAt ("Ink Fully Opaque At", Range(0.05, 1)) = 0.5
        _Brightness ("Brightness", Range(0, 2)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" }

        Pass
        {
            Name "Sky"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_PaintTex); SAMPLER(sampler_PaintTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _FillColor;
                half _PaintAmount;
                half _PaintOpaqueAt;
                half _Brightness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv1 : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv1 : TEXCOORD0;
            };

            Varyings vert (Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv1 = input.uv1;
                return output;
            }

            half4 frag (Varyings input) : SV_Target
            {
                // the paint texture is premultiplied alpha (see PaintableLit)
                half4 paint = SAMPLE_TEXTURE2D(_PaintTex, sampler_PaintTex, input.uv1);
                half coverage = smoothstep(0.0h, _PaintOpaqueAt, paint.a) * _PaintAmount;
                half3 ink = paint.rgb / max(paint.a, 0.0001h);
                half3 color = lerp(_FillColor.rgb, ink, coverage) * _Brightness;
                return half4(color, 1.0h);
            }
            ENDHLSL
        }
    }

    FallBack Off
}
