using System;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Video;
using UnityEditor;

/// <summary>Send bounded test input through the top UGUI hit only, with recording and isolated storage.</summary>
public static class RelicGestures
{
    private static readonly List<object> events = new List<object>();
    private static int recorder;
    private static int step;
    private static string operation;
    private static double due;
    private static Vector2 start;
    private static PointerEventData pointer;
    private static bool active;

    private static void Verify()
    {
        if (!MiniwowStore.isolated || !Application.isPlaying || System.Diagnostics.Process.GetProcessById(recorder).HasExited
            || !System.IO.Path.GetFileName(Environment.GetEnvironmentVariable("MINIWOW_SAVE_DIR")).StartsWith("isolated-closeout-"))
            throw new InvalidOperationException("Isolated recording required");
    }

    private static PointerEventData Ray(Vector2 position)
    {
        var data = new PointerEventData(EventSystem.current) { position=position, pointerId=-1, button=PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data,hits);
        if(hits.Count>0) data.pointerCurrentRaycast=hits[0];
        return data;
    }

    public static string Read()
    {
        var scrolls=UnityEngine.Object.FindObjectsOfType<ScrollRect>().Where(x=>x.GetComponentInParent<UIRelicAlbum>() || x.GetComponentInParent<UIRelicDraw>())
            .Where(x=>x.content && x.viewport).Select(x=>new {x.name, pos=x.verticalNormalizedPosition, size=x.content.rect.height, view=x.viewport.rect.height});
        var movies=UnityEngine.Object.FindObjectsOfType<VideoPlayer>().Where(x=>x.GetComponentInParent<UIRelicDraw>())
            .Select(x=>new {x.name,x.isPlaying,x.frame,x.time,x.isPrepared});
        return JsonConvert.SerializeObject(new {active, events, scrolls, movies});
    }

    public static string Begin(int pid,string kind,int x,int y)
    {
        if(active) throw new InvalidOperationException();
        recorder=pid;
        Verify();
        start=new Vector2(x,y);
        events.Clear();
        operation=kind;
        step=0;
        due=0;
        active=true;
        EditorApplication.update+=Tick;
        return "started";
    }

    private static void Tick()
    {
        if(Time.realtimeSinceStartupAsDouble<due) return;
        try
        {
            Verify();
            if(operation=="tap")
            {
                var data=Ray(start);
                var hit=data.pointerCurrentRaycast.gameObject;
                var target=hit?ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit):null;
                bool accepted=false;
                if(target && target.GetComponentInParent<UIRelicDraw>() && target.GetComponent<Button>() && target.GetComponent<Button>().IsInteractable())
                {
                    data.pressPosition=start;
                    data.pointerPressRaycast=data.pointerCurrentRaycast;
                    data.eligibleForClick=true;
                    data.pointerPress=ExecuteEvents.ExecuteHierarchy(hit,data,ExecuteEvents.pointerDownHandler);
                    data.pointerClick=target;
                    data.clickTime=Time.unscaledTime;
                    data.clickCount=1;
                    ExecuteEvents.Execute(data.pointerPress,data,ExecuteEvents.pointerUpHandler);
                    var release=Ray(start).pointerCurrentRaycast.gameObject;
                    if(release && data.pointerPress==target && ExecuteEvents.GetEventHandler<IPointerClickHandler>(release)==target)
                        accepted=ExecuteEvents.Execute(target,data,ExecuteEvents.pointerClickHandler);
                }
                events.Add(new {step,frame=Time.frameCount,stamp=DateTime.UtcNow.Ticks,hit=hit?hit.name:"",target=target?target.name:"",accepted});
                if(++step<3){due=Time.realtimeSinceStartupAsDouble+.065;return;}
            }
            else
            {
                if(step==0)
                {
                    pointer=Ray(start);
                    var hit=pointer.pointerCurrentRaycast.gameObject;
                    var target=hit?ExecuteEvents.GetEventHandler<IDragHandler>(hit):null;
                    if(!target || (!target.GetComponentInParent<UIRelicDraw>() && !target.GetComponentInParent<UIRelicAlbum>()))
                        throw new InvalidOperationException("No collection drag handler at this point");
                    pointer.pointerDrag=target;
                    pointer.pressPosition=start;
                    pointer.pointerPressRaycast=pointer.pointerCurrentRaycast;
                    pointer.pointerPress=ExecuteEvents.ExecuteHierarchy(hit,pointer,ExecuteEvents.pointerDownHandler);
                    ExecuteEvents.Execute(target,pointer,ExecuteEvents.initializePotentialDrag);
                    ExecuteEvents.Execute(target,pointer,ExecuteEvents.beginDragHandler);
                    pointer.dragging=true;
                    events.Add(new {step,frame=Time.frameCount,stamp=DateTime.UtcNow.Ticks,hit=hit.name,target=target.name});
                }
                else
                {
                    var pos=start+(operation=="right"?Vector2.right*370:Vector2.up*850)*(step/10f);
                    pointer.delta=pos-pointer.position;
                    pointer.position=pos;
                    pointer.pointerCurrentRaycast=Ray(pos).pointerCurrentRaycast;
                    var moved=ExecuteEvents.Execute(pointer.pointerDrag,pointer,ExecuteEvents.dragHandler);
                    events.Add(new {step,frame=Time.frameCount,stamp=DateTime.UtcNow.Ticks,pos.x,pos.y,moved});
                }
                if(++step<=10){due=Time.realtimeSinceStartupAsDouble+.016;return;}
                if(pointer.pointerPress) ExecuteEvents.Execute(pointer.pointerPress,pointer,ExecuteEvents.pointerUpHandler);
                ExecuteEvents.Execute(pointer.pointerDrag,pointer,ExecuteEvents.endDragHandler);
            }
        }
        catch(Exception e){events.Add(new {error=e.Message});}
        active=false;
        pointer=null;
        EditorApplication.update-=Tick;
    }
}
