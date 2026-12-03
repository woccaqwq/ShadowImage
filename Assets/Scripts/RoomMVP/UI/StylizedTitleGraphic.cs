using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class StylizedTitleGraphic : MaskableGraphic
{
    public const float LogicalWidth = 960f;
    public const float LogicalHeight = 540f;

    public struct PieceState
    {
        public int id;
        public string shape;
        public float startU, startV, startYaw, startPitch;
        public float targetU, targetV;
        public float u, v, yaw, pitch;
        public bool snapped;
        public float flash;
        public float alignStart, alignEnd;
    }

    public struct DustMote
    {
        public float x, y, r, vx, vy, alpha, phase;
        public bool bokeh;
    }

    public struct Firefly
    {
        public float offset, arcBias, speed, r;
    }

    public struct Quad2D
    {
        public Vector2 tl, tr, br, bl, center;
    }

    public struct SceneLayout
    {
        public Vector2 proj, deskSpot, bookSpot;
        public Quad2D frame, wall;
        public float px, py;
    }

    public float CycleTime;
    public float FusionAmount;
    public float MaterializeAmount;
    public float HoverGlow;
    public int ActivePieceId = -1;
    public SceneLayout Layout;
    public PieceState[] Pieces = Array.Empty<PieceState>();
    public DustMote[] Dust = Array.Empty<DustMote>();
    public Firefly[] Fireflies = Array.Empty<Firefly>();

    Rect drawRect;
    readonly List<Vector2> polyScratch = new List<Vector2>(24);

    public override Texture mainTexture => Texture2D.whiteTexture;

    public static Vector2 MapQuad(Quad2D q, float u, float v)
    {
        float s = (u + 1f) * 0.5f;
        float t = (v + 1f) * 0.5f;
        Vector2 top = Vector2.Lerp(q.tl, q.tr, s);
        Vector2 bot = Vector2.Lerp(q.bl, q.br, s);
        return Vector2.Lerp(top, bot, t);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        drawRect = GetPixelAdjustedRect();
        if (drawRect.width <= 1f || drawRect.height <= 1f || Pieces == null || Pieces.Length == 0) return;

        Color gold = new Color(0.96f, 0.80f, 0.47f, 1f);
        Color accent = new Color(0.49f, 0.82f, 0.94f, 1f);

        // 1. Distant gilded memory shard
        DrawDistantShard(vh, new Vector2(282f + Layout.px * 0.34f, 176f + Layout.py * 0.28f), gold);

        // 2. Projection wall contents (target silhouette, live shadows, colored watch bloom)
        DrawProjectionWallContents(vh, gold);

        // 3. Foreground blue-outlined clue journal
        DrawClueJournal(vh, Layout.bookSpot, accent);

        // 4. Desk dashed white wireframe & materialized watch relic
        DrawDeskManifestation(vh, Layout.deskSpot);

        // 5. Golden firefly ribbon from projection wall to desk relic
        if (MaterializeAmount > 0.01f)
            DrawFireflyRibbon(vh, MaterializeAmount * (1f - MaterializeAmount * 0.2f));

        // 6. Floating slender brass & glass star-frame
        DrawFloatingStarFrame(vh, gold);

        // 7. Sculpted alabaster & kintsugi-gold floating watch relics inside frame
        for (int i = 0; i < Pieces.Length; i++)
        {
            Vector2 pos = MapQuad(Layout.frame, Pieces[i].u, Pieces[i].v);
            DrawSculptedRelic(vh, Pieces[i], pos, gold, i == ActivePieceId);
        }

        // 8. Antique brass cinematograph / memory lantern (mid-left)
        DrawMemoryLantern(vh, Layout.proj, gold);

        // 9. Floating bokeh & shimmering light dust motes
        DrawDustMotes(vh);
    }

    Vector2 ToUI(float lx, float ly)
    {
        return new Vector2(
            drawRect.xMin + (lx / LogicalWidth) * drawRect.width,
            drawRect.yMax - (ly / LogicalHeight) * drawRect.height);
    }

    Vector2 ToUI(Vector2 p) => ToUI(p.x, p.y);

    void AddQuad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color ca, Color cb, Color cc, Color cd)
    {
        int idx = vh.currentVertCount;
        var v = UIVertex.simpleVert;
        v.uv0 = Vector2.zero;
        v.position = ToUI(a); v.color = ca; vh.AddVert(v);
        v.position = ToUI(b); v.color = cb; vh.AddVert(v);
        v.position = ToUI(c); v.color = cc; vh.AddVert(v);
        v.position = ToUI(d); v.color = cd; vh.AddVert(v);
        vh.AddTriangle(idx, idx + 1, idx + 2);
        vh.AddTriangle(idx, idx + 2, idx + 3);
    }

    void AddQuadSolid(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col) =>
        AddQuad(vh, a, b, c, d, col, col, col, col);

    void AddRect(VertexHelper vh, float x, float y, float w, float h, Color col) =>
        AddQuadSolid(vh, new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h), col);

    void AddLine(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color col)
    {
        Vector2 dir = b - a;
        float len = dir.magnitude;
        if (len < 0.001f) return;
        Vector2 n = new Vector2(-dir.y, dir.x) * (thickness * 0.5f / len);
        AddQuadSolid(vh, a - n, b - n, b + n, a + n, col);
    }

    void AddLineGradient(VertexHelper vh, Vector2 a, Vector2 b, float thickness, Color ca, Color cb)
    {
        Vector2 dir = b - a;
        float len = dir.magnitude;
        if (len < 0.001f) return;
        Vector2 n = new Vector2(-dir.y, dir.x) * (thickness * 0.5f / len);
        AddQuad(vh, a - n, b - n, b + n, a + n, ca, cb, cb, ca);
    }

    void AddDashedLine(VertexHelper vh, Vector2 a, Vector2 b, float thickness, float dashLen, float gapLen, float phase, Color col)
    {
        Vector2 dir = b - a;
        float total = dir.magnitude;
        if (total < 0.1f) return;
        Vector2 stepDir = dir / total;
        float period = dashLen + gapLen;
        float pos = -(phase % period);
        if (pos > 0f) pos -= period;
        while (pos < total)
        {
            float s0 = Mathf.Max(0f, pos);
            float s1 = Mathf.Min(total, pos + dashLen);
            if (s1 > s0 + 0.1f)
                AddLine(vh, a + stepDir * s0, a + stepDir * s1, thickness, col);
            pos += period;
        }
    }

    void AddEllipse(VertexHelper vh, Vector2 center, float rx, float ry, float rotRad, Color centerCol, Color edgeCol, int segs = 28)
    {
        int baseIdx = vh.currentVertCount;
        var v = UIVertex.simpleVert;
        v.uv0 = Vector2.zero;
        v.position = ToUI(center);
        v.color = centerCol;
        vh.AddVert(v);

        float c = Mathf.Cos(rotRad), s = Mathf.Sin(rotRad);
        for (int i = 0; i <= segs; i++)
        {
            float a = (i / (float)segs) * Mathf.PI * 2f;
            float lx = Mathf.Cos(a) * rx;
            float ly = Mathf.Sin(a) * ry;
            Vector2 pt = center + new Vector2(lx * c - ly * s, lx * s + ly * c);
            v.position = ToUI(pt);
            v.color = edgeCol;
            vh.AddVert(v);
        }
        for (int i = 0; i < segs; i++)
            vh.AddTriangle(baseIdx, baseIdx + 1 + i, baseIdx + 2 + i);
    }

    void AddCircle(VertexHelper vh, Vector2 center, float r, Color col, int segs = 26) =>
        AddEllipse(vh, center, r, r, 0f, col, col, segs);

    void AddRadialGlow(VertexHelper vh, Vector2 center, float r, Color innerCol, int segs = 24)
    {
        Color outer = new Color(innerCol.r, innerCol.g, innerCol.b, 0f);
        AddEllipse(vh, center, r, r, 0f, innerCol, outer, segs);
    }

    void AddEllipseStroke(VertexHelper vh, Vector2 center, float rx, float ry, float rotRad, float thickness, Color col, int segs = 36, bool dashed = false, float dashPhase = 0f)
    {
        float c = Mathf.Cos(rotRad), s = Mathf.Sin(rotRad);
        for (int i = 0; i < segs; i++)
        {
            if (dashed && (((i + Mathf.FloorToInt(dashPhase)) & 1) == 1)) continue;
            float a0 = (i / (float)segs) * Mathf.PI * 2f;
            float a1 = ((i + 1) / (float)segs) * Mathf.PI * 2f;
            Vector2 p0 = new Vector2(Mathf.Cos(a0) * rx, Mathf.Sin(a0) * ry);
            Vector2 p1 = new Vector2(Mathf.Cos(a1) * rx, Mathf.Sin(a1) * ry);
            Vector2 w0 = center + new Vector2(p0.x * c - p0.y * s, p0.x * s + p0.y * c);
            Vector2 w1 = center + new Vector2(p1.x * c - p1.y * s, p1.x * s + p1.y * c);
            AddLine(vh, w0, w1, thickness, col);
        }
    }

    static Vector2 Rot(Vector2 p, float rad)
    {
        float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
        return new Vector2(p.x * c - p.y * s, p.x * s + p.y * c);
    }

    void AddRotatedRect(VertexHelper vh, Vector2 center, float w, float h, float rotRad, Color colA, Color colB)
    {
        float hw = w * 0.5f, hh = h * 0.5f;
        Vector2 tl = center + Rot(new Vector2(-hw, -hh), rotRad);
        Vector2 tr = center + Rot(new Vector2(hw, -hh), rotRad);
        Vector2 br = center + Rot(new Vector2(hw, hh), rotRad);
        Vector2 bl = center + Rot(new Vector2(-hw, hh), rotRad);
        AddQuad(vh, tl, tr, br, bl, colA, colA, colB, colB);
    }

    void AddRotatedRectOutline(VertexHelper vh, Vector2 center, float w, float h, float rotRad, float thickness, Color col, bool dashed = false)
    {
        float hw = w * 0.5f, hh = h * 0.5f;
        Vector2 tl = center + Rot(new Vector2(-hw, -hh), rotRad);
        Vector2 tr = center + Rot(new Vector2(hw, -hh), rotRad);
        Vector2 br = center + Rot(new Vector2(hw, hh), rotRad);
        Vector2 bl = center + Rot(new Vector2(-hw, hh), rotRad);
        if (dashed)
        {
            float ph = CycleTime * 14f;
            AddDashedLine(vh, tl, tr, thickness, 4f, 3.5f, ph, col);
            AddDashedLine(vh, tr, br, thickness, 4f, 3.5f, ph, col);
            AddDashedLine(vh, br, bl, thickness, 4f, 3.5f, ph, col);
            AddDashedLine(vh, bl, tl, thickness, 4f, 3.5f, ph, col);
        }
        else
        {
            AddLine(vh, tl, tr, thickness, col);
            AddLine(vh, tr, br, thickness, col);
            AddLine(vh, br, bl, thickness, col);
            AddLine(vh, bl, tl, thickness, col);
        }
    }

    void AddPolyFan(VertexHelper vh, List<Vector2> pts, Color col)
    {
        if (pts.Count < 3) return;
        Vector2 c = Vector2.zero;
        for (int i = 0; i < pts.Count; i++) c += pts[i];
        c /= pts.Count;
        int baseIdx = vh.currentVertCount;
        var v = UIVertex.simpleVert;
        v.uv0 = Vector2.zero;
        v.color = col;
        v.position = ToUI(c); vh.AddVert(v);
        for (int i = 0; i < pts.Count; i++) { v.position = ToUI(pts[i]); vh.AddVert(v); }
        for (int i = 0; i < pts.Count; i++)
            vh.AddTriangle(baseIdx, baseIdx + 1 + i, baseIdx + 1 + ((i + 1) % pts.Count));
    }

    void AddPolyOutline(VertexHelper vh, List<Vector2> pts, float thickness, Color col)
    {
        for (int i = 0; i < pts.Count; i++)
            AddLine(vh, pts[i], pts[(i + 1) % pts.Count], thickness, col);
    }

    void DrawDistantShard(VertexHelper vh, Vector2 center, Color gold)
    {
        float pulse = 0.72f + 0.28f * Mathf.Sin(CycleTime * 2.2f);
        AddRadialGlow(vh, center, 22f * pulse, new Color(gold.r, gold.g, gold.b, 0.36f * pulse), 18);
        polyScratch.Clear();
        polyScratch.Add(center + new Vector2(0, -10));
        polyScratch.Add(center + new Vector2(8, 0));
        polyScratch.Add(center + new Vector2(0, 10));
        polyScratch.Add(center + new Vector2(-8, 0));
        AddPolyFan(vh, polyScratch, new Color(0.98f, 0.88f, 0.65f, 0.86f));
        AddPolyOutline(vh, polyScratch, 1.2f, new Color(1f, 0.96f, 0.86f, 0.92f));
    }

    void DrawClueJournal(VertexHelper vh, Vector2 center, Color accent)
    {
        float pulse = 0.76f + 0.24f * Mathf.Sin(CycleTime * 2.0f + 1.1f);
        AddRadialGlow(vh, center, 56f, new Color(accent.r, accent.g, accent.b, 0.22f * pulse), 22);

        polyScratch.Clear();
        polyScratch.Add(center + new Vector2(-42, -10));
        polyScratch.Add(center + new Vector2(-2, -14));
        polyScratch.Add(center + new Vector2(40, -9));
        polyScratch.Add(center + new Vector2(50, 15));
        polyScratch.Add(center + new Vector2(4, 13));
        polyScratch.Add(center + new Vector2(-38, 16));
        AddPolyFan(vh, polyScratch, new Color(0.92f, 0.89f, 0.82f, 0.96f));
        AddPolyOutline(vh, polyScratch, 1.9f, new Color(accent.r, accent.g, accent.b, 0.92f * pulse));
        AddLine(vh, center + new Vector2(-2, -14), center + new Vector2(4, 13), 1.1f, new Color(0.22f, 0.27f, 0.34f, 0.40f));

        Color ink = new Color(0.28f, 0.25f, 0.21f, 0.25f);
        for (int i = 0; i < 3; i++)
        {
            float ly = -5f + i * 6f;
            AddLine(vh, center + new Vector2(-32, ly), center + new Vector2(-8, ly - 1.5f), 0.9f, ink);
            AddLine(vh, center + new Vector2(8, ly - 1f), center + new Vector2(34, ly + 1f), 0.9f, ink);
        }
    }

    void DrawWatchShadowPart(VertexHelper vh, string shape, Vector2 center, float s, float yaw, float pitch, bool isTarget, Color col)
    {
        float cY = Mathf.Cos(yaw), sY = Mathf.Sin(yaw), cP = Mathf.Cos(pitch);
        if (shape == "disc")
        {
            float rnd = Mathf.Abs(cY * cP);
            if (rnd > 0.72f || isTarget) AddCircle(vh, center, 34f * s, col, 32);
            else AddEllipse(vh, center, Mathf.Lerp(40f, 34f, rnd) * s, Mathf.Lerp(18f, 34f, rnd) * s, sY * 0.4f, col, col, 30);
        }
        else if (shape == "crown")
        {
            float r = pitch * 0.85f + yaw * 0.25f;
            AddRotatedRect(vh, center + Rot(new Vector2(0, 9f * s), r), 10f * s, 14f * s, r, col, col);
            AddEllipseStroke(vh, center + Rot(new Vector2(0, -6f * s), r), 9.5f * s, 9.5f * s, r, 4.4f * s, col, 24);
        }
        else if (shape == "crescent")
        {
            float r = pitch * 0.8f + yaw * 0.3f;
            AddRotatedRect(vh, center + Rot(new Vector2(0, 10f * s), r), 60f * s, 7.5f * s, r, col, col);
            AddRotatedRect(vh, center + Rot(new Vector2(0, 5f * s), r), 42f * s, 4f * s, r, col, col);
        }
    }

    void DrawIllustratedWatch(VertexHelper vh, Vector2 center, float s, float alpha)
    {
        Color rayCol = new Color(1f, 0.88f, 0.60f, 0.42f * alpha);
        for (int i = 0; i < 16; i++)
        {
            float a = (i / 16f) * Mathf.PI * 2f + CycleTime * 0.08f;
            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            AddLine(vh, center + d * (39f * s), center + d * ((i % 2 == 0 ? 52f : 45f) * s), 1.1f * s, rayCol);
        }

        AddEllipseStroke(vh, center + new Vector2(0, -45f * s), 10f * s, 10f * s, 0f, 3.2f * s, new Color(0.78f, 0.57f, 0.24f, alpha), 22);
        AddRect(vh, center.x - 4.5f * s, center.y - 39f * s, 9f * s, 9f * s, new Color(0.90f, 0.72f, 0.39f, alpha));
        AddRect(vh, center.x - 28f * s, center.y + 38f * s, 56f * s, 7f * s, new Color(0.60f, 0.41f, 0.20f, alpha));

        Vector2 dialC = center + new Vector2(0, 4f * s);
        AddEllipse(vh, dialC, 35f * s, 35f * s, 0f, new Color(0.98f, 0.88f, 0.62f, alpha), new Color(0.62f, 0.41f, 0.14f, alpha), 32);
        AddEllipse(vh, dialC, 28.5f * s, 28.5f * s, 0f, new Color(1f, 0.99f, 0.96f, alpha), new Color(0.93f, 0.87f, 0.74f, alpha), 30);
        AddEllipseStroke(vh, dialC, 22f * s, 22f * s, 0f, 0.9f * s, new Color(0.71f, 0.52f, 0.24f, 0.55f * alpha), 28);

        Color tickCol = new Color(0.36f, 0.25f, 0.14f, alpha);
        for (int i = 0; i < 12; i++)
        {
            float a = (i / 12f) * Mathf.PI * 2f;
            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            AddLine(vh, dialC + d * ((i % 3 == 0 ? 21f : 23.5f) * s), dialC + d * (26.5f * s), 1.3f * s, tickCol);
        }

        float tick = Mathf.Sin(CycleTime * 3.5f) * 0.03f;
        AddLine(vh, dialC, dialC + new Vector2(13f * s, 2f * s), 2.3f * s, new Color(0.25f, 0.17f, 0.09f, alpha));
        AddLine(vh, dialC, dialC + new Vector2(Mathf.Cos(0.05f + tick) * 19f * s, Mathf.Sin(0.05f + tick) * 19f * s), 1.6f * s, new Color(0.71f, 0.30f, 0.20f, alpha));
        AddCircle(vh, dialC, 2.5f * s, tickCol, 12);
    }

    void DrawProjectionWallContents(VertexHelper vh, Color gold)
    {
        Quad2D w = Layout.wall;
        Vector2 cp = MapQuad(w, 0f, 0.02f);

        if (FusionAmount < 0.85f)
            AddEllipseStroke(vh, cp, 64f, 64f, 0f, 1.2f, new Color(0.45f, 0.34f, 0.22f, 0.30f * (1f - FusionAmount)), 36, true, CycleTime * 2f);

        float targetA = Mathf.Max(0.04f, 0.19f * (1f - FusionAmount));
        Color targetCol = new Color(0.13f, 0.12f, 0.11f, targetA);
        for (int i = 0; i < Pieces.Length; i++)
        {
            Vector2 tp = MapQuad(w, Pieces[i].targetU * 0.76f, Pieces[i].targetV * 0.76f);
            DrawWatchShadowPart(vh, Pieces[i].shape, tp, 1f, 0f, 0f, true, targetCol);
        }

        float shadowA = 0.84f * (1f - FusionAmount * 0.88f);
        Color shadowCol = new Color(0.094f, 0.078f, 0.071f, shadowA);
        for (int i = 0; i < Pieces.Length; i++)
        {
            Vector2 sp = MapQuad(w, Pieces[i].u * 0.76f, Pieces[i].v * 0.76f);
            DrawWatchShadowPart(vh, Pieces[i].shape, sp, 1f, Pieces[i].yaw, Pieces[i].pitch, false, shadowCol);
            if (Pieces[i].flash > 0.01f)
            {
                float rr = 22f + (1f - Pieces[i].flash) * 44f;
                AddEllipseStroke(vh, sp, rr, rr, 0f, 1.8f, new Color(gold.r, gold.g, gold.b, Pieces[i].flash * 0.9f), 28);
            }
        }

        if (FusionAmount > 0.01f)
        {
            AddRadialGlow(vh, cp, 90f, new Color(1f, 0.90f, 0.62f, 0.76f * FusionAmount), 28);
            DrawIllustratedWatch(vh, cp + new Vector2(0, -2f), 1.0f, FusionAmount);

            for (int i = 0; i < 12; i++)
            {
                float seed = i * 1.37f;
                float pr = (CycleTime * 0.28f + seed) % 1f;
                float mx = cp.x + Mathf.Sin(seed * 4.3f) * 36f + Mathf.Sin(CycleTime * 2f + seed) * 6f;
                float my = cp.y + 34f - pr * 100f;
                float a = Mathf.Sin(pr * Mathf.PI) * FusionAmount * 0.82f;
                AddCircle(vh, new Vector2(mx, my), 1.4f, new Color(1f, 0.96f, 0.84f, a), 8);
            }
        }
    }

    void DrawDeskManifestation(VertexHelper vh, Vector2 spot)
    {
        float wireA = Mathf.Clamp(1f - MaterializeAmount * 0.85f, 0.14f, 0.92f) * (0.72f + Mathf.Sin(CycleTime * 2.5f) * 0.22f);
        Color wireCol = new Color(0.95f, 0.97f, 1f, wireA);

        AddEllipseStroke(vh, spot, 23f, 23f, 0f, 1.35f, wireCol, 28, true, CycleTime * 3.5f);
        AddEllipseStroke(vh, spot + new Vector2(0, -30f), 6.5f, 6.5f, 0f, 1.25f, wireCol, 16, true, CycleTime * 3.5f);
        AddRotatedRectOutline(vh, spot + new Vector2(0, 26f), 44f, 5.5f, 0f, 1.25f, wireCol, true);

        if (MaterializeAmount > 0.02f)
        {
            AddRadialGlow(vh, spot + new Vector2(0, -4f), 62f, new Color(1f, 0.89f, 0.61f, 0.60f * MaterializeAmount), 24);
            DrawIllustratedWatch(vh, spot + new Vector2(0, -2f), 0.68f, MaterializeAmount);
        }
    }

    void DrawFireflyRibbon(VertexHelper vh, float amt)
    {
        Vector2 start = Layout.wall.center + new Vector2(0, 12f);
        Vector2 end = Layout.deskSpot + new Vector2(0, -6f);
        for (int i = 0; i < Fireflies.Length; i++)
        {
            var f = Fireflies[i];
            float pr = (f.offset + CycleTime * f.speed) % 1f;
            float inv = 1f - pr;
            Vector2 ctrl = (start + end) * 0.5f + new Vector2(34f, 52f + f.arcBias);
            Vector2 p = inv * inv * start + 2f * inv * pr * ctrl + pr * pr * end;
            float a = Mathf.Sin(pr * Mathf.PI) * amt;
            AddRadialGlow(vh, p, f.r * 3.4f, new Color(1f, 0.88f, 0.58f, a * 0.75f), 10);
            AddCircle(vh, p, f.r * 0.8f, new Color(1f, 0.97f, 0.86f, a), 8);
        }
    }

    void DrawFloatingStarFrame(VertexHelper vh, Color gold)
    {
        Quad2D f = Layout.frame;
        AddQuad(vh, f.tl, f.tr, f.br, f.bl,
            new Color(1f, 0.97f, 0.92f, 0.06f + FusionAmount * 0.05f),
            new Color(1f, 1f, 1f, 0.015f),
            new Color(0.96f, 0.82f, 0.55f, 0.045f + FusionAmount * 0.05f),
            new Color(1f, 1f, 1f, 0.02f));

        Vector2 off = new Vector2(-6f, 0f);
        Color backCol = new Color(0.78f, 0.83f, 0.90f, 0.28f);
        AddLine(vh, f.tl + off, f.tr + off, 2f, backCol);
        AddLine(vh, f.tr + off, f.br + off, 2f, backCol);
        AddLine(vh, f.br + off, f.bl + off, 2f, backCol);
        AddLine(vh, f.bl + off, f.tl + off, 2f, backCol);

        if (FusionAmount > 0.04f)
        {
            Color gGlow = new Color(gold.r, gold.g, gold.b, 0.34f * FusionAmount);
            AddLine(vh, f.tl, f.tr, 8.5f, gGlow); AddLine(vh, f.tr, f.br, 8.5f, gGlow);
            AddLine(vh, f.br, f.bl, 8.5f, gGlow); AddLine(vh, f.bl, f.tl, 8.5f, gGlow);
        }

        Color cTop = new Color(1f, 0.98f, 0.93f, 0.96f);
        Color cMid = new Color(0.84f, 0.86f, 0.90f, 0.94f);
        Color cGold = Color.Lerp(new Color(0.91f, 0.77f, 0.52f, 0.96f), gold, FusionAmount);
        AddLineGradient(vh, f.tl, f.tr, 3.2f, cTop, cMid);
        AddLineGradient(vh, f.tr, f.br, 3.2f, cMid, cGold);
        AddLineGradient(vh, f.br, f.bl, 3.2f, cGold, cMid);
        AddLineGradient(vh, f.bl, f.tl, 3.2f, cMid, cTop);

        Color star = new Color(0.98f, 0.89f, 0.69f, 0.96f);
        DrawDiamond(vh, f.tl, 4.6f, star);
        DrawDiamond(vh, f.tr, 4.6f, star);
        DrawDiamond(vh, f.br, 4.6f, star);
        DrawDiamond(vh, f.bl, 4.6f, star);
    }

    void DrawDiamond(VertexHelper vh, Vector2 c, float r, Color col)
    {
        AddQuadSolid(vh, c + new Vector2(0, -r), c + new Vector2(r, 0), c + new Vector2(0, r), c + new Vector2(-r, 0), col);
    }

    void DrawSculptedRelic(VertexHelper vh, PieceState p, Vector2 rawPos, Color gold, bool isActive)
    {
        Vector2 pos = rawPos + new Vector2(0, p.snapped ? 0f : Mathf.Sin(CycleTime * 2f + p.id * 1.9f) * 3f);

        if (isActive)
        {
            float r1 = CycleTime * 0.8f + p.yaw * 0.45f;
            float r2 = -CycleTime * 0.6f - p.pitch * 0.4f;
            Color ringCol = new Color(gold.r, gold.g, gold.b, 0.78f);
            AddEllipseStroke(vh, pos, 35f, 13f, r1 + 0.32f, 1.2f, ringCol, 34);
            AddEllipseStroke(vh, pos, 32f, 12f, r2 - 0.52f, 1.1f, new Color(gold.r, gold.g, gold.b, 0.62f), 32, true, CycleTime * 4f);
            float oa = CycleTime * 2.2f;
            Vector2 dot = pos + Rot(new Vector2(Mathf.Cos(oa) * 35f, Mathf.Sin(oa) * 13f), r1 + 0.32f);
            AddRadialGlow(vh, dot, 6.5f, new Color(1f, 0.94f, 0.76f, 0.75f), 10);
            AddCircle(vh, dot, 2.2f, new Color(1f, 0.96f, 0.84f, 1f), 10);
        }

        float glow = isActive ? 1f : Mathf.Max(FusionAmount, p.flash);
        if (glow > 0.03f)
            AddRadialGlow(vh, pos, 32f, new Color(gold.r, gold.g, gold.b, 0.30f * glow), 18);

        Color lightCol = new Color(0.98f, 0.96f, 0.91f, 1f);
        Color darkCol = new Color(0.39f, 0.44f, 0.51f, 1f);
        Color rimCol = glow > 0.05f ? new Color(0.99f, 0.85f, 0.56f, 0.95f * glow) : new Color(0.96f, 0.84f, 0.60f, 0.48f);

        float cY = Mathf.Cos(p.yaw), sY = Mathf.Sin(p.yaw), cP = Mathf.Cos(p.pitch);

        if (p.shape == "disc")
        {
            float rx = Mathf.Lerp(24f, 21f, Mathf.Abs(cY * cP));
            float ry = Mathf.Lerp(12f, 21f, Mathf.Abs(cY * cP));
            float rot = sY * 0.4f;
            AddEllipse(vh, pos, rx, ry, rot, lightCol, darkCol, 28);
            AddEllipseStroke(vh, pos, rx, ry, rot, 1.5f, rimCol, 28);
            AddEllipseStroke(vh, pos, rx * 0.68f, ry * 0.68f, rot, 0.9f, new Color(gold.r, gold.g, gold.b, 0.52f), 24);
        }
        else if (p.shape == "crown")
        {
            float rot = p.pitch * 0.85f + p.yaw * 0.25f;
            AddEllipseStroke(vh, pos + Rot(new Vector2(0, -4f), rot), 9f, 9f, rot, 3.8f, lightCol, 22);
            AddEllipseStroke(vh, pos + Rot(new Vector2(0, -4f), rot), 9f, 9f, rot, 1.2f, rimCol, 22);
            AddRotatedRect(vh, pos + Rot(new Vector2(0, 7f), rot), 8f, 10f, rot, lightCol, darkCol);
        }
        else if (p.shape == "crescent")
        {
            float rot = p.pitch * 0.8f + p.yaw * 0.3f;
            AddRotatedRect(vh, pos + Rot(new Vector2(0, 4f), rot), 44f, 6.5f, rot, lightCol, darkCol);
            AddRotatedRectOutline(vh, pos + Rot(new Vector2(0, 4f), rot), 44f, 6.5f, rot, 1.3f, rimCol);
        }
    }

    void DrawMemoryLantern(VertexHelper vh, Vector2 center, Color gold)
    {
        AddQuad(vh,
            center + new Vector2(-26, 48), center + new Vector2(26, 48),
            center + new Vector2(26, 270), center + new Vector2(-26, 270),
            new Color(0.05f, 0.06f, 0.09f, 1f), new Color(0.11f, 0.13f, 0.18f, 1f),
            new Color(0.04f, 0.05f, 0.08f, 1f), new Color(0.04f, 0.05f, 0.08f, 1f));
        AddLine(vh, center + new Vector2(26, 48), center + new Vector2(26, 270), 1.1f, new Color(gold.r, gold.g, gold.b, 0.20f));

        DrawFilmReel(vh, center + new Vector2(-18, -22), 16f, CycleTime * 0.48f, gold);
        DrawFilmReel(vh, center + new Vector2(3, -32), 22f, CycleTime * 0.36f, gold);

        AddRect(vh, center.x - 22f, center.y - 10f, 42f, 50f, new Color(0.086f, 0.094f, 0.125f, 1f));
        AddRotatedRectOutline(vh, center + new Vector2(-1f, 15f), 42f, 50f, 0f, 1.3f, new Color(0.85f, 0.70f, 0.45f, 0.55f));
        AddRect(vh, center.x + 19f, center.y - 4f, 13f, 16f, new Color(0.16f, 0.14f, 0.12f, 1f));

        Vector2 lens = center + new Vector2(32f, 4f);
        float flareR = 26f + HoverGlow * 12f;
        AddRadialGlow(vh, lens, flareR, new Color(1f, 0.89f, 0.64f, 0.84f), 22);
        AddEllipse(vh, lens, 3.2f, 6.2f, 0f, Color.white, new Color(1f, 0.95f, 0.84f, 0.9f), 14);
        AddLineGradient(vh, lens + new Vector2(-24f, 0), lens, 1.8f, new Color(1f, 0.94f, 0.78f, 0f), new Color(1f, 0.94f, 0.78f, 0.48f + HoverGlow * 0.26f));
        AddLineGradient(vh, lens, lens + new Vector2(44f, 0), 1.8f, new Color(1f, 0.94f, 0.78f, 0.48f + HoverGlow * 0.26f), new Color(1f, 0.94f, 0.78f, 0f));
    }

    void DrawFilmReel(VertexHelper vh, Vector2 c, float r, float rot, Color gold)
    {
        AddCircle(vh, c, r, new Color(0.10f, 0.105f, 0.13f, 1f), 22);
        AddEllipseStroke(vh, c, r, r, 0f, 1.7f, new Color(0.84f, 0.68f, 0.43f, 0.72f), 22);
        Color hole = new Color(0.045f, 0.06f, 0.095f, 1f);
        for (int i = 0; i < 6; i++)
        {
            float a = rot + (i / 6f) * Mathf.PI * 2f;
            AddCircle(vh, c + new Vector2(Mathf.Cos(a) * r * 0.56f, Mathf.Sin(a) * r * 0.56f), r * 0.19f, hole, 10);
        }
        AddCircle(vh, c, r * 0.16f, gold, 10);
    }

    void DrawDustMotes(VertexHelper vh)
    {
        for (int i = 0; i < Dust.Length; i++)
        {
            var d = Dust[i];
            float tw = 0.45f + 0.55f * Mathf.Sin(CycleTime * 2.1f + d.phase);
            Color c = new Color(1f, 0.91f, 0.71f, d.alpha * tw * (d.bokeh ? 0.24f : 0.75f));
            if (d.bokeh) AddRadialGlow(vh, new Vector2(d.x, d.y), d.r * 3.5f, c, 10);
            else AddCircle(vh, new Vector2(d.x, d.y), d.r, c, 8);
        }
    }
}
