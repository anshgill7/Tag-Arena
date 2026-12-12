using System.Collections.Generic;
using UnityEngine;

namespace TagGame.UI
{
    public enum UIIconId
    {
        None,
        Play,
        Settings,
        Help,
        Quit,
        Back,
        Map,
        Clock,
        Runner,
        Chaser,
        Coin,
        Snowflake,
        Sonar,
        Dash,
        ReadyCheck,
        Crown,
        Copy,
        Warning
    }

    /// <summary>
    /// Generates and caches crisp procedural 9-slice cyber UI panel sprites and vector-style icons in-engine.
    /// Zero external assets required; 100% legally shippable and cached once for near-zero runtime cost.
    /// </summary>
    public static class UISpriteFactory
    {
        private static Sprite chamferedPanel;
        private static Sprite chamferedBorder;
        private static Sprite softShadow;
        private static Sprite pillSprite;
        private static Sprite circleSprite;
        private static readonly Dictionary<UIIconId, Sprite> iconCache = new Dictionary<UIIconId, Sprite>();

        public static Sprite ChamferedPanel => chamferedPanel != null ? chamferedPanel : (chamferedPanel = BuildChamferedSprite(64, 10, filled: true, borderPx: 0));
        public static Sprite ChamferedBorder => chamferedBorder != null ? chamferedBorder : (chamferedBorder = BuildChamferedSprite(64, 10, filled: false, borderPx: 2));
        public static Sprite SoftShadow => softShadow != null ? softShadow : (softShadow = BuildSoftShadowSprite(64, 14));
        public static Sprite Pill => pillSprite != null ? pillSprite : (pillSprite = BuildRoundedRectSprite(48, 22));
        public static Sprite Circle => circleSprite != null ? circleSprite : (circleSprite = BuildCircleSprite(48));

        public static Sprite GetIcon(UIIconId id)
        {
            if (id == UIIconId.None) return null;
            if (iconCache.TryGetValue(id, out Sprite cached) && cached != null) return cached;

            Sprite created = BuildIconSprite(id, 64);
            iconCache[id] = created;
            return created;
        }

        private static Sprite BuildChamferedSprite(int size, int chamfer, bool filled, int borderPx)
        {
            Texture2D tex = CreateBlankTexture(size, size, "UI_Chamfered_" + (filled ? "Fill" : "Border"));
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int dx = Mathf.Min(x, size - 1 - x);
                    int dy = Mathf.Min(y, size - 1 - y);
                    int cornerDist = dx + dy;
                    int edgeDist = Mathf.Min(dx, dy);

                    // Signed distance inside chamfered octagon (positive = inside)
                    float insideCorner = cornerDist - chamfer;
                    float distFromEdge = Mathf.Min(edgeDist, insideCorner * 0.7071f);

                    float alpha;
                    if (filled)
                    {
                        alpha = Mathf.Clamp01(distFromEdge + 0.75f);
                    }
                    else
                    {
                        bool inBand = distFromEdge >= -0.5f && distFromEdge <= borderPx + 0.5f;
                        if (!inBand) alpha = 0f;
                        else
                        {
                            float outer = Mathf.Clamp01(distFromEdge + 0.65f);
                            float inner = Mathf.Clamp01((borderPx + 0.5f) - distFromEdge);
                            alpha = Mathf.Min(outer, inner);
                        }
                    }

                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            int pad = chamfer + 4;
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(pad, pad, pad, pad));
        }

