using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Mount one native battle room per team, retaining the committed report across interruptions.</summary>
public sealed partial class UIManorDungeonDialogs
{
    /// <summary>Temporary scene containing the three original room instances.</summary>
    private Scene battlefield;

    /// <summary>Live cameras in presentation order.</summary>
    private BattleLaneView[] activeRooms;

    /// <summary>Update the request revision and multiplier without resetting actor positions.</summary>
    /// <param name="updated">Speed preference committed for this attempt.</param>
    public void ChangeMysticSpeed(MysticRealmSave updated)
    {
        snapshot = updated;
        SetSpeed(updated.speedup);
    }

    /// <summary>Project the already resolved combatants onto the configured room and hero catalog.</summary>
    private void StartMysticPlayback()
    {
        var report = snapshot.run.pending;
        var room = fightTemplate.GetRoom(report);
        var lanes = report.formation.OrderBy(path => path.displayOrder).ToArray();
        battlefield = SceneManager.CreateScene("ManorDungeon_" + report.attemptId);
        activeRooms = new BattleLaneView[lanes.Length];
        closing += StopMysticPlayback;
        for (int i = 0; i < lanes.Length; i++)
        {
            var path = lanes[i];
            var models = path.GetMembers().Select(member => fightTemplate.FindModel(member.modelId)).ToArray();
            var lane = Instantiate(room, new Vector3(1000 + i * 120, 1000, 0), Quaternion.identity);
            SceneManager.MoveGameObjectToScene(lane.gameObject, battlefield);
            activeRooms[i] = lane;
            var strip = battleSurfaces[i];
            strip.texture = lane.Open(models, path, i);
            lane.AttachIndicators(indicators, strip.rectTransform, null, null, null);
            var bounds = strip.rectTransform.rect;
            if (bounds.height > 0 && bounds.width > 0)
                lane.ResizeViewport(bounds.width / bounds.height);
        }

        StartCoroutine(PlayMysticLanes());
    }

    /// <summary>Do not finish until the last actual lane completes.</summary>
    /// <returns>One update per visible frame.</returns>
    private IEnumerator PlayMysticLanes()
    {
        while (activeRooms != null)
        {
            foreach (var room in activeRooms)
                room.Tick(Time.deltaTime, snapshot.speedup ? 1.5f : 1f);

            if (activeRooms.All(room => room.IsFinished()))
            {
                Submit(MysticControl.Finished, 0);
                yield break;
            }

            yield return null;
        }
    }

    /// <summary>Stop playback on skip, normal completion and unexpected widget release.</summary>
    private void StopMysticPlayback()
    {
        if (activeRooms == null)
            return;

        closing -= StopMysticPlayback;
        foreach (var room in activeRooms)
        {
            if (room)
                room.Close();
        }

        foreach (var strip in battleSurfaces)
            strip.texture = null;

        indicators.Clear();
        activeRooms = null;
        if (battlefield.IsValid() && battlefield.isLoaded)
            SceneManager.UnloadSceneAsync(battlefield);
    }
}
