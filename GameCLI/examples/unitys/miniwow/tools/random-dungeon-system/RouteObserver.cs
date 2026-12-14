using System.Linq;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

/// <summary>Reads original controls by instance identity and sends verified native pointer events.</summary>
public static partial class PartyReviewObserver
{
    public static string EventCells()
    {
        return JsonConvert.SerializeObject(Object.FindObjectsOfType<BattleRandomMapCellView>().Select(view => new
        {
            id = Read<string>(view, "eventId"),
            button = ButtonObservation(view.GetComponentInChildren<Button>())
        }));
    }

    public static string SelectEvent(string id)
    {
        var cell = Object.FindObjectsOfType<BattleRandomMapCellView>().Single(view => Read<string>(view, "eventId") == id);
        return JsonConvert.SerializeObject(Deliver(cell.GetComponentInChildren<Button>()));
    }

    public static string Background(string owner)
    {
        foreach (var button in Object.FindObjectsOfType<Button>().Where(b => b.name == "CloseClick" && b.IsInteractable()))
        {
            if (!button.GetComponentsInParent<MonoBehaviour>().Any(v => v && v.GetType().Name == owner))
                continue;
            var rect = (RectTransform)button.transform;
            var canvas = button.GetComponentInParent<Canvas>();
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            foreach (float y in new[] { .09f, .91f, .5f, .18f, .82f })
            foreach (float x in new[] { .5f, .06f, .94f, .25f, .75f })
            {
                var local = Rect.NormalizedToPoint(rect.rect, new Vector2(x, y));
                var point = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(local));
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                if (hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject)
                    return JsonConvert.SerializeObject(Deliver(button, point));
            }
        }
        return "null";
    }

    public static string Route()
    {
        var runtime = RuntimeManager.GetSingleton().QueryRuntime<FightRuntime>();
        var gathering = Object.FindObjectOfType<BattleGatheringView>();
        var report = runtime ? Read<FightReport>(runtime, "report") : null;
        return JsonConvert.SerializeObject(new
        {
            active = runtime != null,
            attemptId = report?.attemptId,
            eventId = report?.eventId,
            stageId = report?.stageId,
            speed = runtime ? Read<int>(runtime, "speed") : 0,
            ready = runtime && runtime.IsReady(),
            finished = runtime && Read<bool>(runtime, "finished"),
            departure = gathering ? ButtonObservation(Read<Button>(gathering, "depart")) : null,
            rooms = Object.FindObjectsOfType<BattleLaneView>().Select(room => room.name),
            buttons = Object.FindObjectsOfType<Button>().Where(b => b.IsInteractable()).Select(b => b.name)
        });
    }
}
