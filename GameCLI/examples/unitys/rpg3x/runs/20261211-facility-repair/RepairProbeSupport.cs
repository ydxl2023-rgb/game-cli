using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Oathx.Rpc;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Test support only. Kept outside Assets until the root agent integrates its runner.
public static class RepairProbeSupport
{
    public const string Output = "../runs/20261211-facility-repair/unity-result.txt";

    public static LocalServer BindIsolatedServer(out string profile)
    {
        profile = Path.GetFullPath("../runs/20261211-facility-repair/profile-" + Guid.NewGuid().ToString("N"));
        return BindServer(profile);
    }

    public static LocalServer BindServer(string profile)
    {
        var server = new LocalServer(profile, Application.version);
        XNetRpc.BindSession(XRpcType.Http, new XLocalSession(server));
        XNetRpc.BindSession(XRpcType.Tcp, new XLocalSession(server));
        return server;
    }

    public static HomeWorld GetWorld(HomeSystem system)
    {
        return (HomeWorld)typeof(HomeSystem).GetField("world", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(system);
    }

    public static Button FindRepairButton()
    {
        var widget = UnityEngine.Object.FindObjectsOfType<MonoBehaviour>()
            .SingleOrDefault(value => value.GetType().Name == "UIFacilityRepair" && value.gameObject.activeInHierarchy);
        return widget ? widget.GetComponentsInChildren<Button>().Single(value => value.interactable) : null;
    }

    public static void Click(Button button)
    {
        Require(button && button.interactable, "button available");
        Canvas.ForceUpdateCanvases();
        var rect = (RectTransform)button.transform;
        var pointer = new PointerEventData(EventSystem.current)
        {
            position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center))
        };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        Require(hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == button,
            "actual EventSystem raycast reaches button");
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }

    public static IEnumerator WaitFor(Func<bool> predicate, float seconds, string label)
    {
        float deadline = Time.realtimeSinceStartup + seconds;
        while (!predicate() && Time.realtimeSinceStartup < deadline)
            yield return null;
        Require(predicate(), label);
    }

    public static void Require(bool condition, string label)
    {
        if (!condition)
            throw new Exception(label);
        File.AppendAllText(Output, "PASS " + label + "\n");
    }
}
