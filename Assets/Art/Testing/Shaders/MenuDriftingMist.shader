Shader "DarkMutant/Menu Drifting Mist"
{
    Properties
    {
        _BaseColor("Color y opacidad", Color) = (0.19, 0.25, 0.29, 0.18)
        _DriftTime("Movimiento", Float) = 0
        _NoiseScale("Escala de la niebla", Float) = 5
        _SoftDistance("Fundido contra geometria (m)", Float) = 1.5
        _ParticleMode("Nubes del bosque", Float) = 0
        _NearFadeDistance("Fundido cerca de camara (m)", Float) = 1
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
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float eyeDepth : TEXCOORD2;
                half4 color : COLOR;
                half fogFactor : TEXCOORD3;
            };
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _DriftTime;
                float _NoiseScale;
                float _SoftDistance;
                float _ParticleMode;
                float _NearFadeDistance;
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
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.eyeDepth = -TransformWorldToView(output.positionWS).z;
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * float2(_NoiseScale * 2, _NoiseScale) + float2(_DriftTime, _DriftTime * 0.13);
                if (_ParticleMode > 0.5)
                {
                    float2 world = input.positionWS.xz * 0.09;
                    float2 curl = float2(Noise(world + _DriftTime * 0.17), Noise(world * 1.7 - _DriftTime * 0.11));
                    p += world * 0.65 + curl * 1.4;
                }
                float cloud = Noise(p) * 0.65 + Noise(p * 2.1 + 8.3) * 0.35;
                float2 edge = smoothstep(0, 0.22, input.uv) * smoothstep(0, 0.22, 1 - input.uv);

                float2 screenUV = input.positionCS.xy / _ScaledScreenParams.xy;
                float sceneDepth = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float soft = saturate((sceneDepth - input.eyeDepth) / max(_SoftDistance, 0.01));

                half opacity = _BaseColor.a * smoothstep(0.2, 0.8, cloud) * edge.x * edge.y * soft;
                half3 tint = _BaseColor.rgb;
                if (_ParticleMode > 0.5)
                {
                    float2 centered = (input.uv - 0.5) * 2;
                    float roundEdge = saturate(1 - dot(centered, centered));
                    // One feathered silhouette: multiplying the menu's rectangular fade
                    // by a second squared radial fade made the forest clouds imperceptible.
                    float feather = smoothstep(0, 0.65, roundEdge);
                    float density = lerp(0.25, 1, smoothstep(0.2, 0.8, cloud));
                    opacity = _BaseColor.a * density * feather * input.color.a * soft;
                    opacity *= smoothstep(_NearFadeDistance, _NearFadeDistance + 1.5, input.eyeDepth);
                    tint = MixFog(tint, input.fogFactor);
                }
                return half4(tint, opacity);
            }
            ENDHLSL
        }
    }
}
