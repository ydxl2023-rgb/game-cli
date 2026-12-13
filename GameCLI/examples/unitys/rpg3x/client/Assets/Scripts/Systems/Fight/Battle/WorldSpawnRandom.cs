using System;
using System.Collections.Generic;

namespace Oathx.Battle
{
    /// <summary>World-owned deterministic random selection for configured spawn pools.</summary>
    public sealed class WorldSpawnRandom
    {
        /// <summary>Exact generator checkpoint for the next spawn selection.</summary>
        public uint state
        { get; private set; }

        /// <summary>Create or restore the world generator.</summary>
        /// <param name="seed">Initial or saved state; zero is normalized to one.</param>
        public WorldSpawnRandom(uint seed)
        {
            state = seed == 0 ? 1 : seed;
        }

        /// <summary>Select without replacement, restarting the pool after each complete cycle.</summary>
        /// <param name="candidates">Stable ordered distinct configuration identities.</param>
        /// <param name="count">Requested number of selections.</param>
        /// <returns>Selected identities in deterministic spawn order.</returns>
        public int[] Select(IReadOnlyList<int> candidates, int count)
        {
            if (count < 0 || (count > 0 && candidates.Count == 0))
                throw new ArgumentOutOfRangeException(nameof(count));

            var result = new int[count];
            if (count == 0)
                return result;

            var pool = new int[candidates.Count];
            for (int offset = 0; offset < count;)
            {
                for (int index = 0; index < pool.Length; index++)
                    pool[index] = candidates[index];

                int length = Math.Min(pool.Length, count - offset);
                for (int index = 0; index < length; index++)
                {
                    int selected = index + (int)(Next() % (uint)(pool.Length - index));
                    result[offset++] = pool[selected];
                    pool[selected] = pool[index];
                }
            }

            return result;
        }

        /// <summary>Advance the same xorshift32 sequence used by battle effects.</summary>
        /// <returns>Next nonzero generator state.</returns>
        private uint Next()
        {
            uint value = state;
            value ^= value << 13;
            value ^= value >> 17;
            value ^= value << 5;
            state = value;

            return value;
        }
    }
}
