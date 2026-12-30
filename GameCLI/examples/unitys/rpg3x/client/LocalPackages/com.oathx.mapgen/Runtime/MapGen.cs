using System;
using System.Collections.Generic;
using Oathx.Battle.Maths;
using Oathx.Pathfinder;

namespace Oathx.MapGen
{
    /// <summary>Build a connected strip of clearings before placing obstacles.</summary>
    public sealed partial class MapGen
    {
        private readonly MapData map;
        private readonly MapRandom random;
        private readonly byte[] ground;
        private readonly int bend;

        /// <summary>Map dimensions and all distances are in half-unit cells.</summary>
        public MapGen(int seed, int width, int height, int layout, int curvature)
        {
            if (width < 96 || width > 512 || height < 112 || height > 768 || layout < 0 || layout > 4)
                throw new ArgumentOutOfRangeException(nameof(width));

            map = new MapData { seed = seed, width = width, height = height, layout = layout };
            random = new MapRandom(seed);
            ground = new byte[width * height];
            bend = Math.Min(width / 4, Math.Max(0, curvature));
        }

        /// <summary>Reserve entry, clearings and optional side paths. Use once per map.</summary>
        public MapData Build(int count)
        {
            if (count < 2 || map.height < 34 + count * 38 || map.camps.Count != 0)
                throw new ArgumentException("Not enough room for the requested clearings.");

            int middle = map.width / 2;
            int sign = random.Range(0, 1) == 0 ? 1 : -1;
            map.start = new MapPoint(middle + random.Range(-10, 10), 12);
            var previous = map.start;
            for (int i = 0; i < count; i++)
            {
                int spread = Math.Max(2, bend / 3);
                int offset = map.layout == 0 ? random.Range(-spread, spread)
                    : sign * random.Range(bend / 2, bend);
                if (map.layout == 4 && i == count - 1)
                    offset = 0;

                int z = 12 + (map.height - 34) * (i + 1) / count;
                var center = new MapPoint(middle + offset, z);
                map.camps.Add(center);
                int midX = (previous.x + center.x) / 2;
                int midZ = (previous.z + center.z) / 2;
                var turn = new MapPoint(midX + random.Range(-spread, spread), midZ);
                Road(previous, turn);
                Road(turn, center);

                if (i == count / 2 && (map.layout == 2 || map.layout == 3))
                {
                    int side = midX < middle ? 1 : -1;
                    map.cache = new MapPoint(midX + side * Math.Min(38, middle - 12), midZ);
                    Road(previous, map.cache);
                    if (map.layout == 3)
                        Road(map.cache, center);

                    Circle(map.cache, 8, MapData.clearing);
                }

                previous = center;
                sign = -sign;
            }

            Circle(map.start, 10, MapData.clearing);
            foreach (var point in map.camps)
            {
                Circle(point, 20, MapData.grass);
                Circle(point, 13, MapData.clearing);
            }

            return map;
        }

        /// <summary>Reject intersecting footprints and locations outside the generated island.</summary>
        public bool Place(string kind, MapPoint point, int radius, int variant, int yaw)
        {
            if (radius <= 0 || !Fits(point, radius + 1, false))
                return false;

            foreach (var other in map.objects)
            {
                int spacing = other.radius + radius + 1;
                if (point.DistanceSquared(other.point) < spacing * spacing)
                    return false;
            }

            map.objects.Add(new MapPlacement
            {
                point = point, radius = radius, kind = kind, variant = variant, yaw = yaw
            });
            Circle(point, radius, MapData.blocked);
            return true;
        }

        /// <summary>Scatter a decorative resource pool outside the roads and encounter spaces.</summary>
        public void Scatter(string kind, int density, int variants, int minRadius, int maxRadius)
        {
            int attempts = map.width * map.height * density / 900;
            for (int i = 0; i < attempts; i++)
            {
                var point = new MapPoint(random.Range(0, map.width - 1), random.Range(0, map.height - 1));
                int radius = random.Range(minRadius, maxRadius);
                if (Fits(point, radius + 1, true))
                    Place(kind, point, radius, random.Range(0, variants - 1), random.Range(0, 359));
            }
        }

        /// <summary>Seal the occupancy data after all placements.</summary>
        public MapData Finish()
        {
            map.cells = Convert.ToBase64String(ground);
            return map;
        }

        /// <summary>Test each requested destination using the same A* service as Home.</summary>
        public static int Validate(MapData data, IEnumerable<MapPoint> destinations)
        {
            for (int i = 0; i < data.objects.Count; i++)
            {
                var a = data.objects[i];
                for (int j = i + 1; j < data.objects.Count; j++)
                {
                    var b = data.objects[j];
                    int sum = a.radius + b.radius;
                    if (a.point.DistanceSquared(b.point) < sum * sum)
                        throw new InvalidOperationException($"Seed {data.seed} overlaps {a.kind} and {b.kind}.");
                }
            }

            return ValidatePaths(data, destinations);
        }

        public static int ValidatePaths(MapData data, IEnumerable<MapPoint> destinations)
        {
            var service = new PathfinderService(data.CreateGrid(), new PathfinderOptions
            {
                avoidance = false,
                wallPenalty = f64.Zero
            });

            int checks = 0;
            foreach (var goal in destinations)
            {
                if (!service.TryFindPath(data.start.x, data.start.z, goal.x, goal.z, out _))
                    throw new InvalidOperationException($"Seed {data.seed} cannot reach ({goal.x}, {goal.z}).");

                checks++;
            }

            return checks;
        }

        private bool Fits(MapPoint point, int radius, bool grassOnly)
        {
            if (point.x < radius || point.z < radius || point.x + radius >= map.width || point.z + radius >= map.height)
                return false;

            for (int z = -radius; z <= radius; z++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    if (x * x + z * z > radius * radius)
                        continue;

                    byte tile = ground[(point.z + z) * map.width + point.x + x];
                    if (tile == 0 || (tile & MapData.blocked) != 0 || grassOnly && tile != MapData.grass)
                        return false;
                }
            }

            return true;
        }

        private void Road(MapPoint a, MapPoint b)
        {
            int dx = b.x - a.x;
            int dz = b.z - a.z;
            int steps = Math.Max(Math.Abs(dx), Math.Abs(dz));
            int shoulder = random.Range(20, 27);
            for (int i = 0; i <= steps; i++)
            {
                var point = new MapPoint(a.x + dx * i / steps, a.z + dz * i / steps);
                if (i % 6 == 0)
                {
                    shoulder = Math.Max(18, Math.Min(30, shoulder + random.Range(-4, 4)));
                    Circle(point, shoulder, MapData.grass);
                }

                Circle(point, 5, MapData.road);
            }
        }

        private void Circle(MapPoint center, int radius, byte tile)
        {
            for (int z = Math.Max(0, center.z - radius); z <= Math.Min(map.height - 1, center.z + radius); z++)
            {
                for (int x = Math.Max(0, center.x - radius); x <= Math.Min(map.width - 1, center.x + radius); x++)
                {
                    if (center.DistanceSquared(new MapPoint(x, z)) > radius * radius)
                        continue;

                    int index = z * map.width + x;
                    if (tile == MapData.blocked)
                        ground[index] |= tile;
                    else if (ground[index] < tile)
                        ground[index] = tile;
                }
            }
        }
    }
}
