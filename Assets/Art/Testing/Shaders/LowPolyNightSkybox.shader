Shader "Skybox/LowPolyNight"
{
    Properties
    {
        [Header(Sky Gradient)]
        _ZenithColor   ("Zenith Color",  Color) = (0.008, 0.014, 0.05, 1)
        _HorizonColor  ("Horizon Color", Color) = (0.06, 0.09, 0.15, 1)
        _GroundColor   ("Ground Color",  Color) = (0.004, 0.006, 0.01, 1)
        _HorizonFalloff("Horizon Falloff", Range(0.05, 1)) = 0.55
        _GradientSteps ("Gradient Steps (0 = smooth)", Range(0, 16)) = 6

        [Header(Stars)]
        _StarColor     ("Star Color", Color) = (0.85, 0.9, 1, 1)
        _StarDensity   ("Star Grid Density", Range(4, 80)) = 28
        _StarAmount    ("Star Amount", Range(0, 1)) = 0.12
        _StarSize      ("Star Size", Range(0.02, 0.4)) = 0.12
        _TwinkleSpeed  ("Twinkle Speed", Range(0, 6)) = 1.5

        [Header(Moon)]
        _MoonDirection ("Moon Direction (xyz)", Vector) = (0.35, 0.45, 0.8, 0)
        _MoonColor     ("Moon Color", Color) = (0.85, 0.9, 1, 1)
        _MoonSize      ("Moon Size", Range(0.01, 0.4)) = 0.09
        _MoonSides     ("Moon Sides (low poly)", Range(3, 12)) = 7
        _MoonGlowColor ("Glow Color", Color) = (0.25, 0.35, 0.6, 1)
        _MoonGlowSize  ("Glow Size", Range(0.05, 1.5)) = 0.6
        _MoonGlowSteps ("Glow Steps", Range(1, 10)) = 4

        [Header(Clouds)]
        _CloudColor    ("Cloud Color", Color) = (0.03, 0.045, 0.08, 1)
        _CloudCoverage ("Coverage", Range(0, 1)) = 0.45
        _CloudScale    ("Scale", Range(0.5, 10)) = 2.5
        _CloudSpeed    ("Speed", Range(0, 0.2)) = 0.015
        _CloudSteps    ("Cloud Steps (low poly bands)", Range(1, 8)) = 3
        _CloudOpacity  ("Opacity", Range(0, 1)) = 0.85

        [Header(General)]
        _Rotation      ("Rotation (stars + clouds)", Range(0, 360)) = 0
        _Exposure      ("Exposure", Range(0, 3)) = 1
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _ZenithColor, _HorizonColor, _GroundColor;
            float _HorizonFalloff, _GradientSteps;

            fixed4 _StarColor;
            float _StarDensity, _StarAmount, _StarSize, _TwinkleSpeed;

            float4 _MoonDirection;
            fixed4 _MoonColor, _MoonGlowColor;
            float _MoonSize, _MoonSides, _MoonGlowSize, _MoonGlowSteps;

            fixed4 _CloudColor;
            float _CloudCoverage, _CloudScale, _CloudSpeed, _CloudSteps, _CloudOpacity;

            float _Rotation, _Exposure;

            struct appdata { float4 vertex : POSITION; };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float3 hash33(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.xxy + p.yxx) * p.zyx);
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float quantize(float x, float steps)
            {
                return steps > 0.5 ? floor(x * steps + 0.5) / steps : x;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float h = dir.y;

                // Rotated direction for stars and clouds
                float s, c;
                sincos(radians(_Rotation), s, c);
                float3 rdir = float3(c * dir.x - s * dir.z, dir.y, s * dir.x + c * dir.z);

                // ---------- Gradient ----------
                float up = smoothstep(0.0, 1.0, saturate(h / _HorizonFalloff));
                up = quantize(up, _GradientSteps);
                float3 col = lerp(_HorizonColor.rgb, _ZenithColor.rgb, up);

                float down = saturate(-h * 6.0);
                down = quantize(down, _GradientSteps * 0.5);
                col = lerp(col, _GroundColor.rgb, down);

                // ---------- Moon info ----------
                float3 md = normalize(_MoonDirection.xyz + 1e-5);
                float moonDot = dot(dir, md);
                float3 refUp = abs(md.y) < 0.99 ? float3(0, 1, 0) : float3(1, 0, 0);
                float3 mRight = normalize(cross(refUp, md));
                float3 mUp = cross(md, mRight);
                float2 q = float2(dot(dir, mRight), dot(dir, mUp));
                float qLen = length(q);

                // ---------- Stars (octahedron facets) ----------
                float starMask = smoothstep(0.0, 0.12, h);
                float3 p = rdir * _StarDensity;
                float3 id = floor(p);
                float3 f = frac(p) - 0.5;
                float3 rnd = hash33(id);
                float3 offs = (hash33(id + 7.7) - 0.5) * 0.6;
                float3 d = abs(f - offs);
                float dist = d.x + d.y + d.z;
                float exists = step(1.0 - _StarAmount, rnd.x);
                float size = _StarSize * (0.4 + rnd.y * 0.9);
                float star = exists * step(dist, size);
                float twinkle = 0.65 + 0.35 * sin(_Time.y * _TwinkleSpeed + rnd.z * 6.2831);
                float moonHide = 1.0 - saturate(qLen / (_MoonGlowSize * 0.6)) * step(0.0, moonDot);
                col += _StarColor.rgb * star * twinkle * starMask * moonHide;

                // ---------- Clouds (stepped bands) ----------
                float cloud = 0.0;
                if (h > 0.0)
                {
                    float2 uv = rdir.xz / (rdir.y + 0.25);
                    uv = uv * _CloudScale * 0.5 + float2(_Time.y * _CloudSpeed, 0);
                    float n = vnoise(uv) * 0.65 + vnoise(uv * 2.3 + 17.0) * 0.35;
                    float t = saturate((n - (1.0 - _CloudCoverage)) / max(_CloudCoverage, 0.001));
                    cloud = quantize(t, _CloudSteps) * smoothstep(0.02, 0.3, h) * _CloudOpacity;
                }

                // ---------- Moon glow ----------
                float glow = saturate(1.0 - qLen / _MoonGlowSize) * step(0.0, moonDot);
                glow = quantize(glow, _MoonGlowSteps);
                col += _MoonGlowColor.rgb * glow * glow;

                // ---------- Clouds composite (lit slightly by the moon) ----------
                float3 cloudCol = _CloudColor.rgb + _MoonGlowColor.rgb * pow(saturate(moonDot), 6.0) * 0.8;
                col = lerp(col, cloudCol, cloud);

                // ---------- Moon disc (low poly polygon) ----------
                if (moonDot > 0.0)
                {
                    float sides = floor(_MoonSides + 0.5);
                    float sector = 6.2831853 / sides;
                    float a = atan2(q.y, q.x);
                    float facet = floor(a / sector);
                    float polyDist = cos(floor(0.5 + a / sector) * sector - a) * qLen;
                    float inside = step(polyDist, _MoonSize);
                    float shade = lerp(0.7, 1.0, hash21(float2(facet, 3.1)));
                    col = lerp(col, _MoonColor.rgb * shade, inside * (1.0 - cloud * 0.85));
                }

                return fixed4(col * _Exposure, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
