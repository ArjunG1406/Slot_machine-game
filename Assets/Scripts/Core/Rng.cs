using System;

namespace SlotGame
{
    /// <summary>Source of randomness. Tests inject a seeded one.</summary>
    public interface IRng
    {
        /// <summary>Uniform integer in [0, maxExclusive).</summary>
        int NextInt(int maxExclusive);

        /// <summary>Uniform double in [0, 1).</summary>
        double NextDouble();
    }

    /// <summary>System.Random behind IRng. The default constructor seeds from a fresh GUID.</summary>
    public sealed class RngService : IRng
    {
        private readonly Random _random;

        public RngService() : this(Guid.NewGuid().GetHashCode())
        {
        }

        public RngService(int seed)
        {
            _random = new Random(seed);
        }

        public int NextInt(int maxExclusive)
        {
            if (maxExclusive <= 0)
                throw new ArgumentOutOfRangeException("maxExclusive");
            return _random.Next(maxExclusive);
        }

        public double NextDouble()
        {
            return _random.NextDouble();
        }
    }
}