        private static Sprite BuildSoftShadowSprite(int size, int spread)
        {
            Texture2D tex = CreateBlankTexture(size, size, "UI_SoftShadow");
            Color32[] pixels = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Min(x, size - 1 - x);
                    float dy = Mathf.Min(y, size - 1 - y);
                    float d = Mathf.Min(dx, dy);
                    float t = Mathf.Clamp01(d / spread);
                    // Smooth falloff shadow
                    float alpha = t * t * (3f - 2f * t);
                    byte a = (byte)Mathf.RoundToInt(alpha * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, a);
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(spread + 2, spread + 2, spread + 2, spread + 2));
        }

        private static Sprite BuildRoundedRectSprite(int size, int radius)
        {
            Texture2D tex = CreateBlankTexture(size, size, "UI_Pill");
            Color32[] pixels = new Color32[size * size];
            float r = radius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x, r, size - 1 - r);
                    float cy = Mathf.Clamp(y, r, size - 1 - r);
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy));
                    float alpha = Mathf.Clamp01(r - dist + 0.75f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        private static Sprite BuildCircleSprite(int size)
        {
            Texture2D tex = CreateBlankTexture(size, size, "UI_Circle");
            Color32[] pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            float r = half - 1.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    float alpha = Mathf.Clamp01(r - dist + 0.75f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildIconSprite(UIIconId id, int size)
        {
            Texture2D tex = CreateBlankTexture(size, size, "Icon_" + id);
            float[] buf = new float[size * size];

            switch (id)
            {
                case UIIconId.Play:
                    DrawTriangle(buf, size, new Vector2(0.28f, 0.18f), new Vector2(0.28f, 0.82f), new Vector2(0.82f, 0.50f));
                    break;

                case UIIconId.Back:
                    DrawLine(buf, size, new Vector2(0.76f, 0.50f), new Vector2(0.24f, 0.50f), 0.08f);
                    DrawLine(buf, size, new Vector2(0.48f, 0.76f), new Vector2(0.22f, 0.50f), 0.08f);
                    DrawLine(buf, size, new Vector2(0.48f, 0.24f), new Vector2(0.22f, 0.50f), 0.08f);
                    break;

                case UIIconId.Quit:
                    DrawRing(buf, size, new Vector2(0.50f, 0.48f), 0.30f, 0.08f, skipTop: true);
                    DrawLine(buf, size, new Vector2(0.50f, 0.52f), new Vector2(0.50f, 0.86f), 0.08f);
                    break;

                case UIIconId.Settings:
                    DrawRing(buf, size, new Vector2(0.5f, 0.5f), 0.24f, 0.085f, skipTop: false);
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * Mathf.PI * 0.25f;
                        Vector2 p0 = new Vector2(0.5f + Mathf.Cos(a) * 0.26f, 0.5f + Mathf.Sin(a) * 0.26f);
                        Vector2 p1 = new Vector2(0.5f + Mathf.Cos(a) * 0.39f, 0.5f + Mathf.Sin(a) * 0.39f);
                        DrawLine(buf, size, p0, p1, 0.075f);
                    }
                    break;

                case UIIconId.Help:
                    DrawRing(buf, size, new Vector2(0.5f, 0.5f), 0.38f, 0.065f, skipTop: false);
                    DrawArc(buf, size, new Vector2(0.5f, 0.60f), 0.14f, 0.065f, -15f, 195f);
                    DrawLine(buf, size, new Vector2(0.61f, 0.55f), new Vector2(0.50f, 0.42f), 0.065f);
                    DrawCircle(buf, size, new Vector2(0.50f, 0.27f), 0.055f);
                    break;

                case UIIconId.Map:
                    DrawLine(buf, size, new Vector2(0.16f, 0.24f), new Vector2(0.16f, 0.78f), 0.055f);
                    DrawLine(buf, size, new Vector2(0.39f, 0.18f), new Vector2(0.39f, 0.72f), 0.055f);
                    DrawLine(buf, size, new Vector2(0.61f, 0.28f), new Vector2(0.61f, 0.82f), 0.055f);
                    DrawLine(buf, size, new Vector2(0.84f, 0.22f), new Vector2(0.84f, 0.76f), 0.055f);
                    DrawLine(buf, size, new Vector2(0.16f, 0.78f), new Vector2(0.39f, 0.72f), 0.055f);
                    DrawLine(buf, size, new Vector2(0.39f, 0.72f), new Vector2(0.61f, 0.82f), 0.055f);
                    DrawLine(buf, size, new Vector2(0.61f, 0.82f), new Vector2(0.84f, 0.76f), 0.055f);
                    DrawLine(buf, size, new Vector2(0.16f, 0.24f), new Vector2(0.39f, 0.18f), 0.055f);
                    DrawLine(buf, size, new Vector2(0.39f, 0.18f), new Vector2(0.61f, 0.28f), 0.055f);
                    DrawLine(buf, size, new Vector2(0.61f, 0.28f), new Vector2(0.84f, 0.22f), 0.055f);
                    break;

                case UIIconId.Clock:
                    DrawRing(buf, size, new Vector2(0.5f, 0.5f), 0.36f, 0.065f, skipTop: false);
                    DrawLine(buf, size, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.74f), 0.06f);
                    DrawLine(buf, size, new Vector2(0.5f, 0.5f), new Vector2(0.69f, 0.50f), 0.06f);
                    break;

                case UIIconId.Runner:
                    // Forward-leaning sprinting silhouette
                    DrawCircle(buf, size, new Vector2(0.60f, 0.76f), 0.10f);
                    DrawLine(buf, size, new Vector2(0.55f, 0.64f), new Vector2(0.45f, 0.42f), 0.08f);
                    DrawLine(buf, size, new Vector2(0.53f, 0.58f), new Vector2(0.75f, 0.54f), 0.06f);
                    DrawLine(buf, size, new Vector2(0.50f, 0.56f), new Vector2(0.30f, 0.50f), 0.06f);
                    DrawLine(buf, size, new Vector2(0.45f, 0.42f), new Vector2(0.66f, 0.20f), 0.07f);
                    DrawLine(buf, size, new Vector2(0.45f, 0.42f), new Vector2(0.24f, 0.26f), 0.07f);
                    break;

                case UIIconId.Chaser:
                    // Target reticle / hunter crosshair
                    DrawRing(buf, size, new Vector2(0.5f, 0.5f), 0.30f, 0.065f, skipTop: false);
                    DrawCircle(buf, size, new Vector2(0.5f, 0.5f), 0.09f);
                    DrawLine(buf, size, new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.70f), 0.06f);
                    DrawLine(buf, size, new Vector2(0.5f, 0.12f), new Vector2(0.5f, 0.30f), 0.06f);
                    DrawLine(buf, size, new Vector2(0.12f, 0.5f), new Vector2(0.30f, 0.5f), 0.06f);
                    DrawLine(buf, size, new Vector2(0.88f, 0.5f), new Vector2(0.70f, 0.5f), 0.06f);
                    break;

                case UIIconId.Coin:
                    DrawRing(buf, size, new Vector2(0.5f, 0.5f), 0.35f, 0.07f, skipTop: false);
                    DrawLine(buf, size, new Vector2(0.5f, 0.30f), new Vector2(0.5f, 0.70f), 0.07f);
                    break;

                case UIIconId.Snowflake:
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * Mathf.PI / 3f;
                        Vector2 tip = new Vector2(0.5f + Mathf.Cos(a) * 0.38f, 0.5f + Mathf.Sin(a) * 0.38f);
                        DrawLine(buf, size, new Vector2(0.5f, 0.5f), tip, 0.055f);
                        Vector2 branchBase = new Vector2(0.5f + Mathf.Cos(a) * 0.24f, 0.5f + Mathf.Sin(a) * 0.24f);
                        Vector2 b1 = branchBase + new Vector2(Mathf.Cos(a + 0.7f), Mathf.Sin(a + 0.7f)) * 0.11f;
                        Vector2 b2 = branchBase + new Vector2(Mathf.Cos(a - 0.7f), Mathf.Sin(a - 0.7f)) * 0.11f;
                        DrawLine(buf, size, branchBase, b1, 0.042f);
                        DrawLine(buf, size, branchBase, b2, 0.042f);
                    }
                    break;

                case UIIconId.Sonar:
                    DrawCircle(buf, size, new Vector2(0.5f, 0.5f), 0.09f);
                    DrawRing(buf, size, new Vector2(0.5f, 0.5f), 0.23f, 0.055f, skipTop: false);
                    DrawRing(buf, size, new Vector2(0.5f, 0.5f), 0.38f, 0.055f, skipTop: false);
                    break;

                case UIIconId.Dash:
                    // Twin forward speed chevrons
                    DrawLine(buf, size, new Vector2(0.22f, 0.74f), new Vector2(0.48f, 0.50f), 0.08f);
                    DrawLine(buf, size, new Vector2(0.22f, 0.26f), new Vector2(0.48f, 0.50f), 0.08f);
                    DrawLine(buf, size, new Vector2(0.52f, 0.74f), new Vector2(0.78f, 0.50f), 0.08f);
                    DrawLine(buf, size, new Vector2(0.52f, 0.26f), new Vector2(0.78f, 0.50f), 0.08f);
                    break;

                case UIIconId.ReadyCheck:
                    DrawLine(buf, size, new Vector2(0.18f, 0.50f), new Vector2(0.42f, 0.26f), 0.09f);
                    DrawLine(buf, size, new Vector2(0.42f, 0.26f), new Vector2(0.82f, 0.74f), 0.09f);
                    break;

                case UIIconId.Crown:
                    DrawLine(buf, size, new Vector2(0.18f, 0.28f), new Vector2(0.82f, 0.28f), 0.08f);
                    DrawLine(buf, size, new Vector2(0.18f, 0.28f), new Vector2(0.18f, 0.68f), 0.07f);
                    DrawLine(buf, size, new Vector2(0.82f, 0.28f), new Vector2(0.82f, 0.68f), 0.07f);
                    DrawLine(buf, size, new Vector2(0.18f, 0.68f), new Vector2(0.36f, 0.46f), 0.07f);
                    DrawLine(buf, size, new Vector2(0.36f, 0.46f), new Vector2(0.50f, 0.74f), 0.07f);
                    DrawLine(buf, size, new Vector2(0.50f, 0.74f), new Vector2(0.64f, 0.46f), 0.07f);
                    DrawLine(buf, size, new Vector2(0.64f, 0.46f), new Vector2(0.82f, 0.68f), 0.07f);
                    break;

                case UIIconId.Copy:
                    DrawRectOutline(buf, size, 0.32f, 0.20f, 0.80f, 0.68f, 0.06f);
                    DrawLine(buf, size, new Vector2(0.20f, 0.32f), new Vector2(0.20f, 0.80f), 0.06f);
                    DrawLine(buf, size, new Vector2(0.20f, 0.80f), new Vector2(0.68f, 0.80f), 0.06f);
                    break;

                case UIIconId.Warning:
                    DrawLine(buf, size, new Vector2(0.50f, 0.84f), new Vector2(0.16f, 0.20f), 0.07f);
                    DrawLine(buf, size, new Vector2(0.50f, 0.84f), new Vector2(0.84f, 0.20f), 0.07f);
                    DrawLine(buf, size, new Vector2(0.16f, 0.20f), new Vector2(0.84f, 0.20f), 0.07f);
                    DrawLine(buf, size, new Vector2(0.50f, 0.62f), new Vector2(0.50f, 0.40f), 0.07f);
                    DrawCircle(buf, size, new Vector2(0.50f, 0.29f), 0.045f);
                    break;
            }

            Color32[] pixels = new Color32[size * size];
            for (int i = 0; i < buf.Length; i++)
            {
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(buf[i]) * 255f);
                pixels[i] = new Color32(255, 255, 255, a);
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Texture2D CreateBlankTexture(int w, int h, string name)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.name = name;
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            return tex;
        }

        private static void DrawCircle(float[] buf, int size, Vector2 center, float radius)
        {
            float pxRadius = radius * size;
            Vector2 c = center * size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), c);
                    float a = Mathf.Clamp01(pxRadius - d + 0.85f);
                    if (a > buf[y * size + x]) buf[y * size + x] = a;
                }
            }
        }

        private static void DrawRing(float[] buf, int size, Vector2 center, float radius, float thickness, bool skipTop)
        {
            float pxRadius = radius * size;
            float halfT = thickness * size * 0.5f;
            Vector2 c = center * size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - c;
                    if (skipTop && p.y > 0f && Mathf.Abs(p.x) < p.y * 0.65f) continue;
                    float d = Mathf.Abs(p.magnitude - pxRadius);
                    float a = Mathf.Clamp01(halfT - d + 0.85f);
                    if (a > buf[y * size + x]) buf[y * size + x] = a;
                }
            }
        }

        private static void DrawArc(float[] buf, int size, Vector2 center, float radius, float thickness, float startDeg, float endDeg)
        {
            float pxRadius = radius * size;
            float halfT = thickness * size * 0.5f;
            Vector2 c = center * size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - c;
                    float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                    if (ang < startDeg || ang > endDeg) continue;
                    float d = Mathf.Abs(p.magnitude - pxRadius);
                    float a = Mathf.Clamp01(halfT - d + 0.85f);
                    if (a > buf[y * size + x]) buf[y * size + x] = a;
                }
            }
        }

        private static void DrawLine(float[] buf, int size, Vector2 aNorm, Vector2 bNorm, float thickness)
        {
            Vector2 a = aNorm * size;
            Vector2 b = bNorm * size;
            Vector2 ab = b - a;
            float lenSq = Mathf.Max(0.0001f, ab.sqrMagnitude);
            float halfT = thickness * size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                    Vector2 closest = a + ab * t;
                    float d = Vector2.Distance(p, closest);
                    float alpha = Mathf.Clamp01(halfT - d + 0.85f);
                    if (alpha > buf[y * size + x]) buf[y * size + x] = alpha;
                }
            }
        }

        private static void DrawTriangle(float[] buf, int size, Vector2 v0, Vector2 v1, Vector2 v2)
        {
            Vector2 p0 = v0 * size, p1 = v1 * size, p2 = v2 * size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y);
                    float d1 = Cross(p - p1, p0 - p1);
                    float d2 = Cross(p - p2, p1 - p2);
                    float d3 = Cross(p - p0, p2 - p0);
                    bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
                    bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);
                    if (!(hasNeg && hasPos)) buf[y * size + x] = 1f;
                }
            }
        }

        private static void DrawRectOutline(float[] buf, int size, float x0, float y0, float x1, float y1, float t)
        {
            DrawLine(buf, size, new Vector2(x0, y0), new Vector2(x1, y0), t);
            DrawLine(buf, size, new Vector2(x1, y0), new Vector2(x1, y1), t);
            DrawLine(buf, size, new Vector2(x1, y1), new Vector2(x0, y1), t);
            DrawLine(buf, size, new Vector2(x0, y1), new Vector2(x0, y0), t);
        }

        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
