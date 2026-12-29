using System;
using System.Collections.Generic;

namespace Oathx.MapGen
{
    /// <summary>Join distinct square rooms with a single continuous route in grid coordinates.</summary>
    public sealed partial class MapGen
    {
        /// <summary>Reserve the starting room and a self-avoiding chain of encounter rooms.</summary>
        public MapData BuildRooms(int count, int size)
        {
            int columns = map.width / size;
            int rows = map.height / size;
            if (size < 48 || count < 1 || count >= columns * rows || map.camps.Count != 0)
                throw new ArgumentException("Invalid room dimensions or count.");

            var route = new List<MapPoint>();
            var occupied = new bool[columns * rows];

            bool Extend(int x, int z)
            {
                if (x < 0 || z < 0 || x >= columns || z >= rows || occupied[z * columns + x])
                    return false;

                occupied[z * columns + x] = true;
                route.Add(new MapPoint(x * size + size / 2, z * size + size / 2));
                if (route.Count == count + 1)
                    return true;

                int direction = random.Range(0, 3);
                int step = random.Range(0, 1) == 0 ? 1 : 3;
                for (int i = 0; i < 4; i++)
                {
                    int side = (direction + i * step) % 4;
                    if (Extend(x + (side == 0 ? 1 : side == 2 ? -1 : 0),
                        z + (side == 1 ? 1 : side == 3 ? -1 : 0)))
                        return true;
                }

                route.RemoveAt(route.Count - 1);
                occupied[z * columns + x] = false;

                return false;
            }

            if (!Extend(0, 0))
                throw new InvalidOperationException("No connected room layout fits this grid.");

            map.start = route[0];
            for (int i = 0; i < route.Count; i++)
            {
                var center = route[i];
                Circle(center, size / 2 - 2, MapData.grass);
                Circle(center, i == 0 ? 9 : 20, MapData.clearing);
                if (i == 0)
                    continue;

                map.camps.Add(center);
                var previous = route[i - 1];
                for (int n = 0; n <= size; n++)
                {
                    var point = new MapPoint(previous.x + (center.x - previous.x) * n / size,
                        previous.z + (center.z - previous.z) * n / size);
                    Circle(point, 11, MapData.grass);
                    Circle(point, 5, MapData.road);
                }
            }

            return map;
        }
    }
}
