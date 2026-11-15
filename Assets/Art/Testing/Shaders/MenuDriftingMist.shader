Shader "DarkMutant/Menu Drifting Mist"
{
    Properties
    {
        _BaseColor("Color y opacidad", Color) = (0.19, 0.25, 0.29, 0.18)
        _DriftTime("Movimiento", Float) = 0
        _NoiseScale("Escala de la niebla", Float) = 5
        _SoftDistance("Fundido contra geometria (m)", Float) = 1.5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _DriftTime;
                float _NoiseScale;
                float _SoftDistance;
            CBUFFER_END
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x),
                    lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }
            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * float2(_NoiseScale * 2, _NoiseScale) + float2(_DriftTime, _DriftTime * 0.13);
                float cloud = Noise(p) * 0.65 + Noise(p * 2.1 + 8.3) * 0.35;
                float2 edge = smoothstep(0, 0.22, input.uv) * smoothstep(0, 0.22, 1 - input.uv);

                float2 screenUV = input.positionCS.xy / _ScaledScreenParams.xy;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float soft = saturate((sceneDepth - input.positionCS.w) / max(_SoftDistance, 0.01));

                return half4(_BaseColor.rgb, _BaseColor.a * smoothstep(0.2, 0.8, cloud) * edge.x * edge.y * soft);
            }
            ENDHLSL
        }
    }
}