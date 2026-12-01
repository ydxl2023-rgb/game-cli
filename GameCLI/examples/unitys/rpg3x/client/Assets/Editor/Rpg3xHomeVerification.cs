using System;
using System.Collections;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using Oathx.Core;
using Oathx.Entity;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Exercises the real Login pointer route and records Home lifecycle evidence in Play Mode.</summary>
public static class Rpg3xHomeVerification
{
    /// <summary>Evidence directory outside the runtime asset tree.</summary>
    private const string output = "../runs/20261201-home-entry";

    /// <summary>Start the acceptance sequence from App after Login has appeared.</summary>
    public static void Run()
    {
        Application.runInBackground = true;
        XCoroutine.Run(Verify());
    }

    /// <summary>Return a compact runtime snapshot through UnityCLI.</summary>
    /// <returns>Current scene, UI and camera state.</returns>
    public static string Inspect()
    {
        return "frame=" + Time.frameCount + "; scene=" + SceneManager.GetActiveScene().path
            + "; roots=" + string.Join(",", SceneManager.GetActiveScene().GetRootGameObjects()
                .Select(root => root.name));
    }

    /// <summary>Run positive, failure, cancellation, reentry, and camera-boundary cases.</summary>
    /// <returns>The acceptance coroutine.</returns>
    private static IEnumerator Verify()
    {
        Directory.CreateDirectory(output);
        var results = new JArray();
        Config.Scene sceneRow = Config.Excel.propSceneById(Config.Excel.SCENE_HOME);
        string originalPath = sceneRow.Path;
        var setPath = typeof(Config.Scene).GetProperty(nameof(Config.Scene.Path)).GetSetMethod(true);
        try
        {
            yield return WaitFor(() => UnityEngine.Object.FindObjectOfType<UILogin>(), "Login ready");
            Dropdown dropdown = UnityEngine.Object.FindObjectOfType<UILogin>().GetComponentInChildren<Dropdown>();
            dropdown.value = 2;
            ClickLogin();
            yield return null;
            Require(!HasHome(), "Maintenance selection cannot enter Home");
            results.Add(Snapshot("maintenance-rejected"));
            dropdown.value = 0;
            for (int index = 0; index < 20; index++)
                ClickLogin();

            yield return WaitFor(() => HasHome() && !UnityEngine.Object.FindObjectOfType<UILogin>(), "Home handoff");
            Require(SceneManager.sceneCount == 2, "Exactly App and Home are loaded");
            Require(UnityEngine.Object.FindObjectsOfType<AudioListener>().Count(item => item.enabled) == 1,
                "One active audio listener");
            Require(UnityEngine.Object.FindObjectsOfType<Camera>().Count(item => item.enabled
                && item.CompareTag("MainCamera")) == 1, "One active main camera");
            results.Add(Snapshot("rapid-click-single-home"));
            Capture();
            HomeCamera controller = UnityEngine.Object.FindObjectOfType<HomeCamera>();
            Vector3 initialPosition = controller.transform.position;
            Quaternion initialRotation = controller.transform.rotation;
            controller.SetDistance(-10000f);
            Vector3 nearest = controller.transform.position;
            controller.SetDistance(10000f);
            Require(Mathf.Abs(Vector3.Distance(nearest, controller.transform.position) - 80f) < 0.01f,
                "Zoom clamps to the authored 100 to 180 interval");
            controller.ResetView();
            controller.Pan(new Vector3(10000f, 100f, 10000f));
            Require(Mathf.Abs(Vector3.Distance(initialPosition, controller.transform.position) - 45f) < 0.01f,
                "Pan clamps to a 45 unit ground radius");
            Require(Quaternion.Angle(initialRotation, controller.transform.rotation) < 0.01f,
                "Pan and zoom preserve source camera angles");
            controller.ResetView();
            results.Add(Snapshot("camera-bounds-reset"));
            XPluginUtility.FireEvent(new ReturnToLogin());
            yield return WaitFor(LoginOnly, "Return to Login");
            results.Add(Snapshot("returned-login"));

            setPath.Invoke(sceneRow, new object[] { "Assets/Scenes/MissingAcceptanceScene.unity" });
            ClickLogin();
            yield return WaitFor(() => LoginOnly() && Entity().messageId == Config.Excel.LOGIN_HOME_FAILED,
                "Failed load unlocks Login");
            results.Add(Snapshot("missing-scene-retryable"));
            setPath.Invoke(sceneRow, new object[] { originalPath });
            ClickLogin();
            XPluginUtility.FireEvent(new ReturnToLogin());
            yield return WaitFor(() => LoginOnly() && !Entity().enteringHome, "Cancel before module creation");
            results.Add(Snapshot("early-cancel"));
            ClickLogin();
            yield return null;
            yield return null;
            var plugin = XPluginManager.GetSingleton().QueryPlugin<GamePlugin>();
            HomeSystem home = plugin.Query<HomeSystem>();
            var pendingLoad = (AsyncOperation)typeof(HomeSystem).GetField("loading",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(home);
            results.Add(new JObject
            {
                ["case"] = "cancel-window",
                ["operationExists"] = pendingLoad != null,
                ["operationDone"] = pendingLoad != null && pendingLoad.isDone
            });
            XPluginUtility.FireEvent(new ReturnToLogin());
            yield return WaitFor(() => LoginOnly() && !Entity().enteringHome, "Cancel while loading");
            results.Add(Snapshot("loading-cancel-cleaned"));
            ClickLogin();
            yield return WaitFor(() => HasHome() && !UnityEngine.Object.FindObjectOfType<UILogin>(), "Retry Home");
            results.Add(Snapshot("reentered-home"));
            File.WriteAllText(output + "/runtime-verification.json",
                new JObject { ["passed"] = true, ["cases"] = results }.ToString());
        }
        finally
        {
            setPath.Invoke(sceneRow, new object[] { originalPath });
            File.WriteAllText(output + "/runtime-cases.json", results.ToString());
        }
    }

    /// <summary>Wait for a runtime condition with a finite diagnostic deadline.</summary>
    /// <param name="condition">Condition to observe.</param>
    /// <param name="name">Diagnostic case name.</param>
    /// <returns>The bounded wait.</returns>
    private static IEnumerator WaitFor(Func<bool> condition, string name)
    {
        float deadline = Time.realtimeSinceStartup + 20f;
        while (!condition())
        {
            Require(Time.realtimeSinceStartup < deadline, "Timed out: " + name);
            yield return null;
        }
    }

    /// <summary>Dispatch a pointer click to the actual bound Login button.</summary>
    private static void ClickLogin()
    {
        UILogin login = UnityEngine.Object.FindObjectOfType<UILogin>();
        Button button = login.GetComponentsInChildren<Button>().Single(item => item.name == "Enter");
        var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }

    /// <summary>Resolve the owned Login entity.</summary>
    /// <returns>The product entity instance.</returns>
    private static LoginEntity Entity()
    {
        return XEntityManager.GetSingleton().QueryEntity<LoginEntity>();
    }

    /// <summary>Check that Home is loaded through its configured path.</summary>
    /// <returns>Whether the Home scene is ready.</returns>
    private static bool HasHome()
    {
        return SceneManager.GetSceneByPath(Config.Excel.propSceneById(Config.Excel.SCENE_HOME).Path).isLoaded;
    }

    /// <summary>Check the completed return state.</summary>
    /// <returns>Whether Login is open with no Home scene.</returns>
    private static bool LoginOnly()
    {
        return !HasHome() && UnityEngine.Object.FindObjectOfType<UILogin>() && !Entity().enteringHome;
    }

    /// <summary>Fail an acceptance case explicitly.</summary>
    /// <param name="condition">Required invariant.</param>
    /// <param name="message">Diagnostic condition.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    /// <summary>Collect real loaded scene and camera evidence.</summary>
    /// <param name="name">Optional acceptance case name.</param>
    /// <returns>Structured runtime state.</returns>
    private static JObject Snapshot(string name = "inspect")
    {
        Camera camera = UnityEngine.Object.FindObjectsOfType<Camera>()
            .FirstOrDefault(item => item.enabled && item.CompareTag("MainCamera"));
        var scenes = new JArray();
        for (int index = 0; index < SceneManager.sceneCount; index++)
            scenes.Add(SceneManager.GetSceneAt(index).path);

        return new JObject
        {
            ["case"] = name,
            ["scenes"] = scenes,
            ["loginVisible"] = UnityEngine.Object.FindObjectOfType<UILogin>() != null,
            ["entering"] = Entity().enteringHome,
            ["selectedServer"] = Entity().selectedServer,
            ["recentServer"] = Entity().recentServer,
            ["messageId"] = Entity().messageId,
            ["cameraPosition"] = camera ? camera.transform.position.ToString("F5") : "none",
            ["cameraAngles"] = camera ? camera.transform.eulerAngles.ToString("F5") : "none",
            ["fov"] = camera ? camera.fieldOfView : 0f,
            ["orthographic"] = camera && camera.orthographic
        };
    }

    /// <summary>Render the unchanged runtime perspective at the required portrait resolution.</summary>
    private static void Capture()
    {
        Camera camera = UnityEngine.Object.FindObjectOfType<HomeCamera>().GetComponent<Camera>();
        var target = new RenderTexture(1080, 1920, 24);
        var pixels = new Texture2D(1080, 1920, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        RenderTexture previousTarget = camera.targetTexture;
        try
        {
            target.Create();
            camera.targetTexture = target;
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            RenderPipeline.SubmitRenderRequest(camera, request);
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(output + "/home-portrait.png", pixels.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = previousTarget;
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(pixels);
            target.Release();
            UnityEngine.Object.DestroyImmediate(target);
        }
    }
}
