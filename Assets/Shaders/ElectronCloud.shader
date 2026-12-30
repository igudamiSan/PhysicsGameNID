// Fuzzy threads circling the worm's head like electron orbits.
// Drawn on a quad that always faces the camera, so it needs no script.
Shader "BudsEar/Electron Cloud"
{
    Properties
    {
        [HDR] _Color ("Thread Color", Color) = (1, 1, 1, 1)
        _Brightness ("Brightness", Float) = 1.5
        [IntRange] _Threads ("Threads", Range(1, 16)) = 8
        _Radius ("Orbit Radius", Float) = 0.78
        _Thickness ("Thickness", Range(0.01, 0.2)) = 0.05
        _Fuzz ("Fuzziness", Range(0, 1)) = 0.35
        _Speed ("Speed", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Brightness, _Threads, _Radius, _Thickness, _Fuzz, _Speed;
            CBUFFER_END

            struct Varyings { float4 positionCS : SV_POSITION; float2 p : TEXCOORD0; };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.p = positionOS.xy * 2.0 * _Radius * 1.5;   // in world units from the head's centre

                float3 center = TransformWorldToView(TransformObjectToWorld(float3(0, 0, 0)));
                center.z += 0.7;   // in front of the head, so the core doesn't hide the threads
                o.positionCS = TransformWViewToHClip(center + float3(o.p, 0));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float glow = 0;
                int count = (int)_Threads;

                for (int n = 0; n < count; n++)
                {
                    // Every thread is a circle seen from its own angle, which makes an ellipse.
                    float seed = frac(n * 0.618034 + 0.13);
                    float turn = n * PI / count + _Time.y * _Speed * 0.06 * (seed - 0.5);
                    float s, c;
                    sincos(turn, s, c);
                    float2 q = float2(c * i.p.x + s * i.p.y, c * i.p.y - s * i.p.x);

                    float2 axes = _Radius * float2(0.85 + 0.15 * seed, lerp(0.25, 0.9, frac(seed * 7.3)));
                    float2 e = q / axes;
                    float len = max(length(e), 0.001);
                    float angle = atan2(e.y, e.x);

                    float wobble = 1.0 + 0.05 * sin(angle * 3.0 + _Time.y * _Speed * 0.7 + n);
                    float dist = abs(len - wobble) * len / max(length(e / axes), 0.001);

                    // A bright spot runs along the thread with a tail fading out behind it.
                    float way = (n & 1) ? -1.0 : 1.0;
                    float tail = frac((angle * way - _Time.y * _Speed * (0.7 + 0.6 * seed)) / TWO_PI + seed);
                    float light = 0.2 + 0.8 * tail * tail * (1.0 - smoothstep(0.9, 1.0, tail));   // soft at the front too

                    float x = dist / _Thickness;
                    glow += exp(-x * x) * light + _Fuzz * 0.1 * exp(-dist * 9.0);
                }

                // Fade out before the quad's edge, so it never shows as a square.
                float edge = 1.0 - smoothstep(_Radius * 1.1, _Radius * 1.5, length(i.p));
                return half4(_Color.rgb * glow * edge * _Brightness, 0);
            }
            ENDHLSL
        }
    }
}
