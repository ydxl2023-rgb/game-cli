using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

namespace Oathx.MapGen
{
    /// <summary>Half-unit grid position. World positions are at cell centers.</summary>
    [Serializable]
    public struct MapPoint
    {
        public int x;
        public int z;

        public MapPoint(int column, int row)
        {
            x = column;
            z = row;
        }

        public int DistanceSquared(MapPoint other)
        {
            int dx = x - other.x;
            int dz = z - other.z;

            return dx * dx + dz * dz;
        }
    }

    /// <summary>Static footprint and art variant, expressed entirely in cells.</summary>
    [Serializable]
    public sealed class MapPlacement
    {
        public string kind;
        public int variant;
        public MapPoint point;
        public int radius;
        public int yaw;
    }

    /// <summary>Portable ground raster. Bit 7 blocks navigation, low bits select the surface.</summary>
    [Serializable]
    public sealed class MapData
    {
        public const byte blocked = 128;
        public const byte grass = 1;
        public const byte road = 2;
        public const byte clearing = 3;
        public const byte bank = 4;
        public const byte water = 5;
        public const byte deck = 6;
        public const byte wheat = 7;
        public const byte track = 8;

        public int seed;
        public int width;
        public int height;
        public int layout;
        public MapPoint start;
        public MapPoint cache;
        public List<MapPoint> camps = new List<MapPoint>();
        public List<MapPlacement> objects = new List<MapPlacement>();
        public string cells;

        /// <summary>Reconstruct a flat runtime grid without terrain sampling.</summary>
        public GridMap CreateGrid()
        {
            var bytes = Convert.FromBase64String(cells);
            if (bytes.Length != width * height)
                throw new FormatException("Map cell count does not match its dimensions.");

            var open = new bool[bytes.Length];
            for (int i = 0; i < open.Length; i++)
                open[i] = bytes[i] != 0 && (bytes[i] & blocked) == 0;

            return new GridMap(width, height, f64.FromFloat(0.5f), default, open,
                new f64[open.Length], f64.Zero, true);
        }
    }

    /// <summary>Stable integer stream independent of Unity and System.Random implementations.</summary>
    public sealed class MapRandom
    {
        private uint state;

        public MapRandom(int seed)
        {
            state = unchecked((uint)seed);
        }

        /// <summary>Inclusive integer bounds.</summary>
        public int Range(int low, int high)
        {
            if (high < low)
                throw new ArgumentOutOfRangeException(nameof(high));

            state = unchecked(1664525u * state + 1013904223u);
            return low + (int)(((ulong)state * (uint)(high - low + 1)) >> 32);
        }
    }
}
