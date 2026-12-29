using Oathx.Battle.Render;
using Oathx.Widget;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Share one ground highlight and entrance across village attendants.</summary>
public sealed partial class HomeDisplayWorld
{
    /// <summary>Nearest visible attendant in the chief's interaction range.</summary>
    private int nearbyNpc;

    /// <summary>Entrance selected before the next completed battle step.</summary>
    private int requestedNpc;

    /// <summary>Reusable horizontal particle using the arrival ring material.</summary>
    private ParticleSystem npcRing;

    /// <summary>World marker behind the fixed HUD controls.</summary>
    private Button npcEntrance;

    /// <summary>Require both participants in the live camera view.</summary>
    /// <param name="speaker">Speaker model in the village.</param>
    /// <returns>Whether both models are active and on screen.</returns>
    internal bool CanSeeSpeaker(Transform speaker)
    {
        return TryGetView(actorId, out var chief) && InDialogueView(chief) && InDialogueView(speaker);
    }

    /// <summary>Test the visible body instead of the floor at the model pivot.</summary>
    private bool InDialogueView(Transform participant)
    {
        if (!participant || !participant.gameObject.activeInHierarchy)
            return false;

        var point = npcCamera.WorldToViewportPoint(participant.position + Vector3.up);
        return point.z > 0f && point.x >= 0f && point.x <= 1f && point.y >= 0f && point.y <= 1f;
    }

    /// <summary>Match a rescued guest or a working attendant to the active conversation.</summary>
    internal bool CanMeetAttendant(int rescueId, Config.Facility site)
    {
        if (rescueId > 0)
            return patients.TryGetValue(rescueId, out var guest) && CanSeeSpeaker(guest.transform);

        return site.NpcCharacterId == 0 || CanVisit(site) && CanSeeSpeaker(facilityNpcs[site.ID].transform);
    }

    /// <summary>Check actual attendance, including night shifts and damaged buildings.</summary>
    /// <param name="facility">Service location.</param>
    /// <returns>Whether the NPC is available for a visit.</returns>
    internal bool CanVisit(Config.Facility facility)
    {
        return facilityNpcs.TryGetValue(facility.ID, out var npc) && npc.transform.gameObject.activeInHierarchy
            && IsWorkplaceIntact(facility.ID);
    }

    /// <summary>Resolve a click only while its original NPC is still within reach.</summary>
    /// <param name="chief">Chief position on the horizontal plane.</param>
    /// <param name="available">Whether the chief can interact.</param>
    /// <param name="busyClinic">Clinic currently treating a guest or collecting payment.</param>
    /// <returns>Requested facility or zero.</returns>
    internal int UpdateNpcPrompt(Vector2 chief, bool available, int busyClinic)
    {
        nearbyNpc = 0;
        bool canVisit = available && !formationOpen && !visit && !officeOpen && state == DisplayWorldState.Running;
        UpdateOfficeVisit(chief, canVisit);
        if (canVisit)
        {
            float nearest = float.MaxValue;
            foreach (var id in facilityNpcs.Keys)
            {
                if (id == busyClinic)
                    continue;

                var facility = Config.Excel.facilityConfig[id];
                float distance = (new Vector2(facility.X, facility.Z) - chief).sqrMagnitude;
                if (distance >= nearest || distance > facility.Radius * facility.Radius || !CanVisit(facility))
                    continue;

                nearest = distance;
                nearbyNpc = id;
            }
        }

        int selected = requestedNpc;
        requestedNpc = 0;

        return selected == nearbyNpc && selected != repairTarget ? selected : 0;
    }

    /// <summary>Follow the NPC after camera motion and respect existing quest actions.</summary>
    private void DrawNpcPrompt()
    {
        if (nearbyNpc == 0 || visit || state != DisplayWorldState.Running
            || !CanVisit(Config.Excel.facilityConfig[nearbyNpc])
            || !npcNames.TryGetValue(nearbyNpc, out var name)
            || !UISystem.GetSingleton().TryGetWidget<UIHome>(out var hud))
        {
            if (npcRing)
            {
                npcRing.gameObject.SetActive(false);
                npcEntrance.gameObject.SetActive(false);
            }

            return;
        }

        if (!npcRing)
        {
            var marker = new GameObject("NpcGroundRing");
            marker.transform.SetParent(root.transform, false);
            npcRing = marker.AddComponent<ParticleSystem>();
            npcRing.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var renderer = marker.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.sharedMaterial = npcArrivalTemplate.transform.Find("ArrivalRing")
                .GetComponent<ParticleSystemRenderer>().sharedMaterial;

            var template = repairWidgetTemplate.transform.Find("RoundRepair").GetComponent<Button>();
            npcEntrance = UnityEngine.Object.Instantiate(template, hud.transform, false);
            npcEntrance.name = "NpcEntrance";
            npcEntrance.transform.SetAsFirstSibling();
            ShowActionIcon(npcEntrance, "Enter");
            var label = ActionLabel(npcEntrance);
            label.font = hud.GetComponentInChildren<Text>(true).font;
            label.text = "进入";
            label.rectTransform.anchoredPosition += Vector2.down * 12f;
            npcEntrance.onClick.AddListener(() => requestedNpc = nearbyNpc);
        }

        npcRing.transform.position = facilityNpcs[nearbyNpc].transform.position + Vector3.up * 0.06f;
        if (!npcRing.gameObject.activeSelf || npcRing.particleCount == 0)
        {
            npcRing.gameObject.SetActive(true);
            npcRing.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            npcRing.Emit(new ParticleSystem.EmitParams
            {
                position = Vector3.zero,
                velocity = Vector3.zero,
                startSize = 3.35f,
                startLifetime = 10f,
                startColor = new Color(0.2f, 1f, 0.04f)
            }, 3);
            npcRing.Pause();
        }

        if (nearbyNpc == repairTarget)
            npcEntrance.gameObject.SetActive(false);
        else
            PositionFacilityButton(hud, npcEntrance, npcCamera.WorldToScreenPoint(name.headPosition),
                ((RectTransform)npcEntrance.transform).rect.height);
    }
}
