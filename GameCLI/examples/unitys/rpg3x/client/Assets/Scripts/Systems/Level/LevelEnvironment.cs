using System.Collections.Generic;
using Oathx.MapGen;
using UnityEngine;

/// <summary>Shared preview and runtime model lookup and pivot correction.</summary>
public static class LevelEnvironment
{
    private const string root = "Assets/Models/Miniwow/Optimized/";
    private static readonly Dictionary<string, string[]> models = new Dictionary<string, string[]>
    {
        { "Tree", new[] { "tree_897", "tree_1016", "tree_1069", "tree_1107", "tree_1178" } },
        { "Stone", new[] { "rock_837", "rock_859", "rock_877" } },
        { "Bush", new[] { "bush_1015", "bush_1021", "bush_1088" } },
        { "Tent", new[] { "tent_building-60018-f7fdfe66a4d7d11f467f" } },
        { "Fire", new[] { "fire_850" } },
        { "Tower", new[] { "tower_1030" } },
        { "Chest", new[] { "chest_832" } },
        { "Crate", new[] { "crate_1083" } }
    };

    public const string shared = root + "HomeShared.mat";

    public static string Key(MapPlacement item)
    {
        return models[item.kind][item.variant];
    }

    public static string Path(string key)
    {
        return root + key + ".asset";
    }

    public static void Place(GameObject node, Mesh mesh, MapPlacement item)
    {
        var bounds = mesh.bounds;
        float size = Mathf.Max(bounds.size.x, bounds.size.z);
        float scale = item.radius * 0.94f / size;
        var pivot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        node.transform.localScale = Vector3.one * scale;
        node.transform.rotation = Quaternion.Euler(0, item.yaw, 0);
        node.transform.position = LevelGround.Position(item.point) - node.transform.TransformVector(pivot);
    }
}
