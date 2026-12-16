using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Oathx.Battle.Maths;
using Oathx.Battle.Render;
using Oathx.Pathfinder;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Owns noncombat patients and removable debris at the configured rescue sites.</summary>
public sealed partial class HomeDisplayWorld
{
    /// <summary>Preloaded patients kept separate from the facility staff.</summary>
    private readonly Dictionary<int, ActorShape> patients = new Dictionary<int, ActorShape>();

    /// <summary>Recruit names indexed by the rescue destination.</summary>
    private readonly Dictionary<int, string> patientNames = new Dictionary<int, string>();

    /// <summary>Visible rescue site, or zero after treatment.</summary>
    private int rescueSite;

    /// <summary>Pose to restore when a rescue continues after sunrise.</summary>
    private bool patientRescued;

    /// <summary>Temporary wooden obstruction owned by the current site.</summary>
    private GameObject rescueDebris;

    /// <summary>Caption attached to the visible patient.</summary>
    private NpcNameView patientCaption;

    /// <summary>Present the rescue stage without changing any task or hero data.</summary>
    /// <param name="facilityId">Rescue destination or zero to remove the presentation.</param>
    /// <param name="cleared">Whether the obstruction has been removed.</param>
    /// <param name="rescued">Whether the hero has been helped to their feet.</param>
    public void ShowRescue(int facilityId, bool cleared, bool rescued)
    {
        if (rescueSite != facilityId)
        {
            if (rescueSite != 0)
                patients[rescueSite].transform.gameObject.SetActive(false);

            patientCaption?.Dispose();
            patientCaption = null;
            rescueSite = facilityId;
        }

        if (rescueDebris)
            rescueDebris.SetActive(facilityId != 0 && !cleared && !rescued);

        if (facilityId == 0)
            return;

        var patient = patients[facilityId];
        patient.transform.gameObject.SetActive(true);
        patientRescued = rescued;
        if (daytimeNpcs.activeSelf)
            ApplyPatientPose();

        if (!cleared && !rescued)
        {
            if (!rescueDebris)
                CreateRescueDebris();

            rescueDebris.transform.position = patient.transform.position;
        }
    }

    /// <summary>Apply the current rescue stage to the visible patient.</summary>
    private void ApplyPatientPose()
    {
        var patient = patients[rescueSite];
        patient.SetAnimationBool(ActorAnimationNames.dead, !patientRescued);
        patient.SetAnimationBool("stun", patientRescued);
        patient.Play(patientRescued ? "Stun" : ActorAnimationNames.deadState);
        patient.EnableAnimator(state == DisplayWorldState.Running);
    }

    /// <summary>Load the unarmed appearance supplied by each rescue recruitment task.</summary>
    /// <param name="map">Baked terrain used to select a clear spot near the entrance.</param>
    /// <returns>World preparation sequence.</returns>
    private IEnumerator PreparePatients(GridMap map)
    {
        foreach (var task in Config.Excel.taskConfig.Values.Where(value => value.Condition == "ReceiveFreeHero"))
        {
            var recruit = TaskParameters.Read(task.ID);
            if (recruit.rescueTaskId == 0)
                continue;

            var facility = Config.Excel.facilityConfig[recruit.facilityId];
            var appearance = WorldEventConfiguration.BuildAvatar(recruit.heroConfigId);
            appearance.attachments.Clear();
            appearance.overrideController = Config.Excel.characterConfig[recruit.heroConfigId].OverrideController;
            appearance.armed = false;
            appearance.dissolve = null;
            yield return ActorShapeFactory.LoadAsync(appearance, daytimeNpcs.transform, shape =>
            {
                if (state != DisplayWorldState.Loading)
                    return false;

                shape.transform.name = "RescueHero_" + facility.ID;
                shape.SetPosition(GetPatientPosition(facility, map));
                shape.SetEulerAngles(new Vector3(0f, facility.Yaw, 0f));
                shape.transform.gameObject.SetActive(false);
                patients.Add(facility.ID, shape);
                patientNames.Add(facility.ID, recruit.heroName);

                return true;
            }, Fail);

            if (state != DisplayWorldState.Loading)
                yield break;
        }
    }

    /// <summary>Prefer camera-side offsets that leave the regular NPC and interaction point clear.</summary>
    /// <param name="facility">Authored NPC anchor.</param>
    /// <param name="map">Baked passability.</param>
    /// <returns>Nearby patient position.</returns>
    private Vector3 GetPatientPosition(Config.Facility facility, GridMap map)
    {
        var origin = new Vector3(facility.X, facility.Y, facility.Z);
        var right = Vector3.ProjectOnPlane(npcCamera.transform.right, Vector3.up).normalized;
        var front = Vector3.Cross(Vector3.up, right);
        foreach (var offset in new[] { front - right, -right, front, right + front, right })
        {
            var point = origin + offset.normalized * Mathf.Min(2.2f, facility.Radius * 0.9f);
            var fixedPoint = new F64Vector3D(f64.FromFloat(point.x), f64.Zero, f64.FromFloat(point.z));
            if (map.TryWorldToCell(fixedPoint, out var x, out var z) && map.IsWalkable(x, z))
                return point;
        }

        return origin + right;
    }

    /// <summary>Reuse the scene's wooden meshes without duplicating collision or gameplay markers.</summary>
    private void CreateRescueDebris()
    {
        rescueDebris = new GameObject("RescueDebris");
        rescueDebris.transform.SetParent(root.transform, false);
        var source = SceneManager.GetSceneByPath(scenePath).GetRootGameObjects()
            .Select(value => value.transform.Find("Decorations/planks")).First(value => value);
        var wood = source.GetComponentInChildren<MeshFilter>(true);
        var renderer = wood.GetComponent<MeshRenderer>();
        for (int index = 0; index < 2; index++)
        {
            var beam = new GameObject("FallenBeam");
            beam.transform.SetParent(rescueDebris.transform, false);
            beam.AddComponent<MeshFilter>().sharedMesh = wood.sharedMesh;
            var view = beam.AddComponent<MeshRenderer>();
            view.sharedMaterials = renderer.sharedMaterials;
            beam.transform.localRotation = Quaternion.Euler(0f, index == 0 ? 23f : -41f, 0f)
                * wood.transform.rotation;
            beam.transform.localScale = wood.transform.lossyScale * (1.9f / renderer.bounds.size.magnitude);
            beam.transform.position += new Vector3(0f, 0.18f + index * 0.17f, 0f) - view.bounds.center;
        }
    }

    /// <summary>Bind the caption once the HUD is available.</summary>
    private void UpdatePatientCaption()
    {
        if (rescueSite != 0 && patientCaption == null && UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
        {
            patientCaption = new NpcNameView(npcNameTemplate, hud.transform,
                patients[rescueSite].transform, npcCamera, patientNames[rescueSite]);
        }
    }
}
