using System;

namespace SlotGame
{
    public enum ParticleKind { Soft, Star, Coin, Square }

    /// <summary>
    /// Fixed-size particle pool in plain arrays. Positions are in canvas units, y up.
    /// The Unity side reads the arrays each frame and draws one image per live particle.
    /// </summary>
    public sealed class ParticleSim
    {
        public readonly int Capacity;

        public readonly bool[] Alive;
        public readonly ParticleKind[] Kind;
        public readonly float[] X, Y, Vx, Vy;
        public readonly float[] Life, MaxLife, Size, Rot, Spin;
        public readonly float[] R, G, B, A0;
        public readonly float[] Gravity, Drag;

        private int _next;

        public int AliveCount { get; private set; }

        public ParticleSim(int capacity)
        {
            if (capacity <= 0) throw new ArgumentOutOfRangeException("capacity");
            Capacity = capacity;
            Alive = new bool[capacity];
            Kind = new ParticleKind[capacity];
            X = new float[capacity]; Y = new float[capacity];
            Vx = new float[capacity]; Vy = new float[capacity];
            Life = new float[capacity]; MaxLife = new float[capacity];
            Size = new float[capacity]; Rot = new float[capacity]; Spin = new float[capacity];
            R = new float[capacity]; G = new float[capacity]; B = new float[capacity]; A0 = new float[capacity];
            Gravity = new float[capacity]; Drag = new float[capacity];
        }

        /// <summary>Adds one particle. Returns its slot, or -1 when the pool is full.</summary>
        public int Emit(ParticleKind kind, float x, float y, float vx, float vy, float life, float size,
                        float r, float g, float b, float a, float gravity, float drag, float rot, float spin)
        {
            for (int n = 0; n < Capacity; n++)
            {
                int i = (_next + n) % Capacity;
                if (Alive[i]) continue;

                Alive[i] = true;
                Kind[i] = kind;
                X[i] = x; Y[i] = y; Vx[i] = vx; Vy[i] = vy;
                Life[i] = life; MaxLife[i] = life;
                Size[i] = size; Rot[i] = rot; Spin[i] = spin;
                R[i] = r; G[i] = g; B[i] = b; A0[i] = a;
                Gravity[i] = gravity; Drag[i] = drag;
                _next = (i + 1) % Capacity;
                AliveCount++;
                return i;
            }
            return -1;
        }

        public void Update(float dt)
        {
            if (dt <= 0f) return;
            for (int i = 0; i < Capacity; i++)
            {
                if (!Alive[i]) continue;

                Life[i] -= dt;
                if (Life[i] <= 0f)
                {
                    Alive[i] = false;
                    AliveCount--;
                    continue;
                }

                Vy[i] -= Gravity[i] * dt;
                if (Drag[i] > 0f)
                {
                    float f = Math.Max(0f, 1f - Drag[i] * dt);
                    Vx[i] *= f;
                    Vy[i] *= f;
                }
                X[i] += Vx[i] * dt;
                Y[i] += Vy[i] * dt;
                Rot[i] += Spin[i] * dt;
            }
        }

        /// <summary>0 when born, 1 at the end of its life.</summary>
        public float Progress(int i)
        {
            return 1f - Life[i] / MaxLife[i];
        }

        /// <summary>Opacity with a short fade-in and a fade-out over the last 30 % of life.</summary>
        public float Alpha(int i)
        {
            float t = Life[i] / MaxLife[i];
            float fadeOut = t < 0.3f ? t / 0.3f : 1f;
            float p = 1f - t;
            float fadeIn = p < 0.08f ? p / 0.08f : 1f;
            return A0[i] * fadeIn * fadeOut;
        }

        public void Clear()
        {
            for (int i = 0; i < Capacity; i++) Alive[i] = false;
            AliveCount = 0;
        }
    }

    /// <summary>Describes a group of particles thrown out together.</summary>
    public sealed class BurstSpec
    {
        public ParticleKind Kind = ParticleKind.Soft;
        public int Count = 10;
        public float SpreadX, SpreadY;            // random offset around the origin
        public float AngleMin = 0f, AngleMax = 360f; // degrees, 90 is straight up
        public float SpeedMin = 100f, SpeedMax = 300f;
        public float LifeMin = 0.6f, LifeMax = 1f;
        public float SizeMin = 20f, SizeMax = 40f;
        public float R = 1f, G = 1f, B = 1f, A = 1f;
        public float[] Palette;                   // flat r,g,b triplets; overrides R,G,B when set
        public float Gravity, Drag;
        public float SpinMax;                     // radians per second, random sign
    }

    public static class ParticleBurst
    {
        private const float DegToRad = (float)(Math.PI / 180.0);

        public static void Emit(ParticleSim sim, IRng rng, BurstSpec s, float x, float y)
        {
            for (int n = 0; n < s.Count; n++)
            {
                float angle = Lerp(s.AngleMin, s.AngleMax, (float)rng.NextDouble()) * DegToRad;
                float speed = Lerp(s.SpeedMin, s.SpeedMax, (float)rng.NextDouble());
                float life = Lerp(s.LifeMin, s.LifeMax, (float)rng.NextDouble());
                float size = Lerp(s.SizeMin, s.SizeMax, (float)rng.NextDouble());
                float px = x + Lerp(-s.SpreadX, s.SpreadX, (float)rng.NextDouble());
                float py = y + Lerp(-s.SpreadY, s.SpreadY, (float)rng.NextDouble());
                float spin = Lerp(-s.SpinMax, s.SpinMax, (float)rng.NextDouble());
                float rot = (float)(rng.NextDouble() * Math.PI * 2.0);

                float r = s.R, g = s.G, b = s.B;
                if (s.Palette != null && s.Palette.Length >= 3)
                {
                    int k = rng.NextInt(s.Palette.Length / 3) * 3;
                    r = s.Palette[k]; g = s.Palette[k + 1]; b = s.Palette[k + 2];
                }

                sim.Emit(s.Kind, px, py,
                         (float)Math.Cos(angle) * speed, (float)Math.Sin(angle) * speed,
                         life, size, r, g, b, s.A, s.Gravity, s.Drag, rot, spin);
            }
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }
    }
}
