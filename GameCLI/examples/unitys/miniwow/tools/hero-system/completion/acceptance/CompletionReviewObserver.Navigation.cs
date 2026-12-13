using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Oathx.Entity;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;

/// <summary>Reuses the already accepted separate hospital entrance and ordinary native pointer route.</summary>
public static partial class CompletionReviewObserver
{
    /// <summary>Reads the original HospitalReviewObserver.Navigation mechanism without moving the actor.</summary>
    /// <param name="buildingId">Hospital60018, or an original resident handled by the retained party observer.</param>
    /// <returns>The unchanged native pointer-walking contract, with scalar geometry.</returns>
    public static string Navigation(int buildingId)
    {
        if (buildingId != 60018)
            return PartyReviewObserver.Navigation(buildingId);

        var scene = UnityEngine.Object.FindObjectOfType<HomeScene>();
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var camera = (Camera)typeof(HomeScene).GetField("sceneCamera", flags).GetValue(scene);
        var collider = (Component)typeof(HomeScene).GetField("hospitalCollider", flags).GetValue(scene);
        var home = XEntityManager.GetSingleton().QueryEntity<HomeEntity>();
        var player = home.FindActor(scene.GetPlayerId());
        Vector3 destination = collider.transform.position;
        if (!NavMesh.SamplePosition(destination, out var ground, 3f, NavMesh.AllAreas))
            throw new InvalidOperationException("The actual separate hospital entrance has no native ground.");

        var free = new List<float[]>();
        foreach (float x in new[] { .15f, .35f, .55f, .8f })
            foreach (float y in new[] { .3f, .5f, .7f, .85f })
            {
                var point = new Vector2(x * Screen.width, y * Screen.height);
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                if (hits.Count == 0)
                    free.Add(new[] { point.x, point.y });
            }
        var config = Config.Excel.propActorById(Config.Excel.ACTOR_TOWN_PLAYER);

        return JsonConvert.SerializeObject(new
        {
            buildingId,
            player = NavigationVector(player.position),
            target = NavigationVector(ground.position),
            targetScreen = NavigationVector(camera.WorldToScreenPoint(destination)),
            route = scene.CalculateHospitalRoute().Select(NavigationVector),
            right = NavigationVector(Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized),
            forward = NavigationVector(Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized),
            horizontalScale = config.HorizontalScale,
            moveSpeed = config.MoveSpeed,
            freePointers = free,
            input = scene.GetComponent<HomeSceneInput>().AcceptsInput(),
            navigationSource = "Retained HospitalReviewObserver.Navigation / hospitalCollider / CalculateHospitalRoute"
        });
    }

    /// <summary>Projects a Unity vector to the original numeric navigation array contract.</summary>
    /// <param name="value">Actual native world or camera value.</param>
    /// <returns>Three scalar coordinates.</returns>
    private static float[] NavigationVector(Vector3 value)
    {
        return new[] { value.x, value.y, value.z };
    }
}
