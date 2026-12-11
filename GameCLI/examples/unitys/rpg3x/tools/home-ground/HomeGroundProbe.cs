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
        File.WriteAllText("../runs/20261211-home-ground/play.txt", "Home loaded; layers=" + terrain.terrainData.terrainLayers.Length + "; all terrain heights zero=" + flat);
        var grid = GameObject.Find("HomeNavigationGrid");
        grid.SetActive(false);
        ScreenCapture.CaptureScreenshot(Path.GetFullPath("../runs/20261211-home-ground/play.png"));
        yield return new WaitForEndOfFrame();
        yield return null;
        grid.SetActive(true);
        XPluginUtility.FireEvent(new ReturnToLogin());
    }
}
