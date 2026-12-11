using System.IO;
using System.Linq;
using System.Collections;
using Oathx.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[InitializeOnLoad]
public static class HomeGroundProbe
{
    static HomeGroundProbe()
    {
        EditorApplication.update += Check;
    }

    static void Check()
    {
        if (!EditorApplication.isPlaying && File.Exists("Library/HomeGroundProbe.setup"))
        {
            File.Delete("Library/HomeGroundProbe.setup");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Data/Terrain/HomeSolidColor.asset");
            texture.Reinitialize(1, 1, TextureFormat.RGB24, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            EditorUtility.SetDirty(texture);
            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/App.unity");
        }

        if (EditorApplication.isPlaying && File.Exists("Library/HomeGroundProbe.request"))
        {
            File.Delete("Library/HomeGroundProbe.request");
            XCoroutine.Run(Verify());
        }
    }

    static IEnumerator Verify()
    {
        Application.runInBackground = true;
        Rpg3xIntegration.SetGameView();
        while (!UnityEngine.Object.FindObjectOfType<UILogin>())
            yield return null;

        var button = UnityEngine.Object.FindObjectOfType<UILogin>().GetComponentsInChildren<Button>().Single(item => item.name == "Enter");
        ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current), ExecuteEvents.pointerClickHandler);
        while (!UnityEngine.Object.FindObjectOfType<UIHome>() || UnityEngine.Object.FindObjectOfType<UILogin>())
            yield return null;

        yield return new WaitForSecondsRealtime(1f);
        var terrain = Terrain.activeTerrain;
        var heights = terrain.terrainData.GetHeights(0, 0, terrain.terrainData.heightmapResolution, terrain.terrainData.heightmapResolution);
        bool flat = heights.Cast<float>().All(value => value == 0f);
        File.WriteAllText("../runs/20261211-terrain-matte/play.txt", "Home loaded; layers=" + terrain.terrainData.terrainLayers.Length + "; all terrain heights zero=" + flat);
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var system = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>();
        var world = (HomeWorld)typeof(HomeSystem).GetField("world", flags).GetValue(system);
        world.virtualWorld.Pause();
        world.displayWorld.Pause();
        var daylight = (HomeDaylight)typeof(HomeDisplayWorld).GetField("daylight", flags).GetValue(world.displayWorld);
        typeof(HomeDaylight).GetMethod("Sample", flags).Invoke(daylight, new object[] { 0f });
        daylight.Update(1f);
        var texture = (Texture2D)terrain.terrainData.terrainLayers[0].diffuseTexture;
        File.AppendAllText("../runs/20261211-terrain-matte/play.txt", "; texture=" + texture.format + "; layerSmoothness=" + string.Join(",", terrain.terrainData.terrainLayers.Select(layer => layer.smoothness)));
        var camera = UnityEngine.Object.FindObjectOfType<HomeCamera>();
        camera.enabled = false;
        camera.transform.position = new Vector3(-4.868f, 0f, 27.617f) - camera.transform.forward * 80f;
        yield return null;
        var grid = GameObject.Find("HomeNavigationGrid");
        grid.SetActive(false);
        ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261211-terrain-matte/play.png"));
        yield return new WaitForEndOfFrame();
        yield return null;
        grid.SetActive(true);
        XPluginUtility.FireEvent(new ReturnToLogin());
    }
}
