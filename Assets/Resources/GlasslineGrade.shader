Shader "NightShift/Glassline Grade"
{
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        Pass
        {
            Name "Grade"
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Grade
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

            TEXTURE2D_X(_GlasslineSource);
            int _GlasslineLook;
            float4 _GlasslineViewport;

            float3 Sample(int2 p)
            {
                int2 hi = max(0, int2(_GlasslineViewport.xy) - 1);
                return max(0, LOAD_TEXTURE2D_X(_GlasslineSource, clamp(p, int2(0, 0), hi)).rgb);
            }

            float Value(float3 color)
            {
                return dot(color, float3(.2126, .7152, .0722));
            }

            float3 SoftHighlights(float3 c)
            {
                return c * smoothstep(.20, .86, Value(c));
            }

            float3 Prism(int2 p)
            {
                float3 c = Sample(p);
                int radius = max(2, (int)(_GlasslineViewport.y / 240));
                float3 scatter = SoftHighlights(Sample(p + int2(radius, 0))) + SoftHighlights(Sample(p - int2(radius, 0)));
                scatter += SoftHighlights(Sample(p + int2(0, radius))) + SoftHighlights(Sample(p - int2(0, radius)));
                float l = Value(c);
                float warm = saturate(c.r - c.b);
                float3 color = c * float3(1.016 + warm * .038, 1.012, 1.022);
                color += scatter * float3(.044, .025, .015);
                color += float3(.0034, .0063, .0097) * (1 - smoothstep(.01, .28, l));
                return color / (1 + max(0, l - .62) * .10);
            }

            float3 Halide(int2 p, float2 uv)
            {
                float3 c = Sample(p);
                float l = Value(c);
                float s = smoothstep(.045, .88, sqrt(l));
                float3 duotone = lerp(float3(.019,.027,.043), float3(.96,.82,.63), s * s);
                float warm = smoothstep(.065, .34, c.r-c.b);
                float3 color = lerp(duotone, c * float3(1.08,.98,.90), .21 + warm*.46);
                float grain = frac(52.9829189 * frac(dot(float2(p), float2(.06711056,.00583715)))) - .5;
                float edge = dot(uv-.5,uv-.5);
                return (color + grain * .008) * (1 - smoothstep(.11,.53,edge) * .18);
            }

            float Ordered(int2 p)
            {
                uint x = (uint)p.x & 7u;
                uint y = (uint)p.y & 7u;
                uint a = x ^ y;
                uint n = ((a & 1u) << 5) | ((y & 1u) << 4) | ((a & 2u) << 2) |
                         ((y & 2u) << 1) | ((a & 4u) >> 1) | ((y & 4u) >> 2);
                return (float(n) + .5) * (1.0 / 64.0) - .5;
            }

            float3 Raster(int2 p, int mode)
            {
                float rows = mode == 5 ? 310 : mode == 4 ? 370 : 440;
                int stride = max(2, (int)round(_GlasslineViewport.y / rows));
                int2 tile = int2(floor(float2(p) * rcp((float)stride)));
                int2 center = tile * stride + (stride >> 1);
                float3 c = Sample(center);
                float3 perceptual = sqrt(saturate(c));
                float l = Value(perceptual);
                float dither = Ordered(tile);
                float levels = mode == 5 ? 19 : mode == 4 ? 24 : 32;
                float ramp = saturate(floor(l * levels + dither * .69 + .5) * rcp(levels));
                float3 chroma = perceptual - l;
                float vivid = smoothstep(.045,.35,max(abs(chroma.r),max(abs(chroma.g),abs(chroma.b))));
                // Keep subtle colour. Moonlit blue, moss green and sodium haze live in small chroma that a hard
                // quantiser rounds to grey; only strong colours take the stepped, printed look.
                float3 pigment = lerp(chroma * 1.2, lerp(floor(chroma * 40 + .5) * .025, chroma, .78), vivid);
                float3 grade = ramp + pigment * lerp(.91,1.09,vivid);

                if (mode == 4)
                {
                    // Luminous dispatch colours against a violet-blue street and green mids.
                    grade += lerp(float3(.025,.005,.049),float3(.004,.037,.029),smoothstep(.1,.58,l)) * (1-l);
                    float row = (float)(tile.y & 1) * .012;
                    grade -= row * smoothstep(.04,.35,l) * (1-vivid*.7);
                }
                else if (mode == 5)
                {
                    float neighbor = sqrt(saturate(Value(Sample(center + int2(stride,stride)))));
                    float ink = smoothstep(.085,.32,l-neighbor);
                    grade = grade * float3(1.043,.997,.929) + float3(.016,.023,.037) * (1-l);
                    grade *= 1 - ink * .15 * (1-vivid*.58);
                }
                else
                {
                    float warm = smoothstep(.02,.3,perceptual.r-perceptual.b);
                    grade += lerp(float3(.007,.013,.022),float3(.03,.016,.009),warm) * (1-l);
                    grade = lerp(grade,perceptual,vivid*.22);
                }
                grade = max(0,grade);
                // Preserve bright practical lights and their hue above display white.
                return grade * grade + max(c - 1,0);
            }


            // ---------------------------------------------------------------- VESPER: the Night Shift pixel look
            // 640x360-class pixels (whole-number stride), a 4-tap tile average so the image doesn't shimmer, halos built
            // inside the pixel grid around practical lights, shadows that sit in ink navy instead of black, then the
            // Vesper Core palette (ink navy, wet teal, signal magenta, sodium, violet, sign green, paper) with ordered
            // dither between the two nearest colours. Dawn pink and gold join the palette only during the Dawn Wave.
            float _GlasslineDawn;
            static const int PaletteSize = 35;
            static const float3 Palette[37] = {
                float3(0.0196,0.0235,0.0510), float3(0.0431,0.0588,0.1333), float3(0.0510,0.0745,0.1882), float3(0.0824,0.1137,0.2745),
                float3(0.1216,0.1686,0.3686), float3(0.1725,0.2314,0.4549), float3(0.2549,0.3137,0.5412), float3(0.3647,0.4196,0.6353),
                float3(0.5216,0.5647,0.7412), float3(0.7373,0.7647,0.8745),
                float3(0.0392,0.1373,0.1608), float3(0.0627,0.2196,0.2275), float3(0.0902,0.3412,0.3529), float3(0.1294,0.5216,0.4980),
                float3(0.1686,0.7020,0.6510), float3(0.4745,0.8902,0.8235),
                float3(0.1490,0.0627,0.1647), float3(0.2902,0.0824,0.2627), float3(0.5176,0.1255,0.3529), float3(0.7608,0.2000,0.4314),
                float3(0.9098,0.2745,0.4863), float3(1.0000,0.5529,0.6941),
                float3(0.1647,0.0824,0.0353), float3(0.3333,0.1569,0.0706), float3(0.5765,0.2745,0.1098), float3(0.8118,0.4784,0.2157),
                float3(0.9490,0.6510,0.3529), float3(1.0000,0.8157,0.5608),
                float3(0.1765,0.1216,0.3216), float3(0.3569,0.2706,0.5882), float3(0.6118,0.5020,0.9333),
                float3(0.0588,0.1882,0.1255), float3(0.1373,0.4784,0.2784), float3(0.4353,0.8627,0.5255),
                float3(0.9451,0.9255,0.8784),
                float3(1.0000,0.5608,0.6392), float3(1.0000,0.7843,0.3412) };
            static const int2 Ring1[8] = { int2(1,1), int2(0,1), int2(-1,1), int2(-1,0), int2(-1,-1), int2(0,-1), int2(1,-1), int2(1,0) };
            static const int2 Ring2[8] = { int2(-1,3), int2(-2,1), int2(-3,-1), int2(-1,-2), int2(1,-3), int2(2,-1), int2(3,1), int2(1,2) };
            static const int2 Ring3[8] = { int2(-5,-2), int2(-1,-5), int2(2,-5), int2(5,-1), int2(5,2), int2(1,5), int2(-2,5), int2(-5,1) };
            static const float Bayer4[16] = { 0,8,2,10, 12,4,14,6, 3,11,1,9, 15,7,13,5 };

            float3 Vesper(int2 p)
            {
                int stride = max(2, (int)round(_GlasslineViewport.y / 360.0));
                int2 tile = int2(floor(float2(p) * rcp((float)stride)));
                int2 origin = tile * stride;
                int o1 = stride >> 2, o2 = stride - 1 - (stride >> 2);
                float3 avg = (Sample(origin + int2(o1,o1)) + Sample(origin + int2(o2,o1)) + Sample(origin + int2(o1,o2)) + Sample(origin + int2(o2,o2))) * .25;
                float3 col = sqrt(min(avg, 4));
                // halos: one tap per neighbouring tile, three rings
                float3 halo = 0;
                int half_ = stride >> 1;
                [unroll] for (int i = 0; i < 8; i++)
                {
                    halo += max(sqrt(min(Sample((tile + Ring1[i]) * stride + half_), 4)) - .7, 0) * (1.8 * .085);
                    halo += max(sqrt(min(Sample((tile + Ring2[i]) * stride + half_), 4)) - .7, 0) * (1.8 * .040);
                    halo += max(sqrt(min(Sample((tile + Ring3[i]) * stride + half_), 4)) - .7, 0) * (1.8 * .016);
                }
                float3 pc = col + halo * .55;
                float l = Value(pc);
                float3 chroma = pc - l;
                float satk = (1.18 + .35 * saturate((l - .25) * 2)) * (.35 + .65 * saturate((l - .04) / .3));
                pc = l + chroma * satk;
                pc = (pc - .5) * 1.06 + .5;
                pc += float3(.051, .075, .188) * (1 - saturate(l * 2.2)) * .55;
                pc = clamp(pc, 0, 1.4);
                // the two nearest palette colours (weighted for perception), then ordered dither between them
                const float3 W = float3(.86, 1, .74);
                int count = _GlasslineDawn > .5 ? PaletteSize + 2 : PaletteSize;
                float d1 = 1e9, d2 = 1e9; int i1 = 0, i2 = 0;
                for (int k = 0; k < 37; k++)
                {
                    if (k >= count) break;
                    float3 dv = (pc - Palette[k]) * W; float d = dot(dv, dv);
                    if (d < d1) { d2 = d1; i2 = i1; d1 = d; i1 = k; }
                    else if (d < d2) { d2 = d; i2 = k; }
                }
                float3 c1 = Palette[i1], c2 = Palette[i2], seg = c2 - c1;
                float t = saturate(dot(pc - c1, seg) / max(dot(seg, seg), 1e-6));
                uint bx = (uint)tile.x & 3u, by = (uint)tile.y & 3u;
                float threshold = .22 + .56 * (Bayer4[by * 4 + bx] + .5) / 16.0;
                float3 outc = t > threshold ? c2 : c1;
                // practical lights stay hot
                if (Value(col) > .93) outc = max(outc, saturate(pc));
                return outc * outc;
            }

            // ---------------------------------------------------------------- INKED: the printed night (after the Astra study)
            // Contours where depth jumps (weighted to the far side so wires and rails stay legible), a gentle local-contrast
            // lift, paper tooth, a light edge where something stands in front of a brighter field, and a little extra colour.
            // Contours thin out with distance but carry much further than a walking scene would: the player reads the road
            // ahead by its silhouettes.
            float Eye(int2 p)
            {
                int2 hi = max(0, int2(_GlasslineViewport.xy) - 1);
                return LinearEyeDepth(LoadCameraDepth(clamp(p, int2(0, 0), hi)), _ZBufferParams);
            }
            float3 Inked(int2 p)
            {
                float3 c = Sample(p);
                float d = Eye(p);
                int s = max(1, (int)round(_GlasslineViewport.y / 960));
                float4 depths = float4(Eye(p - int2(s, 0)), Eye(p + int2(s, 0)), Eye(p - int2(0, s)), Eye(p + int2(0, s)));
                float4 delta = (depths - d) / max(.3, d);
                float2 jumps = abs(delta.xz + delta.yw);
                float weight = smoothstep(.003, .027, max(jumps.x, jumps.y));
                float back = saturate(-min(min(delta.x, delta.y), min(delta.z, delta.w)) * 53);
                float front = saturate(max(delta.y, delta.z) * 53);
                float ink = weight * (.49 + .51 * back) * (1 - smoothstep(60, 320, d) * .78);
                float grain = InterleavedGradientNoise(float2(p), 0);
                int r = max(1, (int)round(1.4 * s));
                float3 nb = (Sample(p - int2(r, 0)) + Sample(p + int2(r, 0)) + Sample(p - int2(0, r)) + Sample(p + int2(0, r))) * .25;
                float3 local = c - nb;
                c += clamp(local * .34, -c * .4, c * .4);
                float lum = dot(c, float3(.25, .64, .11));
                float sparkle = smoothstep(.61, .92, grain) * weight * front;
                c += .62 * sparkle * min(.8, nb * .29 + c * .78);
                c *= 1 - ink * .78 * (1 - smoothstep(.21, 1.2, lum));
                c *= 1 + (grain - .5) * .16;
                c *= lerp(.82, 1.22, smoothstep(.012, .28, lum));
                c = max(0, lerp(dot(c, float3(.26, .66, .08)).xxx, c, 1.12));
                return c;
            }

            // ---------------------------------------------------------------- RAIN ON THE LENS (v9)
            // Water on the glass in front of the camera. Two kinds of drop, all procedural and our own:
            //  · beads that land, sit and slowly evaporate (a sparse jittered grid; each bead lives 6 to 14 s)
            //  · runners that slide down in stop-start jerks, wander a little, and leave a trail of tiny beads behind
            // Each drop is a small lens: it refracts a flipped, magnified view of what's behind it, with a dark meniscus
            // rim and a pin highlight. _GlasslineDrops (0..1) is the amount of water on the glass.
            float _GlasslineDrops, _GlasslineTime;
            float Hash12(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
            float2 Hash22(float2 p) { return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453); }

            // returns xy: refraction offset (uv units), z: drop coverage
            float3 Bead(float2 uv, float aspect, float scale, float t, float seed)
            {
                float2 g = float2(uv.x * aspect, uv.y) * scale;
                float2 id = floor(g); float2 f = frac(g) - .5;
                float n = Hash12(id + seed);
                float period = 6 + n * 8, life = frac(t / period + n);
                float alive = step(.74, Hash12(id * 1.7 + seed + floor(t / period + n))) * smoothstep(0, .02, life) * smoothstep(1, .55, life);
                float2 c = (Hash22(id + seed) - .5) * .55;
                float r = (.07 + .26 * pow(Hash12(id + seed + 3.1), 2)) * lerp(1, .55, life);   // mostly small, a few big   // shrink as it evaporates
                float2 d = f - c; d.y *= 1.12;
                float dist = length(d);
                float m = smoothstep(r, r * .7, dist) * alive;
                return float3(-d / scale * 2.6 * m / float2(aspect, 1), m);
            }
            float3 Runner(float2 uv, float aspect, float t, float columns, float seed)
            {
                float x = uv.x * aspect * columns; float col = floor(x); float fx = frac(x) - .5;
                float s = Hash12(float2(col, seed));
                if (s < .45) return 0;
                float speed = .035 + .06 * Hash12(float2(col, seed + 1));
                float ph = t * speed + s * 7;
                float cyc = frac(ph); float cycId = floor(ph);
                // stop-start: the drop gathers, lets go, catches on the glass again
                float jerk = cyc + .045 * sin(cyc * 38 + s * 9);
                float y = 1.15 - jerk * 1.45;
                float wob = .18 * sin(uv.y * 14 + s * 11 + cycId) + .08 * sin(uv.y * 37 + s * 3);
                float2 d = float2((fx - wob) / columns, uv.y - y);   // x in aspect-corrected units
                float r = .010 + .006 * Hash12(float2(col, cycId));
                float dist = length(float2(d.x * 1.0, d.y * .75));
                float m = smoothstep(r, r * .65, dist);
                // the trail: tiny beads strung out above the runner, fading with distance
                float above = uv.y - y;
                float tr = step(0, above) * smoothstep(.28, 0, above) * smoothstep(.06, .015, abs(d.x) * columns);
                float bead = frac(uv.y * 72 + s * 5); float bd = length(float2(d.x * columns * 3.0, (bead - .5) * .6));
                float tm = tr * smoothstep(.22, .12, bd) * step(.4, Hash12(float2(col, floor(uv.y * 72))));
                float2 off = -d * 1.9 * m + -float2(d.x, (bead - .5) / 72) * .9 * tm;
                return float3(off / float2(aspect, 1), saturate(m + tm * .7));
            }

            float4 Grade(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                int2 p=int2(input.positionCS.xy);
                float2 uv = input.positionCS.xy * _GlasslineViewport.zw;
                float rim = 0, glint = 0;
                [branch] if (_GlasslineDrops > .001)
                {
                    float2 suv = float2(uv.x, 1 - uv.y);           // up is up
                    float aspect = _GlasslineViewport.x * _GlasslineViewport.w;
                    float t = _GlasslineTime;
                    float3 a = Bead(suv, aspect, 9, t, 0);
                    float3 b = Bead(suv, aspect, 16, t * 1.1, 17.3);
                    float3 r1 = Runner(suv, aspect, t, 5, 3.7);
                    float3 r2 = Runner(suv, aspect, t * .8, 3, 9.1);
                    float k = _GlasslineDrops;
                    // beads thin out as the glass dries: only the bigger, longer-lived ones remain at low amounts
                    a *= step(1 - k, Hash12(floor(float2(suv.x * aspect, suv.y) * 9)) * .9 + .1);
                    b *= step(1 - k * .8, Hash12(floor(float2(suv.x * aspect, suv.y) * 16) + 17.3));
                    r1 *= saturate(k * 1.4); r2 *= saturate(k * 1.2);
                    float3 w = a + b + r1 + r2;
                    float2 off = float2(w.x, -w.y);                 // back to screen-space y
                    p = int2(clamp(float2(p) + off * _GlasslineViewport.xy, 0, _GlasslineViewport.xy - 1));
                    rim = saturate(w.z) * (1 - saturate(w.z * 1.6 - .5));
                    glint = smoothstep(.85, 1, saturate(w.z)) * saturate(dot(normalize(off + 1e-5), float2(-.6, .8)));
                }
                float3 c;
                [branch] if (_GlasslineLook == 0) c = Sample(p);
                else if (_GlasslineLook == 1) c = Prism(p);
                else if (_GlasslineLook == 2) c = Halide(p,uv);
                else if (_GlasslineLook == 6) c = Vesper(p);
                else if (_GlasslineLook == 7) c = Inked(p);
                else c = Raster(p,_GlasslineLook);
                c = c * (1 - rim * .16) + glint * .08 * (.3 + Value(c));
                return float4(max(0,c), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
