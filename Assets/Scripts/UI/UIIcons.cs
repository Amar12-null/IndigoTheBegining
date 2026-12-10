using System;
using System.Collections.Generic;
using UnityEngine;

namespace Indigo.UI
{
    /// <summary>
    /// One icon family drawn in code: solid, rounded glyphs on a 128px grid, white so Image.color tints them.
    /// The four drink icons differ in silhouette as well as colour (small cup, mug, foamed cup, layered glass).
    /// </summary>
    public static class UIIcons
    {
        const int Size = 128;
        const int SS = 4; // supersamples per axis for anti-aliasing

        static readonly Dictionary<string, Sprite> _cache = new Dictionary<string, Sprite>();

        public static Sprite Coin  => Get("coin",  (u, v) => Circle(u, v, .5f, .5f, .42f) && !Ring(u, v, .5f, .5f, .28f, .035f));
        public static Sprite Star  => Get("star",  StarShape);
        public static Sprite Clock => Get("clock", (u, v) => Ring(u, v, .5f, .5f, .36f, .065f)
                                                          || Segment(u, v, .5f, .5f, .5f, .74f, .055f)
                                                          || Segment(u, v, .5f, .5f, .68f, .5f, .055f));
        public static Sprite Check => Get("check", (u, v) => Segment(u, v, .20f, .52f, .41f, .30f, .085f)
                                                          || Segment(u, v, .41f, .30f, .82f, .74f, .085f));
        public static Sprite Cross => Get("cross", (u, v) => Segment(u, v, .26f, .26f, .74f, .74f, .08f)
                                                          || Segment(u, v, .26f, .74f, .74f, .26f, .08f));
        public static Sprite Lock  => Get("lock",  (u, v) => RoundRect(u, v, .22f, .12f, .78f, .56f, .08f)
                                                          || (Ring(u, v, .5f, .58f, .18f, .055f) && v > .56f));
        public static Sprite Chevron => Get("chevron", (u, v) => Segment(u, v, .20f, .62f, .5f, .30f, .09f)
                                                              || Segment(u, v, .5f, .30f, .80f, .62f, .09f));
        public static Sprite Dot   => Get("dot",   (u, v) => Circle(u, v, .5f, .5f, .46f));

        public static Sprite Espresso => Get("espresso", (u, v) => Saucer(u, v)
            || Trapezoid(u, v, .46f, .22f, .50f, .17f, .23f)
            || (Ring(u, v, .71f, .37f, .08f, .03f) && u > .66f));

        public static Sprite Americano => Get("americano", (u, v) => Saucer(u, v)
            || RoundRect(u, v, .26f, .22f, .66f, .78f, .06f)
            || (Ring(u, v, .68f, .52f, .13f, .04f) && u > .64f));

        public static Sprite Cappuccino => Get("cappuccino", (u, v) => Saucer(u, v)
            || Trapezoid(u, v, .46f, .22f, .47f, .20f, .30f)
            || (Ellipse(u, v, .46f, .47f, .29f, .17f) && v >= .47f)
            || (Ring(u, v, .79f, .36f, .08f, .03f) && u > .75f));

        public static Sprite Latte => Get("latte", (u, v) =>
            (Trapezoid(u, v, .46f, .14f, .80f, .14f, .19f) && !(v > .50f && v < .54f))
            || Segment(u, v, .54f, .70f, .70f, .95f, .03f));

        /// <summary>Icon for a drink by enum name (Espresso, Americano, Cappuccino, Latte); null when unknown.</summary>
        public static Sprite Drink(string drinkName)
        {
            switch (drinkName)
            {
                case "Espresso":   return Espresso;
                case "Americano":  return Americano;
                case "Cappuccino": return Cappuccino;
                case "Latte":      return Latte;
                default:           return null;
            }
        }

        static Sprite Get(string key, Func<float, float, bool> inside)
        {
            if (_cache.TryGetValue(key, out var s) && s != null) return s;

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                name = "Icon_" + key,
            };
            var px = new Color32[Size * Size];
            const float step = 1f / (Size * SS);
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < SS; sy++)
                for (int sx = 0; sx < SS; sx++)
                {
                    float u = (x * SS + sx + 0.5f) * step;
                    float v = (y * SS + sy + 0.5f) * step;
                    if (inside(u, v)) hits++;
                }
                px[y * Size + x] = new Color32(255, 255, 255, (byte)(255 * hits / (SS * SS)));
            }
            tex.SetPixels32(px);
            tex.Apply(true, true);

            s = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 100f);
            s.name = key;
            _cache[key] = s;
            return s;
        }

        // ── shape helpers, (u, v) in 0..1 with v pointing up ─────────────────────────

        static bool Saucer(float u, float v) => RoundRect(u, v, .12f, .11f, .84f, .18f, .035f);

        static bool Circle(float u, float v, float cx, float cy, float r)
            => (u - cx) * (u - cx) + (v - cy) * (v - cy) <= r * r;

        static bool Ellipse(float u, float v, float cx, float cy, float rx, float ry)
        {
            float dx = (u - cx) / rx, dy = (v - cy) / ry;
            return dx * dx + dy * dy <= 1f;
        }

        static bool Ring(float u, float v, float cx, float cy, float r, float halfWidth)
        {
            float d = Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy));
            return Mathf.Abs(d - r) <= halfWidth;
        }

        static bool RoundRect(float u, float v, float x0, float y0, float x1, float y1, float r)
        {
            if (u < x0 || u > x1 || v < y0 || v > y1) return false;
            float cx = Mathf.Clamp(u, x0 + r, x1 - r), cy = Mathf.Clamp(v, y0 + r, y1 - r);
            return (u - cx) * (u - cx) + (v - cy) * (v - cy) <= r * r;
        }

        /// <summary>Vertical trapezoid centred on cx: halfBottom wide at yBottom, halfTop wide at yTop.</summary>
        static bool Trapezoid(float u, float v, float cx, float yBottom, float yTop, float halfBottom, float halfTop)
        {
            if (v < yBottom || v > yTop) return false;
            float half = Mathf.Lerp(halfBottom, halfTop, (v - yBottom) / (yTop - yBottom));
            return Mathf.Abs(u - cx) <= half;
        }

        static bool Segment(float u, float v, float ax, float ay, float bx, float by, float halfWidth)
        {
            float px = u - ax, py = v - ay, dx = bx - ax, dy = by - ay;
            float t = Mathf.Clamp01((px * dx + py * dy) / (dx * dx + dy * dy));
            float ex = px - dx * t, ey = py - dy * t;
            return ex * ex + ey * ey <= halfWidth * halfWidth;
        }

        static bool StarShape(float u, float v)
        {
            // 5-point star, point-in-polygon over its 10 vertices
            const int n = 10;
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                StarVertex(i, out float xi, out float yi);
                StarVertex(j, out float xj, out float yj);
                if ((yi > v) != (yj > v) && u < (xj - xi) * (v - yi) / (yj - yi) + xi) inside = !inside;
            }
            return inside;
        }

        static void StarVertex(int i, out float x, out float y)
        {
            float r = (i % 2 == 0) ? .46f : .20f;
            float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
            x = .5f + r * Mathf.Cos(a);
            y = .48f + r * Mathf.Sin(a);
        }
    }
}
