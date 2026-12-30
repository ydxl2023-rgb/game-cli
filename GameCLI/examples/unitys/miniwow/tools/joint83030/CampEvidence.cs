using System;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using Oathx.Core;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.UI;
using Newtonsoft.Json;
using Object = UnityEngine.Object;

public static class CampEvidence
{
    private static readonly List<object> rows = new List<object>();
    public static void Start() { rows.Clear(); XCoroutine.Run(Record()); }
    public static string Read() { return JsonConvert.SerializeObject(rows); }

    private static IEnumerator Record()
    {
        var opening = Object.FindObjectOfType<HomeOpeningScene>();
        var input = Object.FindObjectOfType<HomeSceneInput>();
        var overlay = Object.FindObjectOfType<UIHomeOpening>();
        var background = overlay.GetComponentsInChildren<Image>(true).Single(i => i.name=="NarrationBackground");
        var entity = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        Func<string, GameObject[]> group = k => (GameObject[])typeof(HomeOpeningScene)
            .GetField(k, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(opening);
        var fire = group("fireAreas");
        var people = group("villageResidents");
        var end = Time.realtimeSinceStartup + 12;
        while (Time.realtimeSinceStartup < end)
        {
            yield return new WaitForEndOfFrame();
            rows.Add(new {
                stamp = DateTime.UtcNow.Ticks, time = Time.unscaledTime, frame = Time.frameCount,
                overlay = background.isActiveAndEnabled, alpha = background.color.a,
                input = input.AcceptsInput(), ack = entity.village.initialRecruitmentComplete,
                fires = fire.Count(o=>o.activeInHierarchy), people = people.Count(o=>o.activeInHierarchy)
            });
        }
    }
}
