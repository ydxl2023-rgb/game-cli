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
        File.WriteAllText("../runs/20261211-forge-fire/play.txt", "Home loaded; layers=" + terrain.terrainData.terrainLayers.Length + "; all terrain heights zero=" + flat);
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var system = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>().Query<HomeSystem>();
        var world = (HomeWorld)typeof(HomeSystem).GetField("world", flags).GetValue(system);
        world.virtualWorld.Pause();
        world.displayWorld.Pause();
        var daylight = (HomeDaylight)typeof(HomeDisplayWorld).GetField("daylight", flags).GetValue(world.displayWorld);
        typeof(HomeDaylight).GetMethod("Sample", flags).Invoke(daylight, new object[] { 0f });
        daylight.Update(1f);
        var texture = (Texture2D)terrain.terrainData.terrainLayers[0].diffuseTexture;
        File.AppendAllText("../runs/20261211-forge-fire/play.txt", "; texture=" + texture.format + "; layerSmoothness=" + string.Join(",", terrain.terrainData.terrainLayers.Select(layer => layer.smoothness)));
        var fire = GameObject.Find("FurnaceFire");
        var particles = fire.GetComponent<ParticleSystem>();
        File.AppendAllText("../runs/20261211-forge-fire/play.txt", "; flameParticles=" + particles.particleCount + "; paused=" + particles.isPaused);
        var camera = UnityEngine.Object.FindObjectOfType<HomeCamera>();
        camera.enabled = false;
        camera.transform.position = GameObject.Find("FurnaceFire").transform.position - camera.transform.forward * 35f;
        yield return null;
        var grid = GameObject.Find("HomeNavigationGrid");
        grid.SetActive(false);
        ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261211-forge-fire/play.png"));
        yield return new WaitForEndOfFrame();
        yield return null;
        var viewCamera = camera.GetComponent<Camera>();
        var target = new RenderTexture(1080, 1920, 24);
        viewCamera.targetTexture = target;
        viewCamera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
        image.Apply();
        File.WriteAllBytes("../runs/20261211-forge-fire/clean.png", image.EncodeToPNG());
        viewCamera.targetTexture = null;
        RenderTexture.active = null;
        target.Release();
        Object.Destroy(target);
        Object.Destroy(image);
        world.displayWorld.Run();
        yield return null;
        File.AppendAllText("../runs/20261211-forge-fire/play.txt", "; resumed=" + particles.isPlaying);
        var effects = fire.transform.parent.parent;
        effects.gameObject.SetActive(false);
        File.AppendAllText("../runs/20261211-forge-fire/play.txt", "; disabledWithBuilding=" + !fire.activeInHierarchy);
        effects.gameObject.SetActive(true);
        grid.SetActive(true);
        XPluginUtility.FireEvent(new ReturnToLogin());
    }
}
