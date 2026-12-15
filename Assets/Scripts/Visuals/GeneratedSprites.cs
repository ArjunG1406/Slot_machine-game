using System;
using System.Collections.Generic;
using UnityEngine;

namespace SlotGame.Visuals
{
    public enum SpriteKind { Soft, Star, Coin, Square, Ball, Vignette, Veil, Noise0, Noise1, Noise2, Rounded }

    /// <summary>
    /// Sprites drawn in code the first time they are asked for. Nothing here is saved as an asset,
    /// so the lever, particles and filter never depend on imported files or serialized references.
    /// </summary>
    public static class GeneratedSprites
    {
        private static readonly Dictionary<SpriteKind, Sprite> Cache = new Dictionary<SpriteKind, Sprite>();

        private delegate Color Painter(float nx, float ny);

        public static Sprite Get(SpriteKind kind)
        {
            Sprite sprite;
            if (Cache.TryGetValue(kind, out sprite) && sprite != null) return sprite;

            sprite = Build(kind);
            Cache[kind] = sprite;
            return sprite;
        }

        private static Sprite Build(SpriteKind kind)
        {
            switch (kind)
            {
                case SpriteKind.Soft: return Make(64, Soft, Vector4.zero);
                case SpriteKind.Star: return Make(64, Star, Vector4.zero);
                case SpriteKind.Coin: return Make(64, Coin, Vector4.zero);
                case SpriteKind.Square: return Make(4, Solid, Vector4.zero);
                case SpriteKind.Ball: return Make(64, Ball, Vector4.zero);
                case SpriteKind.Vignette: return Make(256, Vignette, Vector4.zero);
                case SpriteKind.Veil: return Make(128, Veil, Vector4.zero);
                case SpriteKind.Noise0: return Make(128, NoisePainter(1), Vector4.zero);
                case SpriteKind.Noise1: return Make(128, NoisePainter(2), Vector4.zero);
                case SpriteKind.Noise2: return Make(128, NoisePainter(3), Vector4.zero);
                case SpriteKind.Rounded: return Make(32, Rounded, new Vector4(12f, 12f, 12f, 12f));
                default: return Make(4, Solid, Vector4.zero);
            }
        }

        private static Sprite Make(int size, Painter paint, Vector4 border)
        {
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    pixels[y * size + x] = paint(nx, ny);
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels(pixels);
            texture.Apply();
            texture.hideFlags = HideFlags.HideAndDontSave;

            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                                 SpriteMeshType.FullRect, border);
        }

        // ---- painters: nx, ny run from -1 to 1 across the sprite ----

        private static Color Solid(float nx, float ny)
        {
            return Color.white;
        }

        private static Color Soft(float nx, float ny)
        {
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            float a = Mathf.Clamp01(1f - r);
            return new Color(1f, 1f, 1f, a * a);
        }

        private static Color Star(float nx, float ny)
        {
            float d = Mathf.Sqrt(Mathf.Abs(nx)) + Mathf.Sqrt(Mathf.Abs(ny));
            float arms = Mathf.Clamp01(1f - d) * 1.4f;
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            float glow = Mathf.Pow(Mathf.Clamp01(1f - r), 3f) * 0.6f;
            return new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(arms, glow)));
        }

        private static Color Coin(float nx, float ny)
        {
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            if (r > 1f) return new Color(0f, 0f, 0f, 0f);

            float a = Mathf.Clamp01((0.97f - r) * 30f);
            Color c;
            if (r > 0.80f) c = new Color(0.75f, 0.52f, 0.10f);
            else if (r > 0.60f && r < 0.68f) c = new Color(0.80f, 0.58f, 0.12f);
            else c = new Color(1f, 0.84f, 0.25f);

            float shade = 1f + 0.18f * (-nx * 0.7f + ny * 0.7f);
            return new Color(c.r * shade, c.g * shade, c.b * shade, a);
        }

        private static Color Ball(float nx, float ny)
        {
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            if (r > 1f) return new Color(0f, 0f, 0f, 0f);

            float z = Mathf.Sqrt(Mathf.Max(0f, 1f - r * r));
            float diffuse = Mathf.Max(0f, nx * -0.4f + ny * 0.5f + z * 0.77f);
            float specular = Mathf.Pow(diffuse, 24f) * 0.8f;
            float light = 0.3f + 0.8f * diffuse;
            float a = Mathf.Clamp01((1f - r) * 24f);
            return new Color(0.92f * light + specular, 0.12f * light + specular, 0.14f * light + specular, a);
        }

        private static Color Vignette(float nx, float ny)
        {
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            float t = Mathf.Clamp01((r - 0.55f) / 0.7f);
            return new Color(0f, 0f, 0f, t * t * (3f - 2f * t) * 0.9f);
        }

        private static Color Veil(float nx, float ny)
        {
            float r = Mathf.Sqrt(nx * nx + ny * ny);
            float a = Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f);
            return new Color(1f, 0.9f, 0.7f, a);
        }

        private static Painter NoisePainter(int seed)
        {
            var rng = new System.Random(seed);
            return delegate (float nx, float ny)
            {
                float c = rng.NextDouble() < 0.5 ? 0f : 1f;
                float a = (float)(rng.NextDouble() * rng.NextDouble());
                return new Color(c, c, c, a);
            };
        }

        private static Color Rounded(float nx, float ny)
        {
            const float half = 16f, radius = 12f;
            float qx = Mathf.Abs(nx * half) - (half - radius);
            float qy = Mathf.Abs(ny * half) - (half - radius);
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
            return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
        }
    }
}
