using System.Collections.Generic;
using Oathx.MapGen;
using UnityEngine;

/// <summary>Shared preview and runtime model lookup and pivot correction.</summary>
public static class LevelEnvironment
{
    private const string root = "Assets/Models/Miniwow/Optimized/";
    private static readonly Dictionary<string, string[]> models = new Dictionary<string, string[]>
    {
        { "Tree", new[] { "tree_897", "tree_1016", "tree_1069", "tree_1107", "tree_1178", "pine_1000", "pine_1079" } },
        { "Stone", new[] { "rock_837", "rock_859", "rock_877" } },
        { "Bush", new[] { "bush_1015", "bush_1021", "bush_1088" } },
        { "Barrel", new[] { "barrel_820" } },
        { "Wall", new[] { "stonewall_913" } },
        { "Mine", new[] { "GoldMine" } },
        { "Inn", new[] { "Repaired/inn_building-60017-a9475773f2cb3492caff_repaired" } },
        { "Shop", new[] { "Repaired/shop_gabled_building-60019_repaired" } },
        { "Hall", new[] { "Repaired/jeweler_building-60016-6034b8473a1e7dfc69d3_repaired" } },
        { "Mill", new[] { "Repaired/LumberMillIntact" } },
        { "Logs", new[] { "Repaired/LogBundle" } },
        { "Forge", new[] { "Repaired/forge_building-60002-39e3cc643c9f9b0e5f63_repaired" } },
        { "Tent", new[] { "Repaired/tent_building-60018-f7fdfe66a4d7d11f467f_repaired" } },
        { "Fence", new[] { "ironfence_1010" } },
        { "Signpost", new[] { "sign_1046" } },
        { "Grave", new[] { "grave_1007", "grave_1098", "grave_1133" } },
        { "Deadwood", new[] { "dead_1003", "dead_1011", "dead_1062" } },
        { "RuinedInn", new[] { "inn_building-60017-a9475773f2cb3492caff" } },
        { "RuinedShop", new[] { "pavilion_building-60019-6ee9c9e9301a0aa97d23" } },
        { "RuinedTent", new[] { "tent_building-60018-f7fdfe66a4d7d11f467f" } },
        { "HayBales", new[] { "Wilds/HayBales" } },
        { "FallenHall", new[] { "Wilds/FallenHall" } },
        { "BrokenArch", new[] { "Wilds/BrokenArch" } },
        { "CrystalOre", new[] { "Wilds/CrystalOre" } },
        { "Palisade", new[] { "Wilds/Palisade" } },
        { "BerryLeaves", new[] { "Wilds/BerryLeaves" } },
        { "Peacebloom", new[] { "Wilds/Peacebloom" } },
        { "Silverleaf", new[] { "Wilds/Silverleaf" } },
        { "Earthroot", new[] { "Wilds/Earthroot" } },
        { "Mageroyal", new[] { "Wilds/Mageroyal" } },
        { "Briarthorn", new[] { "Wilds/Briarthorn" } },
        { "Marigold", new[] { "Wilds/Marigold" } },
        { "Mushroom", new[] { "Wilds/Mushroom" } },
        { "Oak", new[] { "Wilds/Oak0", "Wilds/Oak1", "Wilds/Oak2", "Wilds/Oak3", "Wilds/Oak4" } },
        { "Hedge", new[] { "Wilds/Hedge0", "Wilds/Hedge1", "Wilds/Hedge2", "Wilds/Hedge3", "Wilds/Hedge4" } },
        { "Fire", new[] { "fire_850" } },
        { "Tower", new[] { "tower_1030" } },
        { "Chest", new[] { "chest_832" } },
        { "Crate", new[] { "crate_1083" } }
    };

    public const string shared = root + "HomeShared.mat";

    public static void AttachWalls(GameObject node, Mesh mesh, Material stone)
    {
        node.AddComponent<MeshFilter>().sharedMesh = mesh;
        var view = node.AddComponent<MeshRenderer>();
        view.sharedMaterial = stone;
        view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    /// <summary>Resolve authored meshes independently of hierarchy names.</summary>
    /// <returns>Model kinds and variants indexed by asset path.</returns>
    public static Dictionary<string, MapPlacement> ModelIndex()
    {
        var index = new Dictionary<string, MapPlacement>();
        foreach (var pair in models)
        {
            for (int i = 0; i < pair.Value.Length; i++)
                index.Add(Path(pair.Value[i]), new MapPlacement { kind = pair.Key, variant = i });
        }

        return index;
    }

    public static string Key(MapPlacement item)
    {
        return models[item.kind][item.variant];
    }

    public static string Path(string key)
    {
        if (key.StartsWith("Wilds/"))
            return "Assets/Models/" + key + ".asset";

        if (key == "GoldMine")
            return "Assets/Models/GoldMine/GoldMine.asset";

        return (key.StartsWith("Repaired/") ? "Assets/Models/Miniwow/" : root) + key + ".asset";
    }

    public static string MaterialPath(string key)
    {
        if (key.StartsWith("Wilds/"))
            return "Assets/Models/Wilds/Wilds.mat";

        if (key == "GoldMine")
            return "Assets/Data/Levels/LevelMine.mat";

        return key.StartsWith("Repaired/") ? "Assets/Models/Miniwow/Repaired/RepairedShared.mat" : shared;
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
