using System;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Read-only click-mask timing trace in a recorded isolated run.</summary>
public static class RelicGuideTrace
{
    private static readonly List<object> samples = new List<object>();
    private static int lastFrame;
    private static int pid;
    private static double deadline;
    private static readonly BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;

    public static string Begin(int recorder)
    {
        if (!MiniwowStore.isolated || !EditorApplication.isPlaying)
            throw new InvalidOperationException("Isolated editor required");
        samples.Clear();
        pid=recorder;
        deadline=EditorApplication.timeSinceStartup+60;
        lastFrame=-1;
        EditorApplication.update-=Tick;
        EditorApplication.update+=Tick;
        return "armed";
    }

    public static string End()
    {
        EditorApplication.update-=Tick;
        return JsonConvert.SerializeObject(samples);
    }

    private static void Tick()
    {
        if (EditorApplication.timeSinceStartup>deadline || !EditorApplication.isPlaying)
        {
            EditorApplication.update-=Tick;
            return;
        }
        if (lastFrame==Time.frameCount) return;
        lastFrame=Time.frameCount;
        var mask=UnityEngine.Object.FindObjectOfType<TaskGuideMask>();
        if(!mask) return;
        var target=(RectTransform)typeof(TaskGuideMask).GetField("target",flags).GetValue(mask);
        if(!target) return;
        var anchor=target.GetComponent<TaskGuideTarget>();
        if(!anchor) return;
        var indicator=(GameObject)typeof(TaskGuideTarget).GetField("finger",flags).GetValue(anchor);
        var canvas=mask.canvas.rootCanvas;
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var screen=RectTransformUtility.WorldToScreenPoint(camera,target.TransformPoint(target.rect.center));
        var finger=RectTransformUtility.WorldToScreenPoint(camera,indicator.transform.position);
        var hits=new List<RaycastResult>();
        var ray=new PointerEventData(EventSystem.current){position=screen};
        EventSystem.current.RaycastAll(ray,hits);
        float ready=(float)typeof(TaskGuideMask).GetField("unlockTime",flags).GetValue(mask);
        var time=Time.unscaledTime;
        samples.Add(new {pid,frame=lastFrame,stamp=DateTime.UtcNow.Ticks,time,ready,mask=mask.GetInstanceID(),target=target.name,
            active=indicator.activeInHierarchy,screen.x,screen.y,fx=finger.x,fy=finger.y,
            blocked=mask.IsRaycastLocationValid(screen,camera),outside=mask.IsRaycastLocationValid(Vector2.zero,camera),
            hit=hits.Count==0?"":hits[0].gameObject.name});
    }
}
