// Dark crust with glowing cracks that drift over the surface. Used by the worm tails.
// TailTrail sets _Boost on each ball, so fast balls glow brighter, and _Seed, so no two look the same.
Shader "BudsEar/Lava"
{
    Properties
    {
        _CrustColor ("Crust", Color) = (0.12, 0.02, 0.02, 1)
        [HDR] _LavaColor ("Lava", Color) = (4, 0.4, 0.1, 1)
        [HDR] _HotColor ("Hottest", Color) = (8, 3, 1, 1)
        [HDR] _AltColor ("Second Vein", Color) = (0, 0, 0, 1)
        _AltAmount ("Second Vein Amount", Range(0, 1)) = 0
        _Scale ("Crack Density", Float) = 0.9
        _Width ("Crack Width", Range(0.05, 1)) = 0.45
        _Contrast ("Contrast", Range(0, 1)) = 0.35
        _Flow ("Flow Speed", Float) = 0.15
        _Glow ("Glow", Float) = 1
        [HideInInspector] _Boost ("Boost", Float) = 1
        [HideInInspector] _Seed ("Seed", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _CrustColor;
            half4 _LavaColor;
            half4 _HotColor;
            half4 _AltColor;
            float _AltAmount;
            float _Scale, _Width, _Contrast, _Flow, _Glow, _Boost, _Seed;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionOS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            float Hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float Noise(float3 x)
            {
                float3 i = floor(x), f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1,0,0)), f.x),
                                 lerp(Hash(i + float3(0,1,0)), Hash(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0,0,1)), Hash(i + float3(1,0,1)), f.x),
                                 lerp(Hash(i + float3(0,1,1)), Hash(i + float3(1,1,1)), f.x), f.y), f.z);
            }

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.positionOS = v.positionOS.xyz;   // sticks to the ball, so it turns with it
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Flow;
                float3 p = i.positionOS * _Scale + 20.0 + _Seed;

                // Bend the pattern with slow noise so it folds like thick liquid.
                float3 warp = float3(Noise(p + float3(t, 0, 5)), Noise(p + float3(9, t, 0)), Noise(p + float3(0, 3, -t)));
                float n = Noise(p + warp * 2.0 + float3(0, t * 0.6, 0)) * 0.7
                        + Noise(p * 2.1 - warp + float3(t, 0, 0)) * 0.3;

                // Lava shows where the noise crosses its middle value, which makes thin veins.
                float crack = 1.0 - saturate(abs(n - 0.5) / (_Width * 0.4 * (1.0 + (_Boost - 1.0) * 0.12)));   // boosted lava spreads over the crust
                // Low contrast keeps the ball one solid shape, which is easier to follow than a busy pattern.
                float lava = lerp(1.0, smoothstep(0.0, 1.0, crack), _Contrast);
                float hot = smoothstep(0.5, 1.0, crack) * _Contrast;

                Light sun = GetMainLight();
                half3 light = sun.color * (saturate(dot(normalize(i.normalWS), sun.direction)) * 0.7 + 0.3);

                // Only the team colour is boosted. Boosting the hot veins too would bleach the ball white, like a head.
                half3 glow = lerp(_LavaColor.rgb * _Boost, _HotColor.rgb, hot) * lava * _Glow;
                // An optional second vein beside the first, for the white balls.
                float alt = smoothstep(0.0, 1.0, 1.0 - saturate(abs(n - 0.64) / (_Width * 0.25))) * _AltAmount;
                glow = lerp(glow, _AltColor.rgb * _Glow, alt);
                return half4(_CrustColor.rgb * light * (1.0 - lava) + glow, 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            float4 ShadowVert(float4 positionOS : POSITION, float3 normalOS : NORMAL) : SV_POSITION
            {
                float3 positionWS = TransformObjectToWorld(positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection)));
            }

            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            float4 DepthVert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }
            half4 DepthFrag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
