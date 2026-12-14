using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Read-only chapter layout and real pointer delivery for MW-076 only.</summary>
public static class Chapter076Observer
{
    private static Vector2 Point(RectTransform rect, Vector3 position)
    {
        var canvas = rect.GetComponentInParent<Canvas>().rootCanvas;
        return RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null : canvas.worldCamera, position);
    }

    private static float[] Bounds(RectTransform rect)
    {
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        var a = Point(rect, corners[0]);
        var b = Point(rect, corners[2]);
        return new[] { a.x, a.y, b.x, b.y };
    }

    public static string Page()
    {
        var page = Object.FindObjectOfType<UIChapterTask>();
        var reward = Object.FindObjectOfType<UIChapterReward>();
        return JsonConvert.SerializeObject(new {
            stamp = DateTime.UtcNow.Ticks, width = Screen.width, height = Screen.height,
            chapter = page != null, popup = reward != null,
            map = Object.FindObjectOfType<UIBattleEntry>() != null,
            hospital = Object.FindObjectOfType<UIHospital>() != null,
            inn = Object.FindObjectOfType<UIInn>() != null,
            call = Object.FindObjectOfType<UIRecruitCall>() != null,
            talk = Object.FindObjectOfType<UIRecruit>() != null,
            preview = page && page.vm && page.vm.PreviewVisible,
            portrait = Object.FindObjectsOfType<UIRecruit>().Where(x=>x.vm).Select(x=>x.vm.Portrait),
            heroPreview = page && page.vm && page.vm.PreviewVisible && page.vm.HeroVisible,
            labels = Object.FindObjectsOfType<UIChapterTaskLabel>().Where(x=>x.vm).Select(x=>new {x.vm.Title,instance=x.GetInstanceID()}),
            masks = Object.FindObjectsOfType<TaskGuideMask>().Length,
            fingers = Object.FindObjectsOfType<TaskGuideTarget>().Where(IsPointed).Select(x=>x.name),
            stage = Object.FindObjectsOfType<UIBattleStage>().Where(x=>x.vm).Select(x=>new { x.vm.stageId, x.vm.Selected }),
            materials = Object.FindObjectsOfType<UIBlacksmithMaterial>().Where(x=>x.vm).Select(x=>x.vm.itemId),
            heroes = Object.FindObjectsOfType<UIHeroReward>().Length,
            rows = Object.FindObjectsOfType<UIChapterTaskRow>().Where(x=>x.vm).Select(x=>new {
                id=x.vm.taskId, progress=x.vm.Progress, claim=x.vm.ReceiveVisible, jump=x.vm.JumpVisible,
                claimed=x.vm.Claimed, rect=Bounds((RectTransform)x.transform)
            }).OrderByDescending(x=>x.rect[3]),
            areas = !page ? null : page.GetComponentsInChildren<ScrollRect>()
                .Where(x=>x.name=="Tasks" || x.name=="Chapters").Select(x=>new {
                    x.name, rect=Bounds(x.viewport), count=x.content.childCount, y=x.content.anchoredPosition.y
                }),
            buttons=Object.FindObjectsOfType<Button>().Where(x=>x.GetComponentInParent<UIChapterTask>()
                || x.GetComponentInParent<UIChapterReward>() || x.name=="TaskChapterPlate").Select(x=>new {
                    x.name, rect=Bounds((RectTransform)x.transform)
                }),
            texts=Object.FindObjectsOfType<Text>().Where(x=>x.GetComponentInParent<UIChapterReward>()
                || x.name=="Title" && x.GetComponentInParent<UIChapterTask>()).Select(x=>new {x.name,x.text})
        });
    }

    static bool IsPointed(TaskGuideTarget target)
    {
        if (!target || !target.enabled) return false;
        var field=typeof(TaskGuideTarget).GetField("finger",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        var finger=(GameObject)field.GetValue(target);
        return finger && finger.activeInHierarchy;
    }

    static readonly List<object> trace=new List<object>();
    static string watched;
    static int previousFrame;
    public static bool TraceStart(string key)
    {
        Canvas.willRenderCanvases-=Sample;
        watched=key;
        previousFrame=-1;
        trace.Clear();
        Canvas.willRenderCanvases+=Sample;
        return true;
    }

    static void Sample()
    {
        if(previousFrame==Time.frameCount || !EventSystem.current)return;
        previousFrame=Time.frameCount;
        if(!TaskGuideTarget.TryResolve(watched,out var target) || !IsPointed(target))return;
        var rect=(RectTransform)target.transform;
        var point=Point(rect,rect.TransformPoint(rect.rect.center));
        var pointer=new PointerEventData(EventSystem.current){position=point};
        var hits=new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer,hits);
        if(hits.Count>0)
            trace.Add(new {stamp=DateTime.UtcNow.Ticks,frame=previousFrame,clock=Time.unscaledTime,
                top=hits[0].gameObject.name,blocked=hits[0].gameObject.GetComponent<TaskGuideMask>()!=null});
        if(trace.Count>=400) Canvas.willRenderCanvases-=Sample;
    }

    public static string TraceEnd()
    {
        Canvas.willRenderCanvases-=Sample;
        return JsonConvert.SerializeObject(trace);
    }

    public static string CurrentHealth()
    {
        var saved=XEntityManager.GetSingleton().QueryEntity<HomeEntity>().village.Snapshot();
        int hero=saved.heroId;
        return JsonConvert.SerializeObject(new {hero,current=HeroEntity.ReadHealth(saved,hero),
            maximum=HeroEntity.ReadMaxHealth(saved,hero)});
    }

    public static string DoubleTap(string name)
    {
        var first=Pointer(name,0,true);
        var second=Pointer(name,0,true);
        return "["+first+","+second+"]";
    }

    public static string Pointer(string name, int id, bool send)
    {
        bool guide=name.Contains("/");
        TaskGuideTarget target=null;
        if(guide && (!TaskGuideTarget.TryResolve(name,out target) || !IsPointed(target)))return "null";
        foreach (var button in Object.FindObjectsOfType<Button>().Where(b=>(guide ? b.gameObject==target.gameObject : b.name==name) && b.IsInteractable()))
        {
            var row=button.GetComponentInParent<UIChapterTaskRow>();
            if (id!=0 && name=="MaterialClick")
            {
                var m=button.GetComponentInParent<UIBlacksmithMaterial>();
                if(!m || !m.vm || m.vm.itemId!=id)continue;
            }
            else if (id!=0 && (!row || !row.vm || row.vm.taskId!=id)) continue;
            if (name=="InspectClick" && id==60753)
            {
                var reward=button.GetComponentInParent<UIChapterTaskReward>();
                if(!reward || !reward.vm || reward.vm.Icon!=Config.Excel.taskRewardDisplayConfig[30138].IconPath) continue;
            }
            var rect=(RectTransform)button.transform;
            var local=rect.rect.center;
            if(name=="PreviewClose")
                local = new Vector2(rect.rect.xMin+rect.rect.width*.12f,rect.rect.yMin+rect.rect.height*.12f);
            var point=Point(rect,rect.TransformPoint(local));
            if(point.x<1 || point.y<1 || point.x>Screen.width-1 || point.y>Screen.height-1)continue;
            var pointer=new PointerEventData(EventSystem.current) { position=point, button=PointerEventData.InputButton.Left };
            var hits=new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer,hits);
            if (hits.Count==0 || ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)!=button.gameObject)
                continue;
            var hit=hits[0].gameObject.name;
            long stamp=DateTime.UtcNow.Ticks;
            bool accepted=send && ExecuteEvents.Execute(button.gameObject,pointer,ExecuteEvents.pointerClickHandler);
            return JsonConvert.SerializeObject(new {name,id,hit,stamp,accepted,frame=Time.frameCount,x=point.x,y=point.y});
        }
        return "null";
    }

    public static bool Scroll(string name, int delta)
    {
        var page=Object.FindObjectOfType<UIChapterTask>();
        var scroll=page.GetComponentsInChildren<ScrollRect>().Single(x=>x.name==name);
        var rect=scroll.viewport;
        var pointer=new PointerEventData(EventSystem.current) {
            position=Point(rect,rect.TransformPoint(rect.rect.center)),scrollDelta=new Vector2(0,delta)
        };
        var hits=new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer,hits);
        return hits.Count>0 && ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,pointer,ExecuteEvents.scrollHandler)==scroll.gameObject;
    }
}
