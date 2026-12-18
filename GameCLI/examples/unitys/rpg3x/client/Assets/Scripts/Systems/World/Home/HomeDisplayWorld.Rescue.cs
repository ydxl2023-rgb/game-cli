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
    /// <summary>Facilities whose light is driven by admission instead of nightfall.</summary>
    private readonly HashSet<int> clinics = new HashSet<int>();

    /// <summary>Occupied clinic, or zero after discharge.</summary>
    private int occupiedClinic;

    /// <summary>Walkable discharge positions beside the configured healers.</summary>
    private readonly Dictionary<int, Vector3> clinicExits = new Dictionary<int, Vector3>();

    /// <summary>Preloaded patients kept separate from the facility staff.</summary>
    private readonly Dictionary<int, ActorShape> patients = new Dictionary<int, ActorShape>();

    /// <summary>Recruit names indexed by the rescue destination.</summary>
    private readonly Dictionary<int, string> patientNames = new Dictionary<int, string>();

    /// <summary>Visible rescue site, or zero after treatment.</summary>
    private int rescueSite;

    /// <summary>Temporary wooden obstruction owned by the current site.</summary>
    private GameObject rescueDebris;

    /// <summary>Caption attached to the visible patient.</summary>
    private NpcNameView patientCaption;

    /// <summary>Present the rescue stage without changing any task or hero data.</summary>
    /// <param name="rescueId">Rescue task key or zero to remove the presentation.</param>
    /// <param name="cleared">Whether the obstruction has been removed.</param>
    /// <param name="rescued">Whether the hero has been helped to their feet.</param>
    public void ShowRescue(int rescueId, bool cleared, bool rescued)
    {
        if (rescueSite != rescueId)
        {
            if (rescueSite != 0)
                patients[rescueSite].transform.gameObject.SetActive(false);

            patientCaption?.Dispose();
            patientCaption = null;
            rescueSite = rescueId;
        }

        if (rescueDebris)
            rescueDebris.SetActive(rescueId != 0 && !cleared && !rescued);

        if (rescueId == 0)
            return;

        var patient = patients[rescueId];
        patient.transform.gameObject.SetActive(true);
        ApplyPatientPose(rescued);

        if (!cleared && !rescued)
        {
            if (!rescueDebris)
                CreateRescueDebris();

            rescueDebris.transform.position = patient.transform.position;
        }
    }

    /// <summary>Find the guest awaiting a configured hospital visit.</summary>
    /// <param name="master">Committed village progress.</param>
    /// <returns>Unresolved rescue key or zero.</returns>
    internal int PendingRescue(MasterEntity master)
    {
        foreach (int key in patients.Keys)
        {
            var rescue = TaskParameters.Read(key);
            if (master.tasks.GetStatus(key) == TaskStatus.Claimed && rescue.careTaskId > 0
                && master.tasks.GetStatus(rescue.careTaskId) != TaskStatus.Claimed)
                return key;
        }

        return 0;
    }

    /// <summary>Wait for both construction and the healer appearance.</summary>
    /// <param name="id">Hospital key.</param>
    /// <returns>Whether the guest may start walking.</returns>
    internal bool ClinicReady(int id)
    {
        return constructingFacility != id && facilityNpcs[id].transform.gameObject.activeInHierarchy;
    }

    /// <summary>Read the guest spawn chosen from the walkable grid.</summary>
    /// <param name="id">Rescue key.</param>
    /// <returns>World position.</returns>
    internal Vector3 PatientPosition(int id)
    {
        return patients[id].transform.position;
    }

    /// <summary>Display a moving guest without enabling combat.</summary>
    /// <param name="point">Next world position.</param>
    /// <param name="speed">Configured walking speed.</param>
    internal void WalkPatient(Vector3 point, float speed)
    {
        var actor = patients[rescueSite];
        var direction = point - actor.transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.00001f)
            actor.SetEulerAngles(Quaternion.LookRotation(direction).eulerAngles);

        actor.SetAnimationBool("stun", false);
        actor.SetLocomotion(speed, true);
        actor.SetPosition(point);
    }

    /// <summary>Hide the admitted visitor and illuminate the tent cloth.</summary>
    /// <param name="id">Hospital identity.</param>
    internal void Admit(int id)
    {
        var patient = patients[rescueSite];
        patient.SetLocomotion(0f);
        patient.transform.gameObject.SetActive(false);
        patientCaption?.Dispose();
        patientCaption = null;
        occupiedClinic = id;
        RefreshWindowLights();
    }

    /// <summary>Restore the healthy guest and animate only a freshly committed fee.</summary>
    /// <param name="id">Hospital identity.</param>
    /// <param name="paid">First successful settlement.</param>
    internal void Discharge(int id, bool paid)
    {
        occupiedClinic = 0;
        RefreshWindowLights();
        var patient = patients[rescueSite];
        var doctor = facilityNpcs[id].transform;
        var point = clinicExits[rescueSite];
        patient.SetPosition(point);
        patient.SetAnimationBool("stun", false);
        patient.SetAnimationBool(ActorAnimationNames.dead, false);
        patient.SetLocomotion(0f);
        patient.Play("Idle");
        var facing = doctor.position - point;
        facing.y = 0f;
        if (facing.sqrMagnitude > 0.001f)
            patient.SetEulerAngles(Quaternion.LookRotation(facing).eulerAngles);

        if (paid)
            FlyItem(point + Vector3.up, doctor.position + Vector3.up, false, 70001);
    }

    /// <summary>Apply the current rescue stage to the visible patient.</summary>
    /// <param name="patientRescued">Whether the guest can stand.</param>
    private void ApplyPatientPose(bool patientRescued)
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
        foreach (var task in Config.Excel.taskChapterConfig.Values.SelectMany(chapter => chapter.TaskIDs)
                .Select(id => Config.Excel.taskConfig[id]).Where(item => item.Condition == "RescueHero"))
        {
            var recruit = TaskParameters.Read(task.ID);
            if (recruit.rescueTaskId == 0)
                continue;

            var facility = Config.Excel.facilityConfig[recruit.facilityId];
            if (recruit.careTaskId != 0)
            {
                var clinic = Config.Excel.facilityConfig[TaskParameters.Read(recruit.careTaskId).facilityId];
                clinics.Add(clinic.ID);
                clinicExits[task.ID] = GetPatientPosition(clinic, map);
            }

            var appearance = WorldEventConfiguration.BuildAvatar(recruit.heroConfigId);
            appearance.attachments.Clear();
            appearance.overrideController = Config.Excel.characterConfig[recruit.heroConfigId].OverrideController;
            appearance.armed = false;
            appearance.dissolve = null;
            yield return ActorShapeFactory.LoadAsync(appearance, root.transform, shape =>
            {
                if (state != DisplayWorldState.Loading)
                    return false;

                shape.transform.name = "RescueHero_" + facility.ID;
                shape.SetPosition(GetPatientPosition(facility, map));
                shape.SetEulerAngles(new Vector3(0f, facility.Yaw, 0f));
                shape.transform.gameObject.SetActive(false);
                patients.Add(task.ID, shape);
                patientNames.Add(task.ID, recruit.heroName);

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
        if (rescueSite != 0 && payment == null && patientCaption == null
            && patients[rescueSite].transform.gameObject.activeSelf
            && UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
        {
            patientCaption = new NpcNameView(npcNameTemplate, hud.transform,
                patients[rescueSite].transform, npcCamera, patientNames[rescueSite]);
        }
    }
}
