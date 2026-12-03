Shader "RoomMVP/Stylized Title Backdrop"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _TimeSec ("Time", Float) = 0
        _Palette ("Palette Mix", Float) = 0
        _Parallax ("Parallax", Vector) = (0,0,0,0)
        _Fusion ("Fusion", Float) = 0
        _Materialize ("Materialize", Float) = 0
        _HoverGlow ("Hover Glow", Float) = 0
        _ProjPos ("Projector UV", Vector) = (0.373, 0.474, 0, 0)
        _FrameCenter ("Frame Center UV", Vector) = (0.550, 0.585, 0, 0)
        _WallCenter ("Wall Center UV", Vector) = (0.835, 0.604, 0, 0)
        _DeskSpot ("Desk Spot UV", Vector) = (0.610, 0.170, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                fixed4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            fixed4 _Color;
            float _TimeSec;
            float _Palette;
            float4 _Parallax;
            float _Fusion;
            float _Materialize;
            float _HoverGlow;
            float4 _ProjPos;
            float4 _FrameCenter;
            float4 _WallCenter;
            float4 _DeskSpot;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color * _Color;
                return o;
            }

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float cross2(float2 a, float2 b)
            {
                return a.x * b.y - a.y * b.x;
            }

            float pointInQuad(float2 p, float2 a, float2 b, float2 c, float2 d)
            {
                float s0 = cross2(b - a, p - a);
                float s1 = cross2(c - b, p - b);
                float s2 = cross2(d - c, p - c);
                float s3 = cross2(a - d, p - d);
                float inside = step(0.0, s0) * step(0.0, s1) * step(0.0, s2) * step(0.0, s3);
                float insideRev = step(s0, 0.0) * step(s1, 0.0) * step(s2, 0.0) * step(s3, 0.0);
                return max(inside, insideRev);
            }

            float sdSegment(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a, ba = b - a;
                float h = saturate(dot(pa, ba) / max(dot(ba, ba), 1e-5));
                return length(pa - ba * h);
            }

            float sdQuadEdge(float2 p, float2 a, float2 b, float2 c, float2 d)
            {
                float e = sdSegment(p, a, b);
                e = min(e, sdSegment(p, b, c));
                e = min(e, sdSegment(p, c, d));
                e = min(e, sdSegment(p, d, a));
                return e;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // Aspect-corrected logical coordinates: uv in [0,1], px in [0,960] x [0,540] (y=0 bottom, y=540 top)
                float2 uv = i.uv;
                float2 p = float2(uv.x * 960.0, (1.0 - uv.y) * 540.0); // Match canvas top-down coordinates (0..960, 0..540)
                float px = _Parallax.x * 15.0;
                float py = _Parallax.y * 9.0;
                float moon = saturate(_Palette);

                // 1. Deep nocturnal twilight / dusk gradient
                float3 skyTop = lerp(float3(0.039, 0.063, 0.110), float3(0.031, 0.067, 0.110), moon);
                float3 skyMid = lerp(float3(0.086, 0.125, 0.196), float3(0.071, 0.133, 0.204), moon);
                float3 skyBot = lerp(float3(0.047, 0.063, 0.094), float3(0.035, 0.067, 0.106), moon);
                float diag = saturate(uv.x * 0.48 + (1.0 - uv.y) * 0.52);
                float3 col = diag < 0.52
                    ? lerp(skyTop, skyMid, diag / 0.52)
                    : lerp(skyMid, skyBot, (diag - 0.52) / 0.48);

                // Painterly dusk atmosphere wash
                float2 washPos = float2(435.0 + px * 0.2, 215.0 + py * 0.2);
                float dWash = length((p - washPos) / float2(520.0, 380.0));
                float3 washA = lerp(float3(0.92, 0.66, 0.45), float3(0.50, 0.72, 0.88), moon);
                float3 washB = lerp(float3(0.51, 0.38, 0.46), float3(0.28, 0.42, 0.60), moon);
                col += washA * (1.0 - smoothstep(0.0, 0.95, dWash)) * 0.145;
                col += washB * (1.0 - smoothstep(0.2, 1.05, dWash)) * 0.075;

                // 2. Celestial Memory Astrolabe behind the floating stage
                float2 astroC = float2(540.0 + px * 0.95, 228.0 + py * 0.85);
                float2 ap = p - astroC;
                float ar = length(ap);
                float ang = atan2(ap.y, ap.x);
                float3 astroCol = lerp(float3(0.96, 0.81, 0.53), float3(0.64, 0.84, 0.96), moon);
                float astroAlpha = 0.11 + _Fusion * 0.16;

                // Outer dashed circle (r = 178)
                float outerRing = 1.0 - smoothstep(0.6, 1.6, abs(ar - 178.0));
                float dashMask = step(0.45, frac((ang + _TimeSec * 0.05) * 18.0));
                col = lerp(col, astroCol, outerRing * dashMask * astroAlpha);

                // Inner solid ring (r = 146) + 12 star ticks
                float innerRing = 1.0 - smoothstep(0.5, 1.4, abs(ar - 146.0));
                float tickSector = abs(frac((ang - _TimeSec * 0.035) * (12.0 / 6.2831853) + 0.5) - 0.5);
                float tickMask = (1.0 - smoothstep(0.008, 0.020, tickSector)) * step(139.0, ar) * step(ar, 151.0);
                col = lerp(col, astroCol, saturate(innerRing + tickMask * 0.85) * astroAlpha);

                // 3. Tall Arched Sanctuary Window (mid-left back wall)
                float wx = 330.0 + px * 0.24;
                float wy = 42.0 + py * 0.20;
                float ww = 128.0;
                float wh = 262.0;
                float2 archCenter = float2(wx + ww * 0.5, wy + ww * 0.5);

                // Window ambient glow bloom
                float winDist = length((p - float2(wx + ww * 0.5, wy + wh * 0.45)) / float2(220.0, 210.0));
                float3 winTopCol = lerp(float3(0.96, 0.77, 0.53), float3(0.58, 0.83, 0.94), moon);
                float3 winMidCol = lerp(float3(0.93, 0.60, 0.46), float3(0.85, 0.78, 0.90), moon);
                float3 winBotCol = lerp(float3(0.50, 0.62, 0.81), float3(0.97, 0.85, 0.71), moon);
                col += winTopCol * (1.0 - smoothstep(0.0, 0.68, winDist)) * 0.16;
                col += winMidCol * (1.0 - smoothstep(0.15, 0.98, winDist)) * 0.11;

                // Arched window glass mask
                float inRect = step(wx, p.x) * step(p.x, wx + ww) * step(wy + ww * 0.5, p.y) * step(p.y, wy + wh);
                float inArch = step(length(p - archCenter), ww * 0.5) * step(p.y, wy + ww * 0.5);
                float inWin = saturate(inRect + inArch);
                if (inWin > 0.001)
                {
                    float wt = saturate((p.y - wy) / wh);
                    float3 wCol = wt < 0.55
                        ? lerp(winTopCol, winMidCol, wt / 0.55)
                        : lerp(winMidCol, winBotCol, (wt - 0.55) / 0.45);
                    float wAlpha = lerp(0.45, 0.18, wt);
                    col = lerp(col, wCol, wAlpha * inWin);

                    // Mullions
                    float mullion = 0.0;
                    mullion = max(mullion, 1.0 - smoothstep(1.2, 2.2, abs(p.x - (wx + ww * 0.5))));
                    mullion = max(mullion, 1.0 - smoothstep(1.2, 2.2, abs(p.y - (wy + 108.0))));
                    mullion = max(mullion, 1.0 - smoothstep(1.2, 2.2, abs(p.y - (wy + 188.0))));
                    col = lerp(col, float3(0.07, 0.10, 0.16), mullion * 0.76 * inWin);
                }

                // Swaying translucent gauze curtains on both sides of the arched window (soft feathered top & bottom)
                float cy = saturate((p.y - (wy - 8.0)) / (wh + 46.0));
                float inCurtainY = smoothstep(wy - 10.0, wy + 22.0, p.y) * (1.0 - smoothstep(wy + wh - 18.0, wy + wh + 38.0, p.y));
                float sway = sin(_TimeSec * 0.75 + cy * 2.2) * 10.0 * cy;
                float leftEdge = (wx - 8.0) + 44.0 - 11.0 * sin(cy * 3.14159) + sway;
                float rightEdge = (wx + ww + 8.0) - 44.0 + 11.0 * sin(cy * 3.14159) - sway * 0.9;
                float cLeft = smoothstep(wx - 16.0, wx - 2.0, p.x) * (1.0 - smoothstep(leftEdge - 18.0, leftEdge + 2.0, p.x));
                float cRight = (1.0 - smoothstep(wx + ww + 2.0, wx + ww + 16.0, p.x)) * smoothstep(rightEdge - 2.0, rightEdge + 18.0, p.x);
                float fold = 0.72 + 0.28 * sin((p.x - wx) * 0.28 + cy * 3.0 + _TimeSec * 0.8);
                float3 curtCol = lerp(float3(1.0, 0.86, 0.65), float3(0.74, 0.85, 0.94), moon);
                float curtAlpha = (cLeft + cRight) * inCurtainY * (1.0 - cy * 0.45) * fold * 0.16;
                col = lerp(col, curtCol, saturate(curtAlpha));

                // 4. Right plaster wall depth plane
                float cornerX = 678.0 + px * 0.22;
                float rightWallMask = smoothstep(cornerX - 2.0, cornerX + 2.0, p.x) * (1.0 - smoothstep(392.0 + py * 0.25, 420.0 + py * 0.25, p.y));
                float3 rwCol = lerp(lerp(float3(0.094, 0.118, 0.173), float3(0.078, 0.133, 0.204), moon), float3(0.031, 0.047, 0.078), saturate((p.x - cornerX) / 280.0));
                col = lerp(col, rwCol, rightWallMask * 0.60);

                // 5. Warm sunrise completion bloom across room
                float roomBloom = max(_Fusion * 0.18, _Materialize * 0.24);
                if (roomBloom > 0.001)
                {
                    float2 bc = float2(760.0 + px * 0.3, 245.0 + py * 0.3);
                    float bd = length((p - bc) / float2(560.0, 420.0));
                    col += float3(1.0, 0.85, 0.56) * (1.0 - smoothstep(0.0, 0.9, bd)) * roomBloom;
                    col += float3(0.95, 0.65, 0.46) * (1.0 - smoothstep(0.25, 1.0, bd)) * roomBloom * 0.42;
                }

                // 6. Right Illuminated Projection Window (trapezoid) + soft halo + cast shadow border
                float2 wCx = float2(802.0 + px * 0.30, 214.0 + py * 0.30);
                float2 wTL = wCx + float2(-98.0, -102.0);
                float2 wTR = wCx + float2(108.0, -118.0);
                float2 wBR = wCx + float2(108.0, 114.0);
                float2 wBL = wCx + float2(-98.0, 96.0);

                // Outer dreamy wall spill halo
                float wallHaloDist = length((p - wCx) / float2(195.0, 185.0));
                float3 wallHaloCol = lerp(float3(1.0, 0.89, 0.65), float3(0.85, 0.93, 1.0), moon);
                col += wallHaloCol * (1.0 - smoothstep(0.1, 1.0, wallHaloDist)) * (0.32 + _Fusion * 0.14);

                float inWall = pointInQuad(p, wTL, wTR, wBR, wBL);
                float edgeDist = sdQuadEdge(p, wTL, wTR, wBR, wBL);
                if (inWall > 0.5)
                {
                    float wr = saturate(length((p - (wCx + float2(-8.0, 0.0))) / float2(152.0, 152.0)));
                    float3 wCenterCol = lerp(float3(1.0, 0.95, 0.83), float3(0.96, 0.97, 1.0), moon);
                    float3 wMidCol = lerp(float3(0.93, 0.82, 0.64), float3(0.79, 0.86, 0.94), moon);
                    float3 wEdgeCol = lerp(float3(0.86, 0.70, 0.48), float3(0.70, 0.81, 0.91), moon);
                    float3 wLight = wr < 0.76 ? lerp(wCenterCol, wMidCol, wr / 0.76) : lerp(wMidCol, wEdgeCol, (wr - 0.76) / 0.24);
                    col = lerp(col, wLight, 0.88);
                }

                // Cast dark shadow border of the floating brass star-frame on wall
                float frameBorder = 1.0 - smoothstep(2.4, 5.2, edgeDist);
                float3 borderCol = lerp(float3(0.094, 0.071, 0.059), float3(0.055, 0.094, 0.149), moon);
                col = lerp(col, borderCol, frameBorder * 0.68);

                // 7. Silky Volumetric Light Ribbon from Antique Lantern Lens to Wall
                float2 lens = float2(358.0 + px * 0.62, 284.0 + py * 0.55);
                if (p.x > lens.x - 2.0 && p.x < wTR.x + 16.0)
                {
                    float tBeam = saturate((p.x - lens.x) / max(wCx.x + 80.0 - lens.x, 1.0));
                    float topY = lerp(lens.y - 5.0, wTL.y - 16.0, tBeam);
                    float botY = lerp(lens.y + 5.0, wBL.y + 16.0, tBeam);
                    float inCone = smoothstep(topY - 12.0, topY + 12.0, p.y) * (1.0 - smoothstep(botY - 12.0, botY + 12.0, p.y));
                    float boost = 1.0 + _Fusion * 0.35 + _HoverGlow * 0.22;
                    float falloff = pow(1.0 - tBeam, 1.45);
                    float3 beamCol = lerp(float3(1.0, 0.88, 0.64), float3(0.84, 0.94, 1.0), moon);

                    // Soft volumetric shafts inside cone
                    float rayAngle = (p.y - lens.y) / max(p.x - lens.x, 18.0);
                    float shafts = 0.78 + 0.22 * sin(rayAngle * 14.0 + _TimeSec * 0.25);
                    col += beamCol * inCone * falloff * shafts * 0.30 * boost;
                }

                // 8. Foreground Sanctuary Study Desk + Golden Materialization Light Pool
                float deskY = 416.0 + py * 0.52;
                float deskL = 336.0 + px * 0.62;
                float deskTopY = lerp(deskY, deskY - 8.0, saturate((p.x - deskL) / 620.0));
                float deskLeftX = lerp(deskL + 42.0, deskL - 32.0, saturate((p.y - deskY) / 130.0));
                float inDesk = smoothstep(deskLeftX - 1.5, deskLeftX + 1.5, p.x) * smoothstep(deskTopY - 1.2, deskTopY + 1.2, p.y);
                if (inDesk > 0.001)
                {
                    float dt = saturate((p.y - deskTopY) / 130.0);
                    float3 dTop = lerp(float3(0.141, 0.118, 0.106), float3(0.090, 0.133, 0.188), moon);
                    float3 dBot = lerp(float3(0.059, 0.051, 0.047), float3(0.039, 0.063, 0.094), moon);
                    float3 deskCol = lerp(dTop, dBot, dt);
                    col = lerp(col, deskCol, inDesk);

                    // Desk top edge rim highlight
                    float rim = (1.0 - smoothstep(0.0, 2.2, abs(p.y - deskTopY))) * step(deskLeftX, p.x);
                    float3 rimCol = lerp(float3(0.96, 0.81, 0.54), float3(0.69, 0.85, 0.96), moon);
                    col = lerp(col, rimCol, rim * 0.28);

                    // Golden light pool beneath desk manifestation spot
                    float2 spot = float2(586.0 + px * 0.80, 466.0 + py * 0.58);
                    float sd = length((p - spot) / float2(130.0, 52.0));
                    col += float3(0.98, 0.85, 0.58) * (1.0 - smoothstep(0.0, 1.0, sd)) * (0.14 + _Materialize * 0.34) * inDesk;
                }

                // 9. Left Editorial Legibility Veil & Soft Cinematic Vignette
                float leftVeil = 1.0 - smoothstep(0.0, 340.0, p.x);
                col = lerp(col, float3(0.024, 0.039, 0.071), leftVeil * leftVeil * 0.72);

                float vigDist = length((uv - float2(0.54, 0.52)) * float2(1.42, 1.25));
                float vig = smoothstep(0.45, 1.08, vigDist);
                col *= (1.0 - vig * 0.50);

                // 10. Subtle Film / Watercolor Grain
                float grain = (hash21(floor(p * 0.5) + floor(_TimeSec * 8.0) * 0.13) - 0.5) * 0.018;
                col = saturate(col + grain);

                #ifndef UNITY_COLORSPACE_GAMMA
                    col = GammaToLinearSpace(col);
                #endif

                return fixed4(col, i.color.a);
            }
            ENDCG
        }
    }
}
