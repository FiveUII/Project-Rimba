Shader "ProjectRimba/UI/BurnEdgeFlame"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Intensity ("Intensity", Range(0, 1)) = 0
        _UnscaledTime ("Unscaled Time", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _Intensity;
            float _UnscaledTime;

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
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.55;
                v += a * vnoise(p);
                p = p * 2.13 + float2(17.1, 31.7);
                a *= 0.5;
                v += a * vnoise(p);
                return v;
            }

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                if (_Intensity <= 0.004)
                {
                    return fixed4(0, 0, 0, 0);
                }

                // Subtle pixel-art quantization (half of 480x270 native grid)
                float2 grid = float2(240.0, 135.0);
                float2 uv = floor(i.uv * grid) / grid;

                float edgeX = min(uv.x, 1.0 - uv.x);
                float bottomMask = smoothstep(0.18, 0.0, uv.y);
                float sideMask = smoothstep(0.11, 0.0, edgeX) * 0.82;
                float topMask = smoothstep(0.08, 0.0, 1.0 - uv.y) * 0.65;
                float cornerMask = smoothstep(0.24, 0.0, length(min(uv, 1.0 - uv) * float2(1.4, 1.0))) * 0.55;
                float baseEdge = saturate(max(max(bottomMask, sideMask), topMask) + cornerMask * 0.45);

                float t = _UnscaledTime;
                float2 scrollA = float2(uv.x * 7.5 + sin(t * 1.4) * 0.25, uv.y * 5.0 - t * 2.8);
                float2 scrollB = float2(uv.x * 13.0 - cos(t * 1.9) * 0.20, uv.y * 8.5 - t * 4.4);
                float n1 = fbm(scrollA);
                float n2 = vnoise(scrollB);
                float noiseMix = n1 * 0.65 + n2 * 0.35;

                // Wispy upward curls strongest along the bottom edge
                float bottomWisp = smoothstep(0.30, 0.0, uv.y) * smoothstep(0.45, 0.88, noiseMix) * 0.58;

                float flicker = 0.90 + 0.10 * sin(t * 9.5 + n2 * 3.0);
                float rawHeat = saturate(baseEdge * (0.48 + 0.82 * noiseMix) + bottomWisp) * flicker;
                float heat = lerp(rawHeat, floor(rawHeat * 5.0) / 5.0, 0.5);

                // Crimson -> fire orange -> warm amber core ramp
                float3 redCol = float3(0.72, 0.10, 0.06);
                float3 orangeCol = float3(0.98, 0.34, 0.09);
                float3 amberCol = float3(1.00, 0.72, 0.22);

                float3 col = lerp(redCol, orangeCol, smoothstep(0.18, 0.58, heat));
                col = lerp(col, amberCol, smoothstep(0.62, 0.96, heat));

                float alpha = saturate(heat * 0.82 * _Intensity * i.color.a);
                return fixed4(col, alpha);
            }
            ENDCG
        }
    }
}
