using UnityEngine;

public static class WhiteboxRoomArtwork
{
    const int Width = 640, Height = 400;

    public static Texture2D Silhouette((MemoryItemConfig item, Vector2 position, Vector3 euler)[] solution,
        Vector3 direction, float depth, float height, float aspect)
    {
        var pixels = new Color32[Width * Height];
        foreach (var entry in solution)
        {
            var piece = entry.item.Spawn(null);
            piece.transform.SetPositionAndRotation(entry.position, Quaternion.Euler(entry.euler));
            var filter = piece.GetComponentInChildren<MeshFilter>();
            var vertices = filter.sharedMesh.vertices;
            var projected = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                var vertex = filter.transform.TransformPoint(vertices[i]);
                var shadow = vertex + direction * ((depth - vertex.z) / direction.z);
                projected[i] = new Vector2((.5f + shadow.x / (height * aspect)) * Width,
                    (.5f + shadow.y / height) * Height);
            }
            var indices = filter.sharedMesh.triangles;
            for (int i = 0; i < indices.Length; i += 3)
                Triangle(pixels, projected[indices[i]], projected[indices[i + 1]], projected[indices[i + 2]]);
            Object.DestroyImmediate(piece.gameObject);
        }
        return Texture(pixels);
    }

    static void Triangle(Color32[] pixels, Vector2 a, Vector2 b, Vector2 c)
    {
        float area = Cross(b - a, c - a);
        if (Mathf.Abs(area) < .0001f) return;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, b.x, c.x)), 0, Width - 1);
        int x1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, b.x, c.x)), 0, Width - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, b.y, c.y)), 0, Height - 1);
        int y1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, b.y, c.y)), 0, Height - 1);
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            var p = new Vector2(x + .5f, y + .5f);
            if (Cross(b - a, p - a) * area < 0 || Cross(c - b, p - b) * area < 0 ||
                Cross(a - c, p - c) * area < 0) continue;
            pixels[y * Width + x] = new Color32(41, 43, 46, 112);
        }
    }

    static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

    public static Texture2D Completed(bool clock)
    {
        var pixels = new Color32[Width * Height];
        var cream = new Color(.99f, .88f, .63f);
        var gold = new Color(.71f, .44f, .19f);
        var brown = new Color(.29f, .16f, .09f);
        var shade = new Color(.12f, .08f, .056f);
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            var p = new Vector2((x - Width * .5f) / Height, (y - Height * .5f) / Height);
            var color = Color.Lerp(cream, shade, Mathf.SmoothStep(0, 1, p.magnitude / .84f));
            float rings = Mathf.Abs(p.magnitude - .38f);
            if (rings < .002f) color = Color.Lerp(color, cream, .55f);
            if (clock)
            {
                var center = new Vector2(0, .02f);
                if (Circle(p, -.17f, .22f, .061f) || Circle(p, .17f, .22f, .061f)) color = gold;
                if (Circle(p, 0, .02f, .237f)) color = brown;
                if (Circle(p, 0, .02f, .226f)) color = gold;
                if (Circle(p, 0, .02f, .189f)) color = Color.Lerp(cream, Color.white, .55f);
                if (Rect(p, 0, -.235f, .273f, .039f)) color = brown;
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * Mathf.PI / 6;
                    var dir = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                    if (NearLine(p, center + dir * .152f, center + dir * .168f, .003f)) color = brown;
                }
                if (NearLine(p, center, center + new Vector2(.144f, 0), .005f) ||
                    NearLine(p, center, center + new Vector2(.091f, -.02f), .007f)) color = brown;
                if (Circle(p, 0, .02f, .014f)) color = gold;
            }
            else
            {
                if (Rect(p, 0, -.15f, .29f, .105f)) color = brown;
                if (Rect(p, 0, -.111f, .276f, .073f)) color = gold;
                if (Rect(p, 0, .113f, .255f, .16f)) color = brown;
                if (Rect(p, 0, .113f, .224f, .124f)) color = gold;
                if (Rect(p, 0, -.033f, .266f, .065f)) color = new Color(.48f, .27f, .13f);
                if (Rect(p, 0, -.001f, .181f, .017f) || Rect(p, 0, -.048f, .181f, .014f)) color = cream;
                if (Rect(p, 0, -.168f, .037f, .026f)) color = cream;
            }
            pixels[y * Width + x] = color;
        }
        return Texture(pixels);
    }

    static bool Circle(Vector2 p, float x, float y, float radius) =>
        (p - new Vector2(x, y)).sqrMagnitude < radius * radius;

    static bool Rect(Vector2 p, float x, float y, float halfW, float halfH) =>
        Mathf.Abs(p.x - x) < halfW && Mathf.Abs(p.y - y) < halfH;

    static bool NearLine(Vector2 p, Vector2 start, Vector2 end, float width)
    {
        var segment = end - start;
        float t = Mathf.Clamp01(Vector2.Dot(p - start, segment) / segment.sqrMagnitude);
        return (p - start - t * segment).sqrMagnitude < width * width;
    }

    static Texture2D Texture(Color32[] pixels)
    {
        var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply();
        return texture;
    }
}
