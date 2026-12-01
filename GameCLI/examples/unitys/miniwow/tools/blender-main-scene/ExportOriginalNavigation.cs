using System;
using System.IO;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;

// External read-only exporter. Loaded into the Editor without adding scripts to Assets.
public static class MiniwowBlenderNavigationExportV3
{
    [Serializable]
    public class Packet
    {
        public Vector3[] vertices;
        public int[] indices;
        public int[] areas;
        public bool[] reachableFromOriginalSpawn;
        public Vector3 originalSpawnOnNavigation;
        public string sourceAsset;
        public string note;
    }

    public static string Export(string outputDirectory)
    {
        string path = "Assets/Data/Scenes/Town/OriginalTownNavigation.asset";
        NavMeshData original = (NavMeshData)AssetDatabase.LoadAssetAtPath(path, typeof(NavMeshData));
        if (original == null) throw new InvalidOperationException("Original navigation asset is missing.");
        if (NavMesh.CalculateTriangulation().vertices.Length != 0)
            throw new InvalidOperationException("Active navigation detected. Refusing to combine it with the source export.");
        NavMeshTriangulation nav;
        Packet packet = new Packet();
        NavMeshDataInstance registration = NavMesh.AddNavMeshData(original);
        try
        {
            nav = NavMesh.CalculateTriangulation();
            NavMeshQueryFilter filter = new NavMeshQueryFilter();
            filter.agentTypeID = -1923039037; // Verified source NavMeshData.m_AgentTypeID.
            filter.areaMask = NavMesh.AllAreas;
            NavMeshHit start;
            if (!NavMesh.SamplePosition(new Vector3(-23.90721f, 35.17353f, 14.11279f), out start, 1f, filter))
                throw new InvalidOperationException("Original spawn is outside original navigation.");
            packet.originalSpawnOnNavigation = start.position;
            packet.reachableFromOriginalSpawn = new bool[nav.indices.Length / 3];
            NavMeshPath route = new NavMeshPath();
            for (int i = 0; i < nav.indices.Length; i += 3)
            {
                Vector3 center = (nav.vertices[nav.indices[i]] + nav.vertices[nav.indices[i+1]] + nav.vertices[nav.indices[i+2]]) / 3f;
                packet.reachableFromOriginalSpawn[i/3] = NavMesh.CalculatePath(start.position, center, filter, route) && route.status == NavMeshPathStatus.PathComplete;
            }
        }
        finally { registration.Remove(); }
        packet.vertices = nav.vertices;
        packet.indices = nav.indices;
        packet.areas = nav.areas;
        packet.sourceAsset = path;
        packet.note = "Original asset temporarily registered alone, triangulated through Unity, then removed. No rebake or scene change.";
        Directory.CreateDirectory(outputDirectory);
        File.WriteAllText(Path.Combine(outputDirectory, "original-nav-triangulation.json"), JsonUtility.ToJson(packet, true));
        File.WriteAllText(Path.Combine(outputDirectory, "original-nav-asset-readback.json"), EditorJsonUtility.ToJson(original, true));
        return "Exported " + nav.vertices.Length + " vertices, " + nav.indices.Length / 3 + " triangles. Scene unchanged.";
    }
}
