using System;

namespace SlotGame
{
    public enum WinTier { None, Small, Big, Jackpot }

    public static class WinTiers
    {
        /// <summary>Thresholds are multipliers of the bet. A threshold of 0 turns that tier off.</summary>
        public static WinTier FromMultiplier(int multiplier, int bigAt, int jackpotAt)
        {
            if (multiplier <= 0) return WinTier.None;
            if (jackpotAt > 0 && multiplier >= jackpotAt) return WinTier.Jackpot;
            if (bigAt > 0 && multiplier >= bigAt) return WinTier.Big;
            return WinTier.Small;
        }
    }

    /// <summary>
    /// Camera shake driven by "trauma" (0 to 1). The offset grows with trauma squared, so small
    /// hits barely move the screen and big ones rattle it, and it decays on its own.
    /// </summary>
    public sealed class ShakeModel
    {
        public float Decay = 1.6f;       // trauma lost per second
        public float MaxOffset = 18f;    // pixels at full trauma
        public float MaxAngle = 1.6f;    // degrees at full trauma

        private float _time;

        public float Trauma { get; private set; }
        public float OffsetX { get; private set; }
        public float OffsetY { get; private set; }
        public float Angle { get; private set; }

        public void AddTrauma(float amount)
        {
            Trauma = Math.Min(1f, Math.Max(0f, Trauma + amount));
        }

        public void Update(float dt)
        {
            if (dt <= 0f) return;
            _time += dt;
            Trauma = Math.Max(0f, Trauma - Decay * dt);

            float s = Trauma * Trauma;
            OffsetX = MaxOffset * s * Noise(_time * 31f, 0f);
            OffsetY = MaxOffset * s * Noise(_time * 27f, 7.3f);
            Angle = MaxAngle * s * Noise(_time * 23f, 3.1f);
        }

        // Two sine waves with unrelated frequencies; stays inside [-1, 1].
        private static float Noise(float x, float seed)
        {
            return (float)(0.6 * Math.Sin(x + seed) + 0.4 * Math.Sin(x * 2.31 + seed * 1.7));
        }
    }

    public enum MarqueeMode { Idle, Spin, Win, Jackpot }

    /// <summary>Brightness and placement of the chase lights around the machine frame.</summary>
    public static class MarqueePattern
    {
        /// <summary>Brightness of bulb i of count at time t seconds, in [0, 1].</summary>
        public static float Brightness(int i, int count, float t, MarqueeMode mode)
        {
            float v;
            switch (mode)
            {
                case MarqueeMode.Spin:
                {
                    // A bright head runs around the frame with a fading tail behind it.
                    float head = (t * 18f) % count;
                    float behind = head - i;
                    if (behind < 0f) behind += count;
                    v = behind < 7f ? 1f - behind / 7f : 0.12f;
                    break;
                }
                case MarqueeMode.Win:
                    v = (((int)(t * 6f) + i) % 2 == 0) ? 1f : 0.25f;
                    break;
                case MarqueeMode.Jackpot:
                    v = (((int)(t * 12f) + (i % 2)) % 2 == 0) ? 1f : 0.1f;
                    break;
                default:
                    v = 0.4f + 0.25f * (float)Math.Sin(t * 1.5f + i * 0.6f);
                    break;
            }
            return Math.Max(0f, Math.Min(1f, v));
        }

        /// <summary>Places count points evenly along the outline of a rectangle centred on the origin, clockwise from the top left.</summary>
        public static void Positions(float width, float height, int count, float[] xs, float[] ys)
        {
            float perimeter = 2f * (width + height);
            float step = perimeter / count;
            for (int k = 0; k < count; k++)
            {
                float d = k * step;
                if (d < width) { xs[k] = -width / 2f + d; ys[k] = height / 2f; }
                else if (d < width + height) { xs[k] = width / 2f; ys[k] = height / 2f - (d - width); }
                else if (d < 2f * width + height) { xs[k] = width / 2f - (d - width - height); ys[k] = -height / 2f; }
                else { xs[k] = -width / 2f; ys[k] = -height / 2f + (d - 2f * width - height); }
            }
        }
    }
}
