// Fans of prism-like light bursting from the corners of the arena. Their straight sides run along the walls.
// LightBarrier.cs sets the arena rectangle and the recent wall hits, which make nearby streaks flare.
Shader "BudsEar/Light Barrier"
{
    Properties
    {
        _Brightness ("Brightness", Range(0, 3)) = 1.25
        _SurgeBrightness ("Surge Brightness", Range(0, 3)) = 0.7
        _Rays ("Outward Streaks", Range(0, 2)) = 0.5
        _Fans ("Light Fans", Range(0, 4)) = 1
        _FanSpread ("Fan Spread", Range(0.05, 1)) = 0.3
        _FanLength ("Fan Length", Range(0.3, 1.2)) = 0.7
        _FanCore ("Corner Burst", Range(0, 10)) = 5
        _FanPrism ("Accent Width", Range(0, 1)) = 0.5
        _LeadAccent ("Leader Accent", Range(0, 2)) = 0.35
        _CornerRadius ("Corner Radius", Range(0, 10)) = 1.5
        _Leak ("Light Leak", Range(0, 2)) = 0.3
        _LeakReach ("Light Leak Reach", Range(1, 30)) = 6
        _Haze ("Soft Haze", Range(0, 1)) = 0.13
        _Length ("Streak Length", Range(1, 30)) = 20
        _Density ("Streaks Per Unit", Range(0.05, 1)) = 0.14
        _Width ("Streak Width", Range(0.05, 1)) = 0.32
        _Gaps ("Dark Gaps", Range(0, 1)) = 0.8
        _Speed ("Life Speed", Range(0, 3)) = 1
        _Drift ("Drift Along Wall", Range(0, 2)) = 0.25
        _Saturation ("Rainbow Strength", Range(0, 1)) = 1
        _White ("White Light", Range(0, 2)) = 1.2
        _FlareReach ("Hit Flare Width", Range(1, 20)) = 5
        _FlarePower ("Hit Flare Power", Range(0, 5)) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest Always   // shows over the wall cubes, even while they are visible
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Brightness, _SurgeBrightness, _Rays, _Fans, _FanSpread, _FanLength, _FanCore, _FanPrism, _LeadAccent, _CornerRadius, _Leak, _LeakReach, _Haze, _Length, _Density, _Width, _Gaps, _Speed, _Drift, _Saturation, _White, _FlareReach, _FlarePower;
            CBUFFER_END

            #define HITS 8
            float4 _Arena;        // centre x, centre z, half width x, half width z
            float4 _Hits[HITS];   // x, z, strength now

            float4 _Surge;        // start x, start z, age from 0 to 1, power
            float4 _SurgeColor;
            float _Clock;         // seconds, running faster when the light is excited
            float _Rest;          // brightness between flare-ups
            float _Reach;         // how far out the light is drawn
            float _Bursts[8];     // how hard each fan is flaring up
            float4 _Lead;         // the leading player's colour, and how strongly it shows

            struct Varyings { float4 positionCS : SV_POSITION; float2 xz : TEXCOORD0; };

            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.xz = world.xz;
                return o;
            }

            float3 Hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(0.1031, 0.1030, 0.0973));
                q += dot(q, q.yxz + 33.33);
                return frac((q.xxy + q.yzz) * q.zyx);
            }

            float Bell(float x) { return exp(-x * x); }

            // Red at the wall, a white-hot middle, then a long blue tail. u runs 0 to 1 along a streak.
            float3 Rainbow(float u, float white)
            {
                float3 c;
                c.r = 0.7 * Bell((u - 0.08) / 0.08) + 0.25 * Bell((u - 0.82) / 0.3);
                c.g = 0.12 * Bell((u - 0.12) / 0.07) + 0.12 * Bell((u - 0.55) / 0.15);   // only enough for orange and cyan edges
                c.b = 1.0 * Bell((u - 0.65) / 0.25);
                c = lerp(dot(c, 0.4).xxx, c, _Saturation);
                return c + white * Bell((u - 0.3) / 0.17);
            }

            // One set of streaks. s is the distance around the arena, d the distance out from its edge.
            float3 Streaks(float s, float d, float total, float density, float seed, float drift, float flare)
            {
                float count = max(1, round(total * density));   // a whole number, so the pattern joins up
                float time = _Clock * _Speed;
                float x = s / total * count + time * drift;
                float cell = floor(x);
                float3 sum = 0;

                for (int k = -2; k <= 2; k++)
                {
                    float id = cell + k;
                    float wrapped = id - floor(id / count) * count;
                    float3 r = Hash(float2(wrapped, seed));
                    float3 r2 = Hash(float2(wrapped, seed + 7.7));

                    // Each streak grows, fades and flickers in its own time.
                    float life = 0.5 + 0.5 * sin(time * lerp(0.5, 1.4, r.x) + r.y * 6.283);
                    float flicker = 0.88 + 0.12 * sin(time * lerp(5, 11, r2.x) + r2.y * 6.283);
                    float reach = _Length * lerp(0.4, 1.0, r.z) * lerp(0.7, 1.0, life) * (1 + flare * 0.45);
                    // Each starts a little way out, so the inner edge is ragged.
                    float u = (d - r2.z * 1.8) / reach;
                    if (u <= 0 || u >= 1) continue;

                    float lean = (r2.y - 0.5) * 0.09 * d;
                    float across = x - (id + 0.5 + (r.x - 0.5) * 0.7) - lean;
                    float width = _Width * lerp(0.35, 1.0, r2.y) * (0.22 + 2.6 * u * (1 - u));   // a blade: thin root, wide middle, pointed tip
                    float shape = Bell(across / width);

                    // A few bright ones among many faint ones.
                    float strength = lerp(0.08, 1.5, pow(r2.x, 2.5)) * lerp(0.35, 1.0, life) * flicker;
                    float along = smoothstep(0.0, 0.12, u) * pow(saturate(1 - u), 1.2);
                    sum += Rainbow(u, _White) * shape * along * (strength + flare * 0.5);
                }
                return sum;
            }

            // Smooth noise from 0 to 1.
            float Noise(float2 p)
            {
                float2 c = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(c).x, Hash(c + float2(1, 0)).x, f.x),
                            lerp(Hash(c + float2(0, 1)).x, Hash(c + float2(1, 1)).x, f.x), f.y);
            }

            // Fine threads of light fanning out from a point. Threads too thin for the screen blur away, so they don't shimmer.
            float Threads(float angle, float seed, float time, float pixelAngle)
            {
                float sum = 0, weight = 0;
                float freq = 14, amount = 1;
                for (int k = 0; k < 4; k++)
                {
                    float n = Noise(float2(angle * freq + seed * 17.3 + k * 5.1, time * (0.25 + 0.12 * k) + seed));
                    sum += lerp(0.5, n, saturate(1.5 - freq * pixelAngle * 2)) * amount;
                    weight += amount;
                    freq *= 2.4; amount *= 0.8;
                }
                return smoothstep(0.25, 0.8, sum / weight);
            }

            // One corner's light along one wall. a is the distance from the corner along the wall, o the distance outside it.
            float3 Fan(float a, float o, float wallLength, float seed, float pixel, float flare, float burst)
            {
                if (a > 0 && o <= 0) return 0;   // the arena's side of the wall
                float dist = max(length(float2(a, o)), 0.01);
                float angle = atan2(abs(o), abs(a));
                float time = _Clock * _Speed;
                float life = 0.8 + 0.2 * sin(time * 0.7 + seed * 2.4);
                // A shorter twin points the other way, past the corner.
                float full = wallLength * _FanLength * (a > 0 ? 1 : 0.4) * (1 + flare * 0.15 + burst * 0.25);
                float side = seed + (a > 0 ? 0 : 40) + (o > 0 ? 0 : 80);

                float3 sum = 0;
                for (int c = 0; c < 3; c++)
                {
                    // Red reaches further out and blue spreads wider, which leaves orange tips and blue sides.
                    float shift = (c - 1) * _FanPrism;
                    float across = angle / (_FanSpread * (1 + shift * 0.3));
                    float threads = Threads(angle * (1 - shift * 0.05), side, time, pixel / dist);
                    float tip = dist / (full * (1 - shift * 0.16) * (0.82 + 0.3 * threads));

                    // Brightest along its two sides, like a bow tie, with a soft cut-off at the tip.
                    float shape = (0.35 + 0.9 * Bell(across / 0.3) + 0.55 * Bell((across - 0.8) / 0.16)) * smoothstep(1.1, 0.85, across);
                    float ends = smoothstep(1, 0.72, tip) * (1 + 0.5 * Bell((tip - 0.75) / 0.12));
                    float glow = 0.4 + _FanCore * exp(-dist / 7);
                    float faint = 0.06 * exp(-dist / 9);   // dim threads in every direction
                    sum += (shape * ends * glow + faint) * (0.12 + threads) * float3(c == 0, c == 1, c == 2);
                }
                // Never let green lead, so the split shows as orange and blue around white.
                sum.g = min(sum.g, (sum.r + sum.b) * 0.5);

                // The leader's colour is added around the outside of the fan, past its sides and tips, where it is dark.
                // That leaves the fan itself unchanged and keeps the colour pure.
                float outAcross = angle / _FanSpread;
                float outThreads = Threads(angle, side, time, pixel / dist);
                float outTip = dist / (full * (1 + _FanPrism * 0.16) * (0.82 + 0.3 * outThreads));
                float sides = Bell((outAcross - 1.25) / 0.12) * smoothstep(1.0, 0.4, outTip);
                float tips = Bell((outTip - 1.02) / 0.09) * smoothstep(1.3, 0.8, outAcross);
                // Along a wall it stops before the middle, where it would cross the other corner's blue edge.
                if (a > 0) { sides *= smoothstep(0.42, 0.2, a / wallLength); tips = 0; }
                sum += _Lead.rgb * (sides + tips) * (0.3 + outThreads) * _Lead.w * _LeadAccent;

                sum += _FanCore * 0.35 * exp(-dist / 1.2);   // the white-hot point itself
                return sum * life * ((1 + flare * 0.6) * _Rest + burst * 1.6);
            }

            // Distance around the arena's edge. Corners count as quarter circles, so streaks fan out there.
            float AroundEdge(float2 root, float2 outward, float2 h, float corner)
            {
                float turn = atan2(abs(outward.y), abs(outward.x)) / 1.5708;   // 0 = out along x, 1 = out along z
                float quarterLength = h.x + h.y + corner;
                float q = abs(root.y) + turn * corner + (h.x - abs(root.x));   // from the middle of an x wall to the middle of a z wall
                return root.x > 0 ? (root.y > 0 ? q : 4 * quarterLength - q)
                                  : (root.y > 0 ? 2 * quarterLength - q : 2 * quarterLength + q);
            }

            // How strongly the attack surge shows here. It races both ways from its start, then fades everywhere at once.
            float SurgeAmount(float s, float total, float2 h, float corner)
            {
                float age = _Surge.z;
                if (age >= 1) return 0;
                float2 start = _Surge.xy - _Arena.xy;
                float2 out2 = h.x - abs(start.x) < h.y - abs(start.y) ? float2(1, 0) : float2(0, 1);
                float apart = abs(s - AroundEdge(start, out2, h, corner));
                apart = min(apart, total - apart) / (total * 0.5);   // 0 at the start, 1 on the far side
                float here = age - apart * 0.35;
                return smoothstep(0, 0.08, here) * pow(saturate(1 - age), 0.8);
            }

            // Soft light spilling into the arena, so its edge fades instead of cutting off. p is from the arena's middle.
            float3 LightLeak(float2 p, float2 h, float total, float corner, float pixel, float flare)
            {
                float time = _Clock * _Speed;
                float3 sum = 0;
                for (int n = 0; n < 4; n++)
                {
                    float2 toCorner = float2(n < 2 ? 1 : -1, n == 1 || n == 3 ? 1 : -1);
                    float2 q = h - p * toCorner;   // distance in from this corner's two walls
                    for (int w = 0; w < 2; w++)
                    {
                        float inside = w == 0 ? q.x : q.y, along = w == 0 ? q.y : q.x;
                        float wallLength = (w == 0 ? h.y : h.x) * 2;
                        float dist = max(length(q), 0.01);

                        // Bright at the wall with a long faint tail, strongest near the corner it comes from.
                        float near = 0.6 * exp(-inside / (_LeakReach * 0.3)), far = 0.4 * exp(-inside / _LeakReach);
                        float source = (0.35 + 0.25 * _FanCore * exp(-dist / 7)) * smoothstep(1, 0.2, along / wallLength);
                        float rays = 0.55 + 0.9 * Threads(atan2(inside, along) * 0.6, n * 2 + w + 200, time, pixel / dist);
                        float amount = source * rays * (_Rest * (1 + flare * 0.6) + _Bursts[n * 2 + w] * 1.6);

                        // White, with a hint of the leader's colour further in, or all the attacker's or winner's during a surge.
                        float2 root = w == 0 ? float2(toCorner.x * h.x, p.y) : float2(p.x, toCorner.y * h.y);
                        float2 outward = w == 0 ? float2(toCorner.x, 0) : float2(0, toCorner.y);
                        float surge = saturate(SurgeAmount(AroundEdge(root, outward, h, corner), total, h, corner) * 1.5);
                        float3 colour = near + far * lerp(1, _Lead.rgb * 1.6, saturate(_Lead.w * _LeadAccent));
                        colour = lerp(colour, (near + far) * _SurgeColor.rgb * 1.6, surge);
                        sum += colour * amount * lerp(_Brightness, max(_Brightness, _SurgeBrightness), surge);
                    }
                }
                return sum * _Leak;
            }

            // All the light at one point, for an arena with square corners. p is from the arena's middle.
            float3 Light(float2 p, float pixel)
            {
                float2 h = _Arena.zw;
                float2 root = clamp(p, -h, h);   // the nearest point on the arena's edge
                float2 outward = p - root;
                float d = length(outward);

                float corner = 0.7854 * _Length;
                float total = 4 * (h.x + h.y + corner);
                float s = AroundEdge(root, outward, h, corner);

                float flare = 0;
                for (int k = 0; k < HITS; k++)
                {
                    float2 away = root + _Arena.xy - _Hits[k].xy;
                    flare += _Hits[k].z * exp(-dot(away, away) / (_FlareReach * _FlareReach));
                }
                flare = min(flare, 1.5) * _FlarePower;

                float3 light = 0;
                if (d < 0.001)
                {
                    light = LightLeak(p, h, total, corner, pixel, flare);
                }
                else
                {
                    float surge = SurgeAmount(s, total, h, corner);
                    flare += surge * _Surge.w;

                    // Slow patches of light and dark along the edge, so streaks gather in clumps.
                    float turnAround = s / total * 6.283, t = _Clock * _Speed;
                    float clump = 0.5 + 0.22 * sin(turnAround * 7 + t * 0.21) + 0.18 * sin(turnAround * 16 - t * 0.33) + 0.14 * sin(turnAround * 29 + t * 0.47);
                    clump = lerp(1, smoothstep(0.2, 0.8, clump) * 1.4, _Gaps) + flare * 0.4;

                    if (_Rays > 0)
                        light = Streaks(s, d, total, _Density, 1, _Drift, flare)
                                 + Streaks(s, d, total, _Density * 1.9, 2, -_Drift * 1.4, flare) * 0.7
                                 + Streaks(s, d, total, _Density * 3.7, 3, _Drift * 2, flare) * 0.4;

                    light *= clump * _Rays;

                    // Every corner lights both of its walls.
                    float3 fans = 0;
                    for (int n = 0; n < 4; n++)
                    {
                        float2 toCorner = float2(n < 2 ? 1 : -1, n == 1 || n == 3 ? 1 : -1);
                        float2 q = p * toCorner - h;   // positive is outside
                        fans += Fan(-q.y, q.x, h.y * 2, n * 2 + 1, pixel, flare, _Bursts[n * 2]) + Fan(-q.x, q.y, h.x * 2, n * 2 + 2, pixel, flare, _Bursts[n * 2 + 1]);
                    }
                    light += fans * _Fans;
                    light *= smoothstep(_Reach, _Reach * 0.75, max(abs(outward.x), abs(outward.y)));   // no cut-off tips

                    // Soft red and blue glow behind the streaks. Barely any white, which would look like gray fog this dim.
                    float u = d / (_Length * 0.6);
                    light += Rainbow(u, 0.15) * smoothstep(0, 0.2, u) * pow(saturate(1 - u), 1.5) * _Haze * (1 + flare) * clump;

                    // The surge turns the white streaks the attacker's colour, keeping a little white in the hottest parts.
                    float strength = max(light.r, max(light.g, light.b));
                    light = lerp(light, strength * (_SurgeColor.rgb * 1.6 + 0.06), saturate(surge * 1.5));

                    // A slow pulse that travels around the arena, like breathing.
                    float breath = 1 + 0.25 * sin(s / total * 6.283 * 2 - _Clock * _Speed * 1.1);
                    // Surges have their own brightness, so the resting light can be faint without weakening them.
                    float brightness = lerp(_Brightness, max(_Brightness, _SurgeBrightness), saturate(surge * 1.5));
                    light *= breath * brightness;
                }
                return light;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 h = _Arena.zw;
                float2 p = i.xz - _Arena.xy;
                float pixel = length(fwidth(i.xz));
                float3 light = Light(p, pixel);

                // Round the arena's corners: the sliver between the curve and the square corner gets the light from just outside.
                float2 inside = h - abs(p);
                float past = length(max(_CornerRadius - inside, 0)) - _CornerRadius;   // how far beyond the curve
                float sliver = saturate(past / pixel + 0.5);
                if (sliver > 0 && min(inside.x, inside.y) > 0 && max(inside.x, inside.y) < _CornerRadius)
                {
                    float2 out2 = inside.x < inside.y ? float2(p.x > 0 ? 1 : -1, 0) : float2(0, p.y > 0 ? 1 : -1);
                    float2 moved = p + out2 * (min(inside.x, inside.y) + max(past, 0) + 0.01);
                    light = lerp(light, Light(moved, pixel), sliver);
                }
                return half4(light, 0);
            }
            ENDHLSL
        }
    }
}
