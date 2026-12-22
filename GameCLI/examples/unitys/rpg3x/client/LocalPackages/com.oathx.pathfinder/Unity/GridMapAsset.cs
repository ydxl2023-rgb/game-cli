using System;
using Oathx.Battle.Maths;
using UnityEngine;

namespace Oathx.Pathfinder
{
    /// <summary>Unity storage adapter for a pure fixed-point navigation grid.</summary>
    public sealed class GridMapAsset : ScriptableObject
    {
        /// <summary>Serialized format version.</summary>
        [SerializeField]
        private int version = 1;

        /// <summary>Number of cells along X.</summary>
        [SerializeField]
        private int width;

        /// <summary>Number of cells along Z.</summary>
        [SerializeField]
        private int height;

        /// <summary>Cell size in Q32.32 units.</summary>
        [SerializeField]
        private long cellSize;

        /// <summary>World origin X in Q32.32 units.</summary>
        [SerializeField]
        private long originX;

        /// <summary>World origin Y in Q32.32 units.</summary>
        [SerializeField]
        private long originY;

        /// <summary>World origin Z in Q32.32 units.</summary>
        [SerializeField]
        private long originZ;

        /// <summary>Maximum elevation change between adjacent cells.</summary>
        [SerializeField]
        private long maxStep;

        /// <summary>Whether diagonal movement is permitted.</summary>
        [SerializeField]
        private bool diagonal;

        /// <summary>Walkability in row-major order.</summary>
        [SerializeField]
        private bool[] walkable = Array.Empty<bool>();

        /// <summary>Absolute ground elevations in Q32.32 units.</summary>
        [SerializeField]
        private long[] heights = Array.Empty<long>();

        /// <summary>Copy a grid into serialized storage.</summary>
        /// <param name="map">Validated navigation map.</param>
        public void Initialize(GridMap map)
        {
            version = 1;
            width = map.width;
            height = map.height;
            cellSize = map.cellSize.Raw;
            originX = map.origin.RawX;
            originY = map.origin.RawY;
            originZ = map.origin.RawZ;
            maxStep = map.maxStep.Raw;
            diagonal = map.diagonal;
            walkable = new bool[checked(width * height)];
            heights = new long[walkable.Length];
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    int index = z * width + x;
                    walkable[index] = map.IsWalkable(x, z);
                    heights[index] = map.GetHeight(x, z).Raw;
                }
            }
        }

        /// <summary>Create an independent runtime map without Unity references.</summary>
        /// <returns>Immutable grid usable by Battle or a standalone host.</returns>
        public GridMap CreateMap()
        {
            return CreateMap(null);
        }

        /// <summary>Restore ground cells whose occupancy is owned by the runtime.</summary>
        public GridMap CreateMap(System.Collections.Generic.IEnumerable<F64Vector3D> dynamicGround)
        {
            if (version != 1)
                throw new InvalidOperationException("Unsupported grid asset version.");
            if (width <= 0 || height <= 0 || heights.Length != checked(width * height))
                throw new InvalidOperationException("Invalid grid asset dimensions.");
            var elevations = new f64[heights.Length];
            for (int index = 0; index < elevations.Length; index++)
                elevations[index] = f64.FromRaw(heights[index]);

            var flags = walkable;
            if (dynamicGround != null)
            {
                flags = (bool[])walkable.Clone();
                foreach (var point in dynamicGround)
                {
                    long x = (point.RawX - originX) / cellSize;
                    long z = (point.RawZ - originZ) / cellSize;
                    if (point.RawX >= originX && point.RawZ >= originZ && x < width && z < height)
                        flags[z * width + x] = true;
                }
            }

            return new GridMap(width, height, f64.FromRaw(cellSize),
                F64Vector3D.FromRaw(originX, originY, originZ), flags, elevations,
                f64.FromRaw(maxStep), diagonal);
        }
    }
}
