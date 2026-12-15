using System;
using UnityEngine;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Draws simple stand-in symbols (256x256, transparent background) so the game runs before
    /// the real asset pack is imported. Drop a PNG with the same name into Assets/Art/Symbols to replace one.
    /// </summary>
    public static class PlaceholderArt
    {
        private const int Size = 256;

        public static Texture2D Draw(string symbolName)
        {
            var pixels = new Color[Size * Size];
            switch (symbolName)
            {
                case "Cherry": DrawCherry(pixels); break;
                case "Lemon": DrawLemon(pixels); break;
                case "Bell": DrawBell(pixels); break;
                case "Bar": DrawBar(pixels); break;
                case "Seven": DrawSeven(pixels); break;
                default: DrawUnknown(pixels, symbolName); break;
            }

            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }

        // ---- symbols (texture origin is bottom-left) ----

        private static void DrawCherry(Color[] px)
        {
            Color stem = Hex(0x6B8E23), dark = Hex(0x8B1A1A), red = Hex(0xE02424);
            Fill(px, Segment(92, 110, 132, 205, 9), stem);
            Fill(px, Segment(168, 112, 132, 205, 9), stem);
            Fill(px, Ellipse(158, 214, 34, 14), Hex(0x4CAF50));
            Fill(px, Circle(88, 82, 46), dark);
            Fill(px, Circle(168, 86, 46), dark);
            Fill(px, Circle(88, 82, 41), red);
            Fill(px, Circle(168, 86, 41), red);
            Fill(px, Circle(74, 98, 10), new Color(1f, 1f, 1f, 0.7f));
            Fill(px, Circle(154, 102, 10), new Color(1f, 1f, 1f, 0.7f));
        }

        private static void DrawLemon(Color[] px)
        {
            Fill(px, Circle(218, 128, 15), Hex(0xE0B800));
            Fill(px, Circle(38, 128, 15), Hex(0xE0B800));
            Fill(px, Ellipse(128, 128, 96, 68), Hex(0xE0B800));
            Fill(px, Ellipse(128, 128, 90, 62), Hex(0xFFE135));
            Fill(px, Ellipse(106, 152, 46, 18), new Color(1f, 1f, 1f, 0.45f));
            Fill(px, Ellipse(176, 206, 30, 12), Hex(0x4CAF50));
        }

        private static void DrawBell(Color[] px)
        {
            Color rim = Hex(0xB8860B), gold = Hex(0xFFC107), light = Hex(0xFFE082);
            Fill(px, Circle(128, 232, 12), rim);
            Fill(px, Circle(128, 52, 22), rim);
            var body = new[]
            {
                new Vector2(52, 72), new Vector2(204, 72), new Vector2(176, 130),
                new Vector2(168, 190), new Vector2(88, 190), new Vector2(80, 130)
            };
            Fill(px, Polygon(body), rim);
            Fill(px, Circle(128, 188, 50), rim);
            Fill(px, Polygon(Inset(body, 128, 132, 6)), gold);
            Fill(px, Circle(128, 188, 44), gold);
            Fill(px, Box(128, 76, 80, 12), rim);
            Fill(px, Ellipse(104, 168, 14, 36), new Color(light.r, light.g, light.b, 0.8f));
        }

        private static void DrawBar(Color[] px)
        {
            Fill(px, RoundBox(128, 128, 108, 64, 14), Color.white);
            Fill(px, RoundBox(128, 128, 101, 57, 10), Hex(0x14141F));
            Color stripe = Hex(0xFF3B3B);
            Fill(px, Box(128, 160, 74, 11), stripe);
            Fill(px, Box(128, 128, 74, 11), Color.white);
            Fill(px, Box(128, 96, 74, 11), stripe);
        }

        private static void DrawSeven(Color[] px)
        {
            Color gold = Hex(0xFFC107), red = Hex(0xE02424);
            Fill(px, RoundBox(128, 200, 84, 28, 10), gold);
            Fill(px, Segment(186, 196, 108, 44, 48), gold);
            Fill(px, RoundBox(128, 200, 76, 20, 8), red);
            Fill(px, Segment(186, 196, 108, 44, 34), red);
            Fill(px, Box(134, 128, 34, 8), gold);
        }

        private static void DrawUnknown(Color[] px, string name)
        {
            int h = (name ?? "").GetHashCode() & 0x7FFFFFFF;
            Color c = Color.HSVToRGB((h % 360) / 360f, 0.7f, 0.95f);
            Fill(px, Circle(128, 128, 92), Color.white);
            Fill(px, Circle(128, 128, 84), c);
        }

        // ---- signed distance shapes: negative inside, positive outside, in pixels ----

        private delegate float Sdf(float x, float y);

        private static Sdf Circle(float cx, float cy, float r)
        {
            return (x, y) => (float)Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - r;
        }

        private static Sdf Ellipse(float cx, float cy, float a, float b)
        {
            float m = Math.Min(a, b);
            return (x, y) =>
            {
                float dx = (x - cx) / a, dy = (y - cy) / b;
                return ((float)Math.Sqrt(dx * dx + dy * dy) - 1f) * m;
            };
        }

        private static Sdf Box(float cx, float cy, float hw, float hh)
        {
            return RoundBox(cx, cy, hw, hh, 0f);
        }

        private static Sdf RoundBox(float cx, float cy, float hw, float hh, float radius)
        {
            return (x, y) =>
            {
                float qx = Math.Abs(x - cx) - (hw - radius);
                float qy = Math.Abs(y - cy) - (hh - radius);
                float ox = Math.Max(qx, 0f), oy = Math.Max(qy, 0f);
                return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0f) - radius;
            };
        }

        private static Sdf Segment(float ax, float ay, float bx, float by, float thickness)
        {
            return (x, y) =>
            {
                float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
                float h = Math.Max(0f, Math.Min(1f, (pax * bax + pay * bay) / (bax * bax + bay * bay)));
                float dx = pax - bax * h, dy = pay - bay * h;
                return (float)Math.Sqrt(dx * dx + dy * dy) - thickness * 0.5f;
            };
        }

        private static Sdf Polygon(Vector2[] v)
        {
            return (x, y) =>
            {
                float d = (x - v[0].x) * (x - v[0].x) + (y - v[0].y) * (y - v[0].y);
                float s = 1f;
                for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
                {
                    float ex = v[j].x - v[i].x, ey = v[j].y - v[i].y;
                    float wx = x - v[i].x, wy = y - v[i].y;
                    float t = Math.Max(0f, Math.Min(1f, (wx * ex + wy * ey) / (ex * ex + ey * ey)));
                    float bx = wx - ex * t, by = wy - ey * t;
                    d = Math.Min(d, bx * bx + by * by);
                    bool c1 = y >= v[i].y, c2 = y < v[j].y, c3 = ex * wy > ey * wx;
                    if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
                }
                return s * (float)Math.Sqrt(d);
            };
        }

        // Moves every vertex toward a centre point by a fixed number of pixels.
        private static Vector2[] Inset(Vector2[] v, float cx, float cy, float amount)
        {
            var result = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                Vector2 dir = new Vector2(cx, cy) - v[i];
                result[i] = v[i] + dir.normalized * amount;
            }
            return result;
        }

        // ---- painting ----

        private static void Fill(Color[] px, Sdf shape, Color color)
        {
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float coverage = Mathf.Clamp01(0.5f - shape(x + 0.5f, y + 0.5f));
                    if (coverage <= 0f) continue;

                    float a = coverage * color.a;
                    Color dst = px[y * Size + x];
                    float outA = a + dst.a * (1f - a);
                    if (outA <= 0f) continue;

                    px[y * Size + x] = new Color(
                        (color.r * a + dst.r * dst.a * (1f - a)) / outA,
                        (color.g * a + dst.g * dst.a * (1f - a)) / outA,
                        (color.b * a + dst.b * dst.a * (1f - a)) / outA,
                        outA);
                }
            }
        }

        private static Color Hex(int rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }
    }
}
