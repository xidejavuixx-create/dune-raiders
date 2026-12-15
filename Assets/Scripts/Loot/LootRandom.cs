using System;

namespace DuneRaiders.Loot
{
    /// <summary>Seeded, portable RNG (xorshift128+) so server and tests produce identical rolls for a seed.</summary>
    public sealed class LootRandom
    {
        ulong _s0, _s1;

        public LootRandom(ulong seed)
        {
            // splitmix64 to spread the seed
            _s0 = SplitMix(ref seed);
            _s1 = SplitMix(ref seed);
            if (_s0 == 0 && _s1 == 0) _s1 = 1;
        }

        static ulong SplitMix(ref ulong x)
        {
            ulong z = x += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        public ulong NextULong()
        {
            ulong s1 = _s0, s0 = _s1;
            _s0 = s0;
            s1 ^= s1 << 23;
            _s1 = s1 ^ s0 ^ (s1 >> 17) ^ (s0 >> 26);
            return _s1 + s0;
        }

        /// <summary>Uniform in [0, 1).</summary>
        public double NextDouble() => (NextULong() >> 11) * (1.0 / (1UL << 53));

        /// <summary>Uniform integer in [min, max] inclusive.</summary>
        public int Range(int min, int max)
        {
            if (max < min) throw new ArgumentException("max < min");
            return min + (int)(NextDouble() * (max - min + 1));
        }
    }
}
