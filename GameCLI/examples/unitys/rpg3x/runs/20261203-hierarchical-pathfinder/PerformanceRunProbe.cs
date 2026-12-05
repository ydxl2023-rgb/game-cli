using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Oathx.Pathfinder.Samples;
[InitializeOnLoad]
public static class PerformanceRunProbe
{
    static PerformanceRunProbe() { EditorApplication.update += Run; }
    static void Run()
    {
        if (EditorApplication.isPlaying && File.Exists("Library/PatrolProbe.request"))
        {
            var demo = UnityEngine.Object.FindObjectOfType<PathfinderPerformanceDemo>();
            if (demo != null)
            {
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var agents = (Oathx.Pathfinder.GridAIAgent[])typeof(PathfinderPerformanceDemo).GetField("agents",flags).GetValue(demo);
                if (agents != null)
                {
                    int reached=0;
                    int moving=0;
                    foreach(var agent in agents)
                    {
                        reached += agent.reachedCount;
                        if (!agent.needsPath) moving++;
                    }
                    if(reached>0 && moving>0)
                    {
                        File.WriteAllText("Library/PatrolProbe.results.txt",$"PASS agents={agents.Length} completedRoutes={reached} moving={moving}");
                        File.Delete("Library/PatrolProbe.request");
                    }
                }
            }
        }
        const string request = "Library/PerformanceRunProbe.request";
        if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(request)) return;
        string mode = File.ReadAllText(request).Trim();
        File.Delete(request);
        try
        {
            const string sample = "Packages/com.oathx.pathfinder/Samples/Performance/Scenes/PathfinderPerformance.unity";
            var current = SceneManager.GetActiveScene();
            if (current.isDirty && current.path != sample) throw new Exception("Unsaved scene changes; test will not replace the current scene.");
            PerformanceSceneBuilder.CreateScene();
            if(mode == "create") return;
            EditorSceneManager.OpenScene(sample);
            var demo = UnityEngine.Object.FindObjectOfType<PathfinderPerformanceDemo>();
            var data = new SerializedObject(demo);
            data.FindProperty("gridWidth").intValue = 500;
            data.FindProperty("gridHeight").intValue = 500;
            data.FindProperty("sampleCount").intValue = 200;
            data.FindProperty("searchMode").enumValueIndex = mode == "standard" ? 0 : 1;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorApplication.isPlaying = true;
        }
        catch(Exception e) { File.WriteAllText("Library/PerformanceRunProbe.error.txt",e.ToString()); }
    }
}



