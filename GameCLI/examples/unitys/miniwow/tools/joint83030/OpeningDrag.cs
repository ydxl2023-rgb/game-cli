using Oathx.Entity;
using UnityEngine;
using System.Collections;
using Oathx.Core;
using System.Collections.Generic;
using Newtonsoft.Json;

public static class VillageDrag
{
    static List<string> samples = new List<string>();
    public static string Read() => JsonConvert.SerializeObject(samples);
    public static void Start() { samples.Clear(); XCoroutine.Run(Move()); }
    static IEnumerator Move()
    {
        var scene = Object.FindObjectOfType<HomeScene>();
        var input = scene.GetComponent<HomeSceneInput>();
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var actor = home.FindActor(4);
        var point = home.opening.fetchingWater ? home.opening.GetWaterPoint() : home.opening.GetRescuePoint();
        var path = scene.CalculateRoute(point);
        var origin = new Vector2(Screen.width * .32f, Screen.height * .36f);
        var cursor = origin;
        if (path.Length == 0 || !input.BeginPointer(origin, -1)) { samples.Add("blocked"); yield break; }
        samples.Add("down " + origin + " target " + point);
        float end = Time.realtimeSinceStartup + 14;
        int k = 0;
        try
        {
            while (Time.realtimeSinceStartup < end && k < path.Length)
            {
                var p = actor.position;
                var delta = path[k] - p;
                delta.y = 0;
                if (delta.magnitude < .6f) { k++; continue; }
                var screen = scene.ProjectOpeningPoint(point);
                if (screen.x > 430 && screen.x < Screen.width - 430 && screen.y > 220 && screen.y < Screen.height - 500) break;
                Vector2 direction = scene.ProjectOpeningPoint(p + delta.normalized) - scene.ProjectOpeningPoint(p);
                cursor = origin + direction.normalized * 180;
                if (!input.MovePointer(cursor)) break;
                samples.Add("move " + cursor + " at " + p);
                yield return null;
            }
        }
        finally
        {
            input.EndPointer(cursor, -1);
            samples.Add("up " + actor.position);
        }
    }
}

