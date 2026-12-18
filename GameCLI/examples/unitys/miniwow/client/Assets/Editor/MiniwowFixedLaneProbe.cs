using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Spine.Unity;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Runs the session probe on detached resolver reports using only room cameras.</summary>
public sealed class MiniwowFixedLaneProbe
{
    /// <summary>Active diagnostic camera host.</summary>
    private static MiniwowFixedLaneProbe current;

    /// <summary>Owns only the three raw camera surfaces.</summary>
    private GameObject host;

    /// <summary>Views owned by this probe, in display order.</summary>
    private readonly BattleLaneView[] lanes = new BattleLaneView[3];

    /// <summary>Original camera outputs without synthetic actors or controls.</summary>
    private readonly RenderTexture[] frames = new RenderTexture[3];

    /// <summary>Playback failure returned to the controlling process.</summary>
    private string failure;

    /// <summary>Opens the original production rooms without creating a gameplay runtime.</summary>
    /// <param name="stage">Key of an isolated resolver report.</param>
    /// <returns>Number of displayed lanes.</returns>
    public static int StartSample(int stage)
    {
        if (!Application.isPlaying || current != null)
            throw new InvalidOperationException("A single Play Mode sample is required.");

        var report = JsonConvert.DeserializeObject<FightReport>(File.ReadAllText(
            "Library/GameCLI/Fixed500/logic/samples/" + stage + ".json"));
        if (report.stageId != stage || report.formation.Count != 3)
            throw new InvalidDataException("Unexpected report.");

        var view = new MiniwowFixedLaneProbe();
        current = view;
        view.host = new GameObject(nameof(MiniwowFixedLaneProbe), typeof(Canvas));
        var canvas = view.host.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var hud = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Data/Widgets/Battle/UIFight.prefab").GetComponent<UIFight>();
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var room = (BattleLaneView)typeof(UIFight).GetMethod("GetRoom", flags).Invoke(hud, new object[] { report });
        var find = typeof(UIFight).GetMethod("FindModel", flags);
        var original = (BattleNumberPresenter)typeof(UIFight).GetField("indicators", flags).GetValue(hud);
        var presenter = Object.Instantiate(original, view.host.transform, false);
        presenter.gameObject.SetActive(true);
        int index = 0;
        foreach (var lane in report.formation.OrderBy(item => item.displayOrder))
        {
            var models = lane.GetMembers().Select(member =>
                (SkeletonDataAsset)find.Invoke(hud, new object[] { member.modelId })).ToArray();
            var instance = Object.Instantiate(room, new Vector3(1000 + index * 120, 1000, 0), Quaternion.identity);
            view.lanes[index] = instance;
            view.frames[index] = instance.Open(models, lane, index);
            var surface = new GameObject("Camera", typeof(RawImage)).GetComponent<RawImage>();
            surface.texture = view.frames[index];
            surface.raycastTarget = false;
            surface.transform.SetParent(view.host.transform, false);
            float height = Screen.width * 570f / 1080f;
            surface.rectTransform.sizeDelta = new Vector2(Screen.width, height);
            surface.rectTransform.anchoredPosition = new Vector2(0, (1 - index) * height);
            instance.AttachIndicators(presenter, surface.rectTransform, null, null, null);
            index++;
        }

        presenter.transform.SetAsLastSibling();
        view.lanes[0].StartCoroutine(view.Play());

        return index;
    }

    /// <summary>Records the actual playback position before releasing the rooms.</summary>
    /// <param name="release">Destroy the detached views after observing the sample.</param>
    /// <returns>Lane progress, encounters and renderer state.</returns>
    public static string ObserveSample(bool release)
    {
        var view = current;
        if (view == null)
            return "null";

        if (release)
        {
            current = null;
            Object.Destroy(view.host);
            foreach (var lane in view.lanes)
                if (lane)
                    Object.Destroy(lane.gameObject);
        }

        return JsonConvert.SerializeObject(new
        {
            view.failure,
            lanes = view.lanes.Select((lane, i) => new
            {
                wave = lane.EncounterIndex(), progress = lane.Progress(), finished = lane.IsFinished(),
                rendered = view.frames[i].IsCreated()
            })
        });
    }

    /// <summary>Uses Unity's regular animation loop and the existing double speed setting.</summary>
    private System.Collections.IEnumerator Play()
    {
        while (current == this)
        {
            try
            {
                foreach (var lane in lanes)
                    lane.Tick(Time.deltaTime, 2f);
            }
            catch (Exception error)
            {
                failure = error.ToString();

                yield break;
            }

            yield return null;
        }
    }
}
